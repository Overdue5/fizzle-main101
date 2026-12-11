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
	/// Soulbound starting deed: double-click, pick 4 skills, and each is raised to 50.
	/// Every new character gets one in their pack, bound to them. Players can use one
	/// once per character; staff can use them any number of times and keep the deed.
	/// </summary>
	public class SkillScroll : Item
	{
		/// <summary>How many skills one deed sets.</summary>
		public const int SkillCount = 4;

		/// <summary>The value each chosen skill is raised to.</summary>
		public const double SkillValue = 50.0;

		/// <summary>Blank deed graphic.</summary>
		public const int DeedID = 0x14F0;

		/// <summary>Book sound played when the deed is opened (same as the travel stone's page sound).</summary>
		public static int OpenSound = 0x55;

		private const int RedHue = 0x22;

		private Mobile m_Owner;

		/// <summary>The character this deed is soulbound to (null = not bound yet).</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public Mobile Owner
		{
			get { return m_Owner; }
			set { m_Owner = value; InvalidateProperties(); }
		}

		[Constructable]
		public SkillScroll() : this( null )
		{
		}

		public SkillScroll( Mobile owner ) : base( DeedID )
		{
			Name = "a skill deed";
			Hue = 0x48D;
			Weight = 1.0;
			LootType = LootType.Blessed;
			m_Owner = owner;
		}

		public SkillScroll( Serial serial ) : base( serial )
		{
		}

		// ---- once per character -------------------------------------------------

		private static string UsedTag( Mobile m )
		{
			return "SkillScrollUsed_" + m.Serial.Value.ToString();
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

		/// <summary>True when the drop keeps the deed inside the owner's own backpack.</summary>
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
					from.SendMessage( RedHue, "You have already used a skill deed on this character." );
					return;
				}

				// A staff-made deed binds to the first player who uses it.
				if ( m_Owner == null )
					Owner = from;
			}

			from.PlaySound( OpenSound );
			from.CloseGump( typeof( SkillScrollGump ) );
			from.SendGump( new SkillScrollGump( from, this, new List<int>() ) );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 1 ); // version

			writer.Write( m_Owner );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			switch ( version )
			{
				case 1:
					m_Owner = reader.ReadMobile();
					break;
				case 0:
					ItemID = DeedID; // was a scroll graphic
					break;
			}

			// Fizzle: renamed from "a skill scroll".
			if ( Name == "a skill scroll" )
				Name = "a skill deed";
		}
	}
}

namespace Server.Gumps
{
	/// <summary>
	/// Skill picker. Each skill is a toggle button so the server can stop a fifth pick.
	/// </summary>
	public class SkillScrollGump : Gump
	{
		// Pre-AOS skills only: Alchemy (0) through Remove Trap (48).
		private const int LastSkill = 48;

		private const int Columns = 3;
		private const int ColWidth = 215;

		private const int SkillHue = 0x59;    // light blue: all skill names
		private const int GreyHue = 0x47E;    // light grey: skill values
		private const int BlackHue = 0;       // black: title, subtitle, Apply / Cancel
		private const int PickedHue = 0x35;   // yellow: selected
		private const int RowHeight = 22;
		private const int ListTop = 84;
		private const int ListLeft = 20;

		private const int ApplyButton = 1;
		private const int SkillButtonBase = 100;

		private const int RedHue = 0x22;

		private Mobile m_From;
		private SkillScroll m_Scroll;
		private List<int> m_Selected;

		public SkillScrollGump( Mobile from, SkillScroll scroll, List<int> selected ) : base( 50, 50 )
		{
			m_From = from;
			m_Scroll = scroll;
			m_Selected = selected;

			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			List<SkillInfo> skills = GetSkills();
			int rows = ( skills.Count + Columns - 1 ) / Columns;

			int width = ListLeft * 2 + Columns * ColWidth;
			int listHeight = rows * RowHeight;
			int height = ListTop + listHeight + 60;

			AddPage( 0 );

			AddBackground( 0, 0, width, height, 5054 );
			AddAlphaRegion( 10, 10, width - 20, height - 20 );

			AddHtml( 10, 16, width - 20, 20, "<CENTER><BASEFONT COLOR=#000000>Skill Deed</BASEFONT></CENTER>", false, false );
			AddHtml( 10, 38, width - 20, 20, String.Format(
				"<CENTER><BASEFONT COLOR=#000000>Choose {0} skills. Each will be set to {1}. ({2}/{0} chosen)</BASEFONT></CENTER>",
				SkillScroll.SkillCount, (int) SkillScroll.SkillValue, selected.Count ), false, false );
			AddHtml( 10, 58, width - 20, 20, String.Format(
				"<CENTER><BASEFONT COLOR=#000000>You cannot choose a skill that is already {0} or higher.</BASEFONT></CENTER>",
				(int) SkillScroll.SkillValue ), false, false );

			for ( int i = 0; i < skills.Count; ++i )
			{
				SkillInfo info = skills[i];
				int col = i / rows;
				int row = i % rows;

				int x = ListLeft + col * ColWidth;
				int y = ListTop + row * RowHeight;

				double current = from.Skills[info.SkillID].Base;
				bool picked = selected.Contains( info.SkillID );
				int hue = picked ? PickedHue : SkillHue;

				// Checkbox art (210 empty, 211 ticked) used as a toggle button.
				// 50+ skills have a box too, but clicking it never ticks it.
				AddButton( x, y, picked ? 211 : 210, picked ? 211 : 210, SkillButtonBase + info.SkillID, GumpButtonType.Reply, 0 );
				AddLabel( x + 25, y, hue, info.Name );
				// A picked skill previews its new value.
				double shown = picked ? SkillScroll.SkillValue : current;
				AddLabel( x + 180, y, picked ? PickedHue : GreyHue, shown.ToString( "F0" ) );
			}

			int footer = ListTop + listHeight + 18;

			AddButton( width / 2 - 70, footer, 4023, 4025, ApplyButton, GumpButtonType.Reply, 0 );
			AddLabel( width / 2 - 37, footer + 2, BlackHue, "Apply" );

			AddButton( width / 2 + 15, footer, 4017, 4019, 0, GumpButtonType.Reply, 0 );
			AddLabel( width / 2 + 48, footer + 2, BlackHue, "Cancel" );
		}

