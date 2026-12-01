using System;
using Server;
using Server.Misc;
using Server.Items;
using Server.Factions;

namespace Server.Mobiles
{
	[CorpseName( "a wisp corpse" )]
	public class Wisp : BaseCreature
	{
		public override InhumanSpeech SpeechType{ get{ return InhumanSpeech.Wisp; } }

		public override Faction FactionAllegiance{ get{ return CouncilOfMages.Instance; } }
		public override Ethics.Ethic EthicAllegiance { get { return Ethics.Ethic.Hero; } }

		public override TimeSpan ReacquireDelay { get { return TimeSpan.FromSeconds( 1.0 ); } }

		[Constructable]
		public Wisp() : base( AIType.AI_Mage, FightMode.Aggressor, 10, 1, 0.2, 0.4 )
		{
			Name = "a wisp";
			Body = 58;
			BaseSoundID = 466;

			SetStr( 196, 225 );
			SetDex( 196, 225 );
			SetInt( 196, 225 );

			SetHits( 118, 135 );

			SetDamage( 17, 18 );

			SetDamageType( ResistanceType.Physical, 50 );
			SetDamageType( ResistanceType.Energy, 50 );

			SetResistance( ResistanceType.Physical, 35, 45 );
			SetResistance( ResistanceType.Fire, 20, 40 );
			SetResistance( ResistanceType.Cold, 10, 30 );
			SetResistance( ResistanceType.Poison, 5, 10 );
			SetResistance( ResistanceType.Energy, 50, 70 );

			SetSkill( SkillName.EvalInt, 80.0 );
			SetSkill( SkillName.Magery, 80.0 );
			SetSkill( SkillName.MagicResist, 80.0 );
			SetSkill( SkillName.Tactics, 80.0 );
			SetSkill( SkillName.Wrestling, 80.0 );

			Fame = 8000;	// Fizzle: was 4000
			Karma = 8000;	// Fizzle: a good creature (was 0)

			VirtualArmor = 40;

			if ( Core.ML && Utility.RandomDouble() < .33 )
				PackItem( Engines.Plants.Seed.RandomPeculiarSeed(3) );

			AddItem( new LightSource() );
		}

		// Fizzle: wisps are innocent (blue name). Attacking one flags you criminal.
		public override bool InitialInnocent{ get{ return true; } }

		/* Fizzle: the old Rich + Average loot packs with their gold taken out,
		 * so the only gold is the flat 450 - 850 below. Same instrument and
		 * magic item chances as before.
		 */
		private static readonly LootPack WispLoot = new LootPack( new LootPackEntry[]
			{
				// from Rich
				new LootPackEntry( false, LootPack.Instruments,	  1.00, 1 ),
				new LootPackEntry( false, LootPack.OldMagicItems, 20.00, 1, 1, 60, 100 ),
				new LootPackEntry( false, LootPack.OldMagicItems, 10.00, 1, 1, 65, 100 ),
				new LootPackEntry( false, LootPack.OldMagicItems,  1.00, 1, 1, 70, 100 ),

				// from Average
				new LootPackEntry( false, LootPack.Instruments,	  0.40, 1 ),
				new LootPackEntry( false, LootPack.OldMagicItems,  5.00, 1, 1, 20, 80 ),
				new LootPackEntry( false, LootPack.OldMagicItems,  2.00, 1, 1, 30, 90 ),
				new LootPackEntry( false, LootPack.OldMagicItems,  0.50, 1, 1, 40, 100 )
			} );

		public override void GenerateLoot()
		{
			AddLoot( WispLoot );

			// GenerateLoot runs at spawn AND at death; only add the gold once (at death).
			if ( !m_Spawning )
				PackGold( 450, 850 );
		}

		public override OppositionGroup OppositionGroup
		{
			get{ return OppositionGroup.FeyAndUndead; }
		}

		public Wisp( Serial serial ) : base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );
			writer.Write( (int) 0 );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );
			int version = reader.ReadInt();
		}
	}
}