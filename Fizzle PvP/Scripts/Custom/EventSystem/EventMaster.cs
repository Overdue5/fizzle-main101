using System;
using System.Collections.Generic;
using Server;
using Server.Events;
using Server.Gumps;
using Server.Items;
using Server.Network;

namespace Server.Mobiles
{
	/* Fizzle: the Event Master. Stands still, can't be hurt, shows
	 * "(Event Master)" in yellow above a blue name, and opens the event gump
	 * on double-click. While an event is running it wears gold clothing and
	 * shoots 2 to 4 fireworks into the air every 5 to 10 seconds.
	 */
	public class EventMaster : BaseCreature
	{
		public const int TitleHue = 0x35;		// yellow "(Event Master)"
		public const int GoldHue = 0x8A5;		// event outfit (2213)
		public const int UseRange = 4;

		// Fireworks while an event is running.
		public static readonly TimeSpan FireworkMinDelay = TimeSpan.FromSeconds( 5.0 );
		public static readonly TimeSpan FireworkMaxDelay = TimeSpan.FromSeconds( 10.0 );
		public const int FireworksMin = 2;	// rockets per volley
		public const int FireworksMax = 4;
		public const int FireworkSpread = 5;	// how far (tiles) from the Event Master each one bursts

		private static readonly int[] m_FireworkHues = new int[]
			{
				1285, 1288, 1290, 1398, 1391, 1382, 1580, 1584, 1690, 1691,
				1798, 1800, 1792, 1795, 1950, 1991, 1988, 1970, 2067, 2163,
				2192, 2169, 2182, 2136, 2148, 2149, 2145, 2143, 2165, 2164
			};

		private Timer m_FireworkTimer;

		private static readonly string[] m_Names = new string[]
			{
				"Azrael", "Kaelith", "Thorne", "Draven", "Seraphis", "Lucian", "Vexa",
				"Orin", "Nyx", "Zephyr", "Rowan", "Isolde", "Caspian", "Lyra",
				"Malakar", "Elowen", "Riven", "Sable", "Talon", "Corvin", "Ashka",
				"Valdric", "Morrigan", "Kael", "Sylas", "Ember"
			};

		[Constructable]
		public EventMaster() : base( AIType.AI_Vendor, FightMode.None, 10, 1, 0.2, 0.4 )
		{
			Name = m_Names[Utility.Random( m_Names.Length )];
			Title = null;

			Female = Utility.RandomBool();
			Body = Female ? 0x191 : 0x190;
			Hue = Utility.RandomSkinHue();

			HairItemID = Female ? Utility.RandomList( 0x203B, 0x203C, 0x203D, 0x2049 ) : Utility.RandomList( 0x203B, 0x203C, 0x2048 );
			HairHue = Utility.RandomHairHue();

			if ( !Female && Utility.RandomBool() )
			{
				FacialHairItemID = Utility.RandomList( 0x203E, 0x2040, 0x204B );
				FacialHairHue = HairHue;
			}

			InitStats( 100, 100, 100 );

			CantWalk = true;
			Blessed = true;
			Direction = Direction.South;

			UpdateOutfit();
		}

		public EventMaster( Serial serial ) : base( serial )
		{
		}

		/* The vendor AI turns the NPC to face whoever speaks to it and when it
		 * "wanders" in place. A do-nothing AI keeps it facing the way a GM set it.
		 */
		private StandStillAI m_StillAI;

		protected override BaseAI ForcedAI
		{
			get
			{
				if ( m_StillAI == null )
					m_StillAI = new StandStillAI( this );

				return m_StillAI;
			}
		}

		public override void Turn( int iTurnSteps )
		{
		}

		public override bool IsInvulnerable{ get{ return true; } }
		public override bool InitialInnocent{ get{ return true; } }	// blue name
		public override bool CanBeDamaged(){ return false; }
		public override bool BardImmune{ get{ return true; } }
		public override bool Unprovokable{ get{ return true; } }
		public override bool Uncalmable{ get{ return true; } }
		public override bool ClickTitle{ get{ return false; } }
		public override bool CanTeach{ get{ return false; } }
		public override bool ShowFameTitle{ get{ return false; } }

		/// <summary>Yellow "(Event Master)" first, so it sits above the name.</summary>
		public override void OnSingleClick( Mobile from )
		{
			PrivateOverheadMessage( MessageType.Label, TitleHue, true, "(Event Master)", from.NetState );
			base.OnSingleClick( from );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( !from.Player && from.AccessLevel == AccessLevel.Player )
				return;

			if ( !from.InRange( this, UseRange ) || !from.InLOS( this ) )
			{
				from.SendLocalizedMessage( 500446 ); // That is too far away.
				return;
			}

			from.CloseGump( typeof( EventMasterGump ) );
			from.CloseGump( typeof( EventHowToPlayGump ) );
			from.SendGump( new EventMasterGump( from, this ) );
		}

