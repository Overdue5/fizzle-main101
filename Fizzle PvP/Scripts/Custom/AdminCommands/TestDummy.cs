using System;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Mobiles
{
	/// <summary>
	/// A practice target. Takes real damage and calls out every hit overhead,
	/// but tops itself back up the moment it is worn down, so it can never be
	/// killed and never has to be respawned. Rooted to the spot.
	/// </summary>
	[CorpseName( "a battered dummy" )]
	public class TestDummy : BaseCreature
	{
		public const int FullHits = 100;

		[Constructable]
		public TestDummy() : base( AIType.AI_Melee, FightMode.None, 10, 1, 0.2, 0.4 )
		{
			Name = "a test dummy";
			Body = 0x191; // human female
			Female = true;
			Hue = Utility.RandomSkinHue();

			SetStr( 100 );
			SetDex( 10 );
			SetInt( 10 );

			SetHits( FullHits );
			SetDamage( 0 );

			Fame = 0;
			Karma = 0;

			VirtualArmor = 0;

			// Rooted in place, and never wanders off.
			Frozen = true;
			CantWalk = true;

			Dress();
		}

		public TestDummy( Serial serial ) : base( serial )
		{
		}

		/// <summary>Anyone can swing at it without going criminal.</summary>
		public override bool AlwaysAttackable{ get{ return true; } }

		public override bool CanRummageCorpses{ get{ return false; } }
		public override bool ClickTitle{ get{ return false; } }
		public override bool ShowFameTitle{ get{ return false; } }

		private void Dress()
		{
			AddItem( Dressed( new FloppyHat( Utility.RandomNeutralHue() ) ) );
			AddItem( Dressed( new Skirt( Utility.RandomNeutralHue() ) ) );
			AddItem( Dressed( new FancyShirt( Utility.RandomNeutralHue() ) ) );
			AddItem( Dressed( new Sandals( Utility.RandomNeutralHue() ) ) );

			Item hair = new Item( Utility.RandomList( 0x203B, 0x203C, 0x203D ) );

			hair.Hue = Utility.RandomHairHue();
			hair.Layer = Layer.Hair;

			AddItem( Dressed( hair ) );
		}

		/// <summary>Nothing on a dummy can be looted or pulled off.</summary>
		private static Item Dressed( Item item )
		{
			item.Movable = false;
			item.LootType = LootType.Blessed;

			return item;
		}

		public override void OnDamage( int amount, Mobile from, bool willKill )
		{
			base.OnDamage( amount, from, willKill );

			// Call the hit out where everyone watching can read it.
			PublicOverheadMessage( MessageType.Regular, 0x22, false, amount.ToString() );

			Restore();
		}

		/// <summary>
		/// Backstop for anything that would finish it off -- poison ticks, a
		/// hit big enough to skip past 1hp, [kill and so on.
		/// </summary>
		public override bool OnBeforeDeath()
		{
			Restore();

			return false;
		}

		/// <summary>Back to full once it has been worn down to its last hit point.</summary>
		private void Restore()
		{
			if ( Hits > 1 )
				return;

			Hits = HitsMax;

			PublicOverheadMessage( MessageType.Regular, 0x3F, false, "*restored*" );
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

			// However it was saved, a dummy is always rooted and always full.
			Frozen = true;
			CantWalk = true;

			if ( Hits < HitsMax )
				Hits = HitsMax;
		}
	}
}