		private static List<SkillInfo> GetSkills()
		{
			List<SkillInfo> list = new List<SkillInfo>();
			int last = Math.Min( LastSkill, SkillInfo.Table.Length - 1 );

			for ( int i = 0; i <= last; ++i )
				list.Add( SkillInfo.Table[i] );

			list.Sort( delegate( SkillInfo a, SkillInfo b ) { return String.Compare( a.Name, b.Name ); } );
			return list;
		}

		private void Resend()
		{
			m_From.SendGump( new SkillScrollGump( m_From, m_Scroll, m_Selected ) );
		}

		private bool StillUsable()
		{
			Mobile from = m_From;

			if ( m_Scroll == null || m_Scroll.Deleted || !m_Scroll.IsChildOf( from.Backpack ) )
			{
				from.SendMessage( RedHue, "The deed must be in your backpack." );
				return false;
			}

			if ( !from.Alive )
			{
				from.SendMessage( RedHue, "You cannot use that while dead." );
				return false;
			}

			if ( !SkillScroll.IsStaff( from ) && ( !m_Scroll.CanHandle( from ) || SkillScroll.HasUsed( from ) ) )
				return false;

			return true;
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = m_From;
			int button = info.ButtonID;

			if ( button == 0 || !StillUsable() )
				return;

			// Toggle a skill.
			if ( button >= SkillButtonBase )
			{
				int id = button - SkillButtonBase;

				if ( id < 0 || id > LastSkill || id >= SkillInfo.Table.Length )
					return;

				if ( m_Selected.Contains( id ) )
				{
					m_Selected.Remove( id );
				}
				else if ( from.Skills[id].Base >= SkillScroll.SkillValue )
				{
					from.SendMessage( RedHue, "That skill is already {0} or higher.", (int) SkillScroll.SkillValue );
				}
				else if ( m_Selected.Count >= SkillScroll.SkillCount )
				{
					from.SendMessage( RedHue, "You can only choose {0} skills.", SkillScroll.SkillCount );
				}
				else
				{
					m_Selected.Add( id );
				}

				Resend();
				return;
			}

			if ( button != ApplyButton )
				return;

			if ( m_Selected.Count != SkillScroll.SkillCount )
			{
				from.SendMessage( RedHue, "You must choose {0} skills.", SkillScroll.SkillCount );
				Resend();
				return;
			}

			// Work out how many points this adds, so the total skill cap is respected.
			int fixedTarget = (int) ( SkillScroll.SkillValue * 10 );
			int added = 0;

			foreach ( int id in m_Selected )
			{
				Skill skill = from.Skills[id];

				if ( skill.BaseFixedPoint < fixedTarget )
					added += fixedTarget - skill.BaseFixedPoint;
			}

			if ( added == 0 )
			{
				from.SendMessage( RedHue, "Those skills are already at {0} or higher.", (int) SkillScroll.SkillValue );
				Resend();
				return;
			}

			if ( from.Skills.Total + added > from.Skills.Cap )
			{
				from.SendMessage( RedHue, "That would put you over your skill cap. Lower some skills first." );
				Resend();
				return;
			}

			foreach ( int id in m_Selected )
			{
				Skill skill = from.Skills[id];

				if ( skill.BaseFixedPoint < fixedTarget )
					skill.BaseFixedPoint = fixedTarget;
			}

			from.PlaySound( 0x1F7 );
			from.FixedParticles( 0x373A, 10, 15, 5012, EffectLayer.Waist );

			// Staff keep the deed and can use it again; players use it up, once per character.
			if ( !SkillScroll.IsStaff( from ) )
			{
				SkillScroll.MarkUsed( from );
				m_Scroll.Delete();
			}
		}
	}
}