		/// <summary>Gold finery while an event is running, plain clothes otherwise.</summary>
		public void UpdateOutfit()
		{
			if ( Deleted )
				return;

			UpdateFireworks();

			List<Item> old = new List<Item>();

			foreach ( Item item in Items )
			{
				if ( item is BaseClothing )
					old.Add( item );
			}

			foreach ( Item item in old )
				item.Delete();

			if ( EventManager.Active )
			{
				if ( Female )
					Wear( new FancyDress() );
				else
				{
					Wear( new FancyShirt() );
					Wear( new LongPants() );
				}

				Wear( new BodySash() );
				Wear( new Cloak() );
				Wear( new Boots() );
				Wear( new FeatheredHat() );

				foreach ( Item item in Items )
				{
					if ( item is BaseClothing )
						item.Hue = GoldHue;
				}
			}
			else
			{
				Wear( new FancyShirt( 0x47E ) );
				Wear( new LongPants( 0x455 ) );
				Wear( new Boots( 0x455 ) );
				Wear( new Cloak( 0x455 ) );
			}
		}

		// -----------------------------------------------------------------
		//  FIREWORKS
		// -----------------------------------------------------------------

		/// <summary>Starts the fireworks when an event is on, stops them when it's over.</summary>
		private void UpdateFireworks()
		{
			if ( EventManager.Active && !Deleted )
			{
				if ( m_FireworkTimer == null )
					ScheduleFirework();
			}
			else if ( m_FireworkTimer != null )
			{
				m_FireworkTimer.Stop();
				m_FireworkTimer = null;
			}
		}

		private void ScheduleFirework()
		{
			double min = FireworkMinDelay.TotalSeconds;
			double max = FireworkMaxDelay.TotalSeconds;

			m_FireworkTimer = Timer.DelayCall( TimeSpan.FromSeconds( min + ( Utility.RandomDouble() * ( max - min ) ) ), new TimerCallback( FireworkTick ) );
		}

		private void FireworkTick()
		{
			m_FireworkTimer = null;

			if ( Deleted || !EventManager.Active )
				return;

			LaunchVolley();
			ScheduleFirework();
		}

		/// <summary>Raises an arm and sends 2 to 4 rockets up to different spots, a moment apart.</summary>
		private void LaunchVolley()
		{
			Map map = Map;

			if ( map == null || map == Map.Internal )
				return;

			Animate( 17, 7, 1, true, false, 0 );	// casting motion, arm up

			int count = Utility.RandomMinMax( FireworksMin, FireworksMax );
			List<Point2D> used = new List<Point2D>();

			for ( int i = 0; i < count; ++i )
			{
				// A spot no other rocket in this volley is using.
				Point2D spot = new Point2D( X, Y );

				for ( int tries = 0; tries < 10; ++tries )
				{
					spot = new Point2D( X + Utility.RandomMinMax( -FireworkSpread, FireworkSpread ), Y + Utility.RandomMinMax( -FireworkSpread, FireworkSpread ) );

					if ( !used.Contains( spot ) )
						break;
				}

				used.Add( spot );

				Point3D end = new Point3D( spot.X, spot.Y, Z + Utility.RandomMinMax( 36, 50 ) );

				// Stagger them a little so they don't all go up at once.
				Timer.DelayCall( TimeSpan.FromSeconds( i * 0.3 ), new TimerStateCallback( LaunchRocket ), new object[]{ new Point3D( X, Y, Z + 10 ), end, map } );
			}
		}

		private static void LaunchRocket( object state )
		{
			object[] states = (object[])state;
			Point3D start = (Point3D)states[0];
			Point3D end = (Point3D)states[1];
			Map map = (Map)states[2];

			Effects.SendMovingEffect( new Entity( Serial.Zero, start, map ), new Entity( Serial.Zero, end, map ), 0x36E4, 5, 0, false, false );

			Timer.DelayCall( TimeSpan.FromSeconds( 1.0 ), new TimerStateCallback( Burst ), new object[]{ end, map } );
		}

		private static void Burst( object state )
		{
			object[] states = (object[])state;
			Point3D loc = (Point3D)states[0];
			Map map = (Map)states[1];

			int hue = m_FireworkHues[Utility.Random( m_FireworkHues.Length )];
			int renderMode = Utility.RandomList( 0, 2, 3, 4, 5, 7 );

			Effects.PlaySound( loc, map, Utility.Random( 0x11B, 4 ) );	// bang
			Effects.SendLocationEffect( loc, map, 0x373A + ( 0x10 * Utility.Random( 4 ) ), 16, 10, hue, renderMode );
		}

		public override void OnAfterDelete()
		{
			base.OnAfterDelete();

			if ( m_FireworkTimer != null )
			{
				m_FireworkTimer.Stop();
				m_FireworkTimer = null;
			}
		}

		private void Wear( Item item )
		{
			item.Movable = false;
			item.LootType = LootType.Blessed;

			if ( !EquipItem( item ) )
				item.Delete();
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			// No event survives a restart, so make sure the outfit matches.
			Timer.DelayCall( TimeSpan.Zero, new TimerCallback( UpdateOutfit ) );
		}
	}

	/// <summary>An AI that never moves, turns or reacts: the NPC stays as placed.</summary>
	public class StandStillAI : BaseAI
	{
		public StandStillAI( BaseCreature m ) : base( m )
		{
		}

		public override bool Think()
		{
			return true;
		}

		public override bool HandlesOnSpeech( Mobile from )
		{
			return false;
		}
	}
}
