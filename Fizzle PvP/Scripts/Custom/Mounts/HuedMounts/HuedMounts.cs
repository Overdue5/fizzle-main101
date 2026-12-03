// =====================================================================
//  Fizzle: hued mounts. Five themes (Snow, Ice, Fire, Desert, Forest),
//  each as a llama, a zos (frenzied ostard / zostrich) and an orn
//  (desert ostard). Each one picks a random hue from its theme's list when
//  it is created, and is a little stronger than the plain mount it is
//  built on (HuedMounts.Boost).
//
//  [add SnowLlama, [add IceZos, [add FireOrn ... or put them on spawners.
// =====================================================================
using System;
using Server;
using Server.Mobiles;

namespace Server.Mobiles
{
	public static class HuedMounts
	{
		public static readonly int[] SnowHues   = new int[]{ 1153, 2101, 2102, 2265, 2263, 2337, 2340 };
		public static readonly int[] IceHues    = new int[]{ 1152, 2877, 2878 };
		public static readonly int[] FireHues   = new int[]{ 1185, 2771, 2433 };
		public static readonly int[] DesertHues = new int[]{ 1455, 1506, 1508, 1512, 1545, 1548, 1552, 1554, 1557 };
		public static readonly int[] ForestHues = new int[]{ 1428, 1422, 1436, 1425, 1416, 1410, 1490, 1667 };

		/// <summary>How much stronger than the plain mount: 1.15 = +15%.</summary>
		public static double Bonus = 1.15;

		/// <summary>Gives a random hue from the list and raises stats, hits, damage and combat skills.</summary>
		public static void Setup( BaseCreature bc, int[] hues )
		{
			bc.Hue = hues[Utility.Random( hues.Length )];

			bc.RawStr = Scale( bc.RawStr );
			bc.RawDex = Scale( bc.RawDex );

			bc.HitsMaxSeed = Scale( bc.HitsMaxSeed );
			bc.Hits = bc.HitsMax;
			bc.Stam = bc.StamMax;

			bc.DamageMin = Scale( bc.DamageMin );
			bc.DamageMax = Scale( bc.DamageMax );

			ScaleSkill( bc, SkillName.MagicResist );
			ScaleSkill( bc, SkillName.Tactics );
			ScaleSkill( bc, SkillName.Wrestling );

			bc.Fame = Scale( bc.Fame );
		}

		private static int Scale( int value )
		{
			return (int)Math.Round( value * Bonus );
		}

		private static void ScaleSkill( BaseCreature bc, SkillName name )
		{
			Skill skill = bc.Skills[name];

			if ( skill != null && skill.Base > 0 )
				skill.Base = Math.Min( 100.0, skill.Base * Bonus );
		}
	}

	// ---------------------------------------------------------------- Snow

	public class SnowLlama : RidableLlama
	{
		[Constructable]
		public SnowLlama() : base( "a snow llama" ) { HuedMounts.Setup( this, HuedMounts.SnowHues ); }
		public SnowLlama( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	public class SnowZos : FrenziedOstard
	{
		[Constructable]
		public SnowZos() : base( "a snow zos" ) { HuedMounts.Setup( this, HuedMounts.SnowHues ); }
		public SnowZos( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	public class SnowOrn : DesertOstard
	{
		[Constructable]
		public SnowOrn() : base( "a snow orn" ) { HuedMounts.Setup( this, HuedMounts.SnowHues ); }
		public SnowOrn( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	// ----------------------------------------------------------------- Ice

	public class IceLlama : RidableLlama
	{
		[Constructable]
		public IceLlama() : base( "an ice llama" ) { HuedMounts.Setup( this, HuedMounts.IceHues ); }
		public IceLlama( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	public class IceZos : FrenziedOstard
	{
		[Constructable]
		public IceZos() : base( "an ice zos" ) { HuedMounts.Setup( this, HuedMounts.IceHues ); }
		public IceZos( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	public class IceOrn : DesertOstard
	{
		[Constructable]
		public IceOrn() : base( "an ice orn" ) { HuedMounts.Setup( this, HuedMounts.IceHues ); }
		public IceOrn( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	// ---------------------------------------------------------------- Fire

	public class FireLlama : RidableLlama
	{
		[Constructable]
		public FireLlama() : base( "a fire llama" ) { HuedMounts.Setup( this, HuedMounts.FireHues ); }
		public FireLlama( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	public class FireZos : FrenziedOstard
	{
		[Constructable]
		public FireZos() : base( "a fire zos" ) { HuedMounts.Setup( this, HuedMounts.FireHues ); }
		public FireZos( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	public class FireOrn : DesertOstard
	{
		[Constructable]
		public FireOrn() : base( "a fire orn" ) { HuedMounts.Setup( this, HuedMounts.FireHues ); }
		public FireOrn( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	// -------------------------------------------------------------- Desert

	public class DesertLlama : RidableLlama
	{
		[Constructable]
		public DesertLlama() : base( "a desert llama" ) { HuedMounts.Setup( this, HuedMounts.DesertHues ); }
		public DesertLlama( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	public class DesertZos : FrenziedOstard
	{
		[Constructable]
		public DesertZos() : base( "a desert zos" ) { HuedMounts.Setup( this, HuedMounts.DesertHues ); }
		public DesertZos( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	public class DesertOrn : DesertOstard
	{
		[Constructable]
		public DesertOrn() : base( "a desert orn" ) { HuedMounts.Setup( this, HuedMounts.DesertHues ); }
		public DesertOrn( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	// -------------------------------------------------------------- Forest

	public class ForestLlama : RidableLlama
	{
		[Constructable]
		public ForestLlama() : base( "a forest llama" ) { HuedMounts.Setup( this, HuedMounts.ForestHues ); }
		public ForestLlama( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	public class ForestZos : FrenziedOstard
	{
		[Constructable]
		public ForestZos() : base( "a forest zos" ) { HuedMounts.Setup( this, HuedMounts.ForestHues ); }
		public ForestZos( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}

	public class ForestOrn : DesertOstard
	{
		[Constructable]
		public ForestOrn() : base( "a forest orn" ) { HuedMounts.Setup( this, HuedMounts.ForestHues ); }
		public ForestOrn( Serial serial ) : base( serial ) { }
		public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
		public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); reader.ReadInt(); }
	}
}
