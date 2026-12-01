using System;
using System.Collections.Generic;

namespace Server.Misc
{
	/// <summary>One weapon's numbers on Imagine Nation Xtreme.</summary>
	public class InxWeaponStats
	{
		public readonly int MinDamage;
		public readonly int MaxDamage;
		public readonly int Speed;       // swing time in hundredths of a second
		public readonly int StrRequired;

		public InxWeaponStats( int min, int max, int speed, int str )
		{
			MinDamage = min;
			MaxDamage = max;
			Speed = speed;
			StrRequired = str;
		}
	}

	/// <summary>
	/// Imagine Nation Xtreme weapon stats, read from jyourstone/imaginenation
	/// (Scripts/Items/Weapons, the Old* overrides). Used when
	/// CombatConfig.UseInxWeaponTable is on; otherwise weapons keep their own.
	///
	/// Speed is their swing time in hundredths of a second (Spear 351 = 3.51s),
	/// fed straight into the sphere swing timer in place of the RunUO speed
	/// conversion. Their ML weapons were never converted (speeds like 41), so
	/// those are left out and keep their stock stats. A weapon class that is
	/// not listed uses the nearest listed base class, else its own stats.
	/// </summary>
	public static class InxWeaponTable
	{
		private static readonly Dictionary<string, InxWeaponStats> m_Table = new Dictionary<string, InxWeaponStats>()
		{
			{ "Axe",                new InxWeaponStats(  18,  33, 383,  35 ) },
			{ "Bardiche",           new InxWeaponStats(  19,  48, 516,  40 ) },
			{ "BattleAxe",          new InxWeaponStats(  18,  36, 429,  40 ) },
			{ "BlackStaff",         new InxWeaponStats(  15,  33, 391,  35 ) },
			{ "BladedStaff",        new InxWeaponStats(  14,  16, 383,  40 ) },
			{ "Bokuto",             new InxWeaponStats(   9,  11, 298,  20 ) },
			{ "BoneHarvester",      new InxWeaponStats(  13,  15, 391,  25 ) },
			{ "Bow",                new InxWeaponStats(  13,  20, 338,  20 ) },
			{ "Broadsword",         new InxWeaponStats(  10,  25, 334,  25 ) },
			{ "ButcherKnife",       new InxWeaponStats(   2,   5, 200,   5 ) },
			{ "Cleaver",            new InxWeaponStats(   2,   5, 200,  10 ) },
			{ "Club",               new InxWeaponStats(  12,  19, 302,  10 ) },
			{ "CompositeBow",       new InxWeaponStats(  15,  17, 520,  45 ) },
			{ "CrescentBlade",      new InxWeaponStats(  11,  14, 323,  55 ) },
			{ "Crossbow",           new InxWeaponStats(  14,  30, 418,  30 ) },
			{ "Cutlass",            new InxWeaponStats(  12,  24, 332,  10 ) },
			{ "Dagger",             new InxWeaponStats(   1,   4, 200,   1 ) },
			{ "Daisho",             new InxWeaponStats(  13,  15, 362,  40 ) },
			{ "DoubleAxe",          new InxWeaponStats(  19,  36, 401,  45 ) },
			{ "DoubleBladedStaff",  new InxWeaponStats(  12,  13, 314,  50 ) },
			{ "ExecutionersAxe",    new InxWeaponStats(  24,  33, 408,  35 ) },
			{ "Fists",              new InxWeaponStats(   1,   8, 220,   0 ) },
			{ "GnarledStaff",       new InxWeaponStats(  14,  33, 392,  20 ) },
			{ "Halberd",            new InxWeaponStats(  20,  57, 616,  45 ) },
			{ "HammerPick",         new InxWeaponStats(  20,  45, 604,  35 ) },
			{ "Hatchet",            new InxWeaponStats(  15,  28, 342,  15 ) },
			{ "HeavyCrossbow",      new InxWeaponStats(  27,  39, 683,  40 ) },
			{ "JukaBow",            new InxWeaponStats(  13,  20, 338,  80 ) },
			{ "Kama",               new InxWeaponStats(   9,  11, 290,  15 ) },
			{ "Katana",             new InxWeaponStats(  13,  24, 331,  10 ) },
			{ "Kryss",              new InxWeaponStats(  11,  18, 248,  10 ) },
			{ "Lajatang",           new InxWeaponStats(  16,  18, 290,  65 ) },
			{ "Lance",              new InxWeaponStats(  17,  18, 537,  95 ) },
			{ "LargeBattleAxe",     new InxWeaponStats(  22,  40, 455,  40 ) },
			{ "Longsword",          new InxWeaponStats(  13,  30, 401,  25 ) },
			{ "Mace",               new InxWeaponStats(  12,  33, 441,  20 ) },
			{ "MagicWand",          new InxWeaponStats(   2,   6, 400,   0 ) },
			{ "Maul",               new InxWeaponStats(  16,  29, 431,  20 ) },
			{ "NoDachi",            new InxWeaponStats(  16,  18, 400,  40 ) },
			{ "Nunchaku",           new InxWeaponStats(  11,  13, 323,  15 ) },
			{ "Pickaxe",            new InxWeaponStats(   1,  15, 400,  25 ) },
			{ "Pike",               new InxWeaponStats(  14,  16, 383,  50 ) },
			{ "Pitchfork",          new InxWeaponStats(   4,  16, 333,  15 ) },
			{ "QuarterStaff",       new InxWeaponStats(   9,  35, 355,  30 ) },
			{ "RepeatingCrossbow",  new InxWeaponStats(  10,  12, 356,  30 ) },
			{ "Sai",                new InxWeaponStats(   9,  11, 290,  15 ) },
			{ "Scepter",            new InxWeaponStats(  14,  17, 450,  40 ) },
			{ "Scimitar",           new InxWeaponStats(  12,  25, 342,  10 ) },
			{ "Scythe",             new InxWeaponStats(  25,  39, 475,  45 ) },
			{ "ShepherdsCrook",     new InxWeaponStats(   3,  12, 450,  10 ) },
			{ "ShortSpear",         new InxWeaponStats(  15,  29, 306,  15 ) },
			{ "SkinningKnife",      new InxWeaponStats(   1,  10, 362,   5 ) },
			{ "Spear",              new InxWeaponStats(  15,  34, 351,  30 ) },
			{ "Tekagi",             new InxWeaponStats(  10,  12, 298,  10 ) },
			{ "Tessen",             new InxWeaponStats(  10,  12, 310,  10 ) },
			{ "Tetsubo",            new InxWeaponStats(  12,  14, 333,  35 ) },
			{ "ThinLongsword",      new InxWeaponStats(   8,  34, 396,  25 ) },
			{ "TribalSpear",        new InxWeaponStats(  13,  30, 362,  30 ) },
			{ "TwoHandedAxe",       new InxWeaponStats(  19,  41, 430,  35 ) },
			{ "VikingSword",        new InxWeaponStats(  12,  35, 442,  40 ) },
			{ "Wakizashi",          new InxWeaponStats(  11,  13, 338,  20 ) },
			{ "WarAxe",             new InxWeaponStats(  13,  26, 350,  35 ) },
			{ "WarFork",            new InxWeaponStats(  16,  27, 390,  35 ) },
			{ "WarHammer",          new InxWeaponStats(  29,  47, 618,  40 ) },
			{ "WarMace",            new InxWeaponStats(  14,  30, 420,  30 ) },
			{ "Yumi",               new InxWeaponStats(  18,  20, 520,  35 ) },
		};

		private static readonly Dictionary<Type, InxWeaponStats> m_Cache = new Dictionary<Type, InxWeaponStats>();

		/// <summary>The INX stats for this weapon, or null when the table is off or has no entry.</summary>
		public static InxWeaponStats Get( Server.Items.BaseWeapon weapon )
		{
			if ( weapon == null || Core.AOS || !CombatConfig.UseInxWeaponTable )
				return null;

			Type type = weapon.GetType();
			InxWeaponStats stats;

			if ( m_Cache.TryGetValue( type, out stats ) )
				return stats;

			stats = null;

			for ( Type t = type; t != null && t != typeof( Server.Items.BaseWeapon ); t = t.BaseType )
			{
				if ( m_Table.TryGetValue( t.Name, out stats ) )
					break;
			}

			m_Cache[type] = stats;
			return stats;
		}
	}
}
