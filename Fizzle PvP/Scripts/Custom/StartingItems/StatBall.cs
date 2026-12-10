using System;
using System.Collections.Generic;
using Server;
using Server.Accounting;
using Server.Gumps;
using Server.Items;
using Server.Network;

namespace Server.Items
{
	/// <summary>
	/// Soulbound starting stat ball: double-click, press Raise on each stat in order.
	/// The first stat picked goes to 50, the second to 45, the last to 35.
	/// Same rules as the skill scroll: every new character gets one bound to them,
	/// players can use one once per character, staff can use them freely.
	/// </summary>
	public class StatBall : Item
	{
		/// <summary>Values handed out in pick order: first, second, third.</summary>
		public static readonly int[] Targets = new int[] { 50, 45, 35 };

		/// <summary>Ball graphic.</summary>
		public const int BallID = 0xE73;

		private const int RedHue = 0x22;

		private Mobile m_Owner;

		/// <summary>The character this ball is soulbound to (null = not bound yet).</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public Mobile Owner
		{
			get { return m_Owner; }
			set { m_Owner = value; InvalidateProperties(); }
		}

		[Constructable]
		public StatBall() : this( null )
		{
		}

		public StatBall( Mobile owner ) : base( BallID )
		{
			Name = "a stat ball";
			Hue = 0x48D;
			Weight = 1.0;
			LootType = LootType.Blessed;
			m_Owner = owner;
		}

		public StatBall( Serial serial ) : base( serial )
		{
		}

		// ---- once per character -------------------------------------------------

		private static string UsedTag( Mobile m )
		{
			return "StatBallUsed_" + m.Serial.Value.ToString();
		}

		public static bool HasUsed( Mobile m )
		{
			Account acct = m.Account as Account;
			return acct != null && acct.GetTag( UsedTag( m ) ) != null;
		}

		public static void MarkUsed( Mobile m )
		{
			Account acct = m.Account as Account;

			if ( acct != null )
				acct.SetTag( UsedTag( m ), DateTime.UtcNow.ToString() );
		}

		public static bool IsStaff( Mobile m )
		{
			return m.AccessLevel >= AccessLevel.GameMaster;
		}

		// ---- soulbound --------------------------------------------------------------

		/// <summary>Staff, the owner, or anyone while it isn't bound yet.</summary>
		public bool CanHandle( Mobile m )
		{
			return IsStaff( m ) || m_Owner == null || m == m_Owner;
		}

		private void SoulboundMessage( Mobile from )
		{
			from.SendMessage( RedHue, "That is soulbound and cannot be moved there." );
		}

		/// <summary>True when the drop keeps the ball inside the owner's own backpack.</summary>
		private bool InOwnPack( Mobile from, Item target )
		{
			Container pack = from.Backpack;
			return pack != null && ( target == pack || target.IsChildOf( pack ) );
		}

		public override bool OnDragLift( Mobile from )
		{
			if ( !CanHandle( from ) )
			{
				from.SendMessage( RedHue, "That is soulbound to someone else." );
				return false;
			}

			return base.OnDragLift( from );
		}

		public override bool OnDroppedToWorld( Mobile from, Point3D p )
		{
			if ( !IsStaff( from ) )
			{
				SoulboundMessage( from );
				return false;
			}

			return base.OnDroppedToWorld( from, p );
		}

		public override bool OnDroppedToMobile( Mobile from, Mobile target )
		{
			if ( !IsStaff( from ) && target != from )
			{
				SoulboundMessage( from );
				return false;
			}

			return base.OnDroppedToMobile( from, target );
		}

		public override bool OnDroppedInto( Mobile from, Container target, Point3D p )
		{
			if ( !IsStaff( from ) && !InOwnPack( from, target ) )
			{
				SoulboundMessage( from );
				return false;
			}

			return base.OnDroppedInto( from, target, p );
		}

		public override bool OnDroppedOnto( Mobile from, Item target )
		{
			if ( !IsStaff( from ) && !InOwnPack( from, target ) )
			{
				SoulboundMessage( from );
				return false;
			}

			return base.OnDroppedOnto( from, target );
		}

