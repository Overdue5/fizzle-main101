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
	 * on double-click. While an event is running it wears gold clothing.
	 */
	public class EventMaster : BaseCreature
	{
		public const int TitleHue = 0x35;		// yellow "(Event Master)"
		public const int GoldHue = 0x8A5;		// event outfit (2213)
		public const int UseRange = 4;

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