		public override bool AllowSecureTrade( Mobile from, Mobile to, Mobile newOwner, bool accepted )
		{
			if ( !IsStaff( from ) )
			{
				SoulboundMessage( from );
				return false;
			}

			return base.AllowSecureTrade( from, to, newOwner, accepted );
		}

		// Still blessed, but show (soulbound) where (blessed) would be.
		public override bool DisplayLootType { get { return false; } }

		public override void OnSingleClick( Mobile from )
		{
			if ( !Deleted && from.CanSee( this ) )
				LabelTo( from, "(soulbound)" );

			base.OnSingleClick( from );
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );

			if ( m_Owner != null )
				list.Add( 1060658, "Soulbound\t{0}", m_Owner.Name ); // ~1_val~: ~2_val~
		}

		// ---- use ----------------------------------------------------------------------

		public override void OnDoubleClick( Mobile from )
		{
			if ( !IsChildOf( from.Backpack ) )
			{
				from.SendLocalizedMessage( 1042001 ); // That must be in your pack for you to use it.
				return;
			}

			if ( !from.Alive )
			{
				from.SendMessage( RedHue, "You cannot use that while dead." );
				return;
			}

			if ( !IsStaff( from ) )
			{
				if ( m_Owner != null && m_Owner != from )
				{
					from.SendMessage( RedHue, "That is soulbound to someone else." );
					return;
				}

				if ( HasUsed( from ) )
				{
					from.SendMessage( RedHue, "You have already used a stat ball on this character." );
					return;
				}

				// A staff-made ball binds to the first player who uses it.
				if ( m_Owner == null )
					Owner = from;
			}

			from.CloseGump( typeof( StatBallGump ) );
			from.SendGump( new StatBallGump( from, this, new List<int>() ) );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version

			writer.Write( m_Owner );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			m_Owner = reader.ReadMobile();
		}
	}
}

namespace Server.Gumps
{
	/// <summary>
	/// Stat picker. Raise on a stat queues it: first gets 50, second 45, third 35.
	/// Pressing Raise again on a queued stat takes it back out.
	/// </summary>
	public class StatBallGump : Gump
	{
		public const int Str = 0, Dex = 1, Int = 2;

		private static readonly string[] StatNames = new string[] { "Strength", "Dexterity", "Intelligence" };

		private const int StatHue = 0x59;     // light blue: stat names
		private const int GreyHue = 0x47E;    // light grey: current values
		private const int BlackHue = 0;       // black: title, text, buttons
		private const int PickedHue = 0x35;   // yellow: picked stat and its new value
		private const int RedHue = 0x22;

		private const int Width = 380;
		private const int RowTop = 96;
		private const int RowHeight = 32;

		private const int ApplyButton = 1;
		private const int RaiseButtonBase = 10;

		private Mobile m_From;
		private StatBall m_Ball;
		private List<int> m_Order; // stats in the order they were raised

		public StatBallGump( Mobile from, StatBall ball, List<int> order ) : base( 50, 50 )
		{
			m_From = from;
			m_Ball = ball;
			m_Order = order;

			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			int footer = RowTop + 3 * RowHeight + 14;
			int height = footer + 46;

			AddPage( 0 );

			AddBackground( 0, 0, Width, height, 5054 );
			AddAlphaRegion( 10, 10, Width - 20, height - 20 );

			AddHtml( 10, 16, Width - 20, 20, "<CENTER><BASEFONT COLOR=#000000>Stat Ball</BASEFONT></CENTER>", false, false );
			AddHtml( 10, 38, Width - 20, 20, String.Format(
				"<CENTER><BASEFONT COLOR=#000000>Raise a stat: first {0}, second {1}, last {2}.</BASEFONT></CENTER>",
				StatBall.Targets[0], StatBall.Targets[1], StatBall.Targets[2] ), false, false );
			AddHtml( 10, 58, Width - 20, 20,
				"<CENTER><BASEFONT COLOR=#000000>A stat that is already higher stays as it is.</BASEFONT></CENTER>", false, false );

			for ( int stat = 0; stat < 3; ++stat )
			{
				int y = RowTop + stat * RowHeight;
				int index = order.IndexOf( stat );
				bool picked = index >= 0;

				int current = GetStat( from, stat );
				int shown = picked ? Math.Max( current, StatBall.Targets[index] ) : current;

				AddLabel( 40, y, picked ? PickedHue : StatHue, StatNames[stat] );
				AddLabel( 170, y, picked ? PickedHue : GreyHue, shown.ToString() );

				AddButton( 240, y - 2, 4005, 4007, RaiseButtonBase + stat, GumpButtonType.Reply, 0 );
				AddLabel( 275, y, BlackHue, "Raise" );
			}

			AddButton( Width / 2 - 85, footer, 4023, 4025, ApplyButton, GumpButtonType.Reply, 0 );
			AddLabel( Width / 2 - 52, footer + 2, BlackHue, "Apply" );

			AddButton( Width / 2 + 15, footer, 4017, 4019, 0, GumpButtonType.Reply, 0 );
			AddLabel( Width / 2 + 48, footer + 2, BlackHue, "Cancel" );
		}

		private static int GetStat( Mobile m, int stat )
		{
			switch ( stat )
			{
				case Str: return m.RawStr;
				case Dex: return m.RawDex;
				default:  return m.RawInt;
			}
		}

		private static void SetStat( Mobile m, int stat, int value )
		{
			switch ( stat )
			{
				case Str: m.RawStr = value; break;
				case Dex: m.RawDex = value; break;
				default:  m.RawInt = value; break;
			}
		}

		private void Resend()
		{
			m_From.SendGump( new StatBallGump( m_From, m_Ball, m_Order ) );
		}

		private bool StillUsable()
		{
			Mobile from = m_From;

			if ( m_Ball == null || m_Ball.Deleted || !m_Ball.IsChildOf( from.Backpack ) )
			{
				from.SendMessage( RedHue, "The stat ball must be in your backpack." );
				return false;
			}

			if ( !from.Alive )
			{
				from.SendMessage( RedHue, "You cannot use that while dead." );
				return false;
			}

			if ( !StatBall.IsStaff( from ) && ( !m_Ball.CanHandle( from ) || StatBall.HasUsed( from ) ) )
				return false;

			return true;
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = m_From;
			int button = info.ButtonID;

			if ( button == 0 || !StillUsable() )
				return;

			// Raise (or un-raise) a stat.
			if ( button >= RaiseButtonBase )
			{
				int stat = button - RaiseButtonBase;

				if ( stat < Str || stat > Int )
					return;

				if ( m_Order.Contains( stat ) )
					m_Order.Remove( stat );
				else
					m_Order.Add( stat );

				Resend();
				return;
			}

			if ( button != ApplyButton )
				return;

			if ( m_Order.Count != 3 )
			{
				from.SendMessage( RedHue, "You must raise all three stats." );
				Resend();
				return;
			}

			// New values: the target, or the current value if that is already higher.
			int[] newValues = new int[3];
			int newTotal = 0;

			for ( int i = 0; i < 3; ++i )
			{
				int stat = m_Order[i];
				newValues[stat] = Math.Max( GetStat( from, stat ), StatBall.Targets[i] );
			}

			for ( int stat = 0; stat < 3; ++stat )
				newTotal += newValues[stat];

			if ( newTotal > from.StatCap )
			{
				from.SendMessage( RedHue, "That would put you over your stat cap." );
				Resend();
				return;
			}

			for ( int stat = 0; stat < 3; ++stat )
				SetStat( from, stat, newValues[stat] );

			from.PlaySound( 0x1F7 );
			from.FixedParticles( 0x373A, 10, 15, 5012, EffectLayer.Waist );

			// Staff keep the ball and can use it again; players use it up, once per character.
			if ( !StatBall.IsStaff( from ) )
			{
				StatBall.MarkUsed( from );
				m_Ball.Delete();
			}
		}
	}
}
