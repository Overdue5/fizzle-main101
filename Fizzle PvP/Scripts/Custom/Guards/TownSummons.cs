using System;
using Server;
using Server.Mobiles;
using Server.Spells;
using Server.Spells.Eighth;

namespace Server.Misc
{
	/* Fizzle: the big summons work in guarded towns, at a price.
	 *
	 * Allowed in town: Blade Spirits, Summon Daemon, Air / Earth / Fire / Water
	 * Elemental and Energy Vortex. Summon Creature stays blocked, as stock.
	 *
	 *  - Summoning one inside a guarded town makes the caster criminal (grey),
	 *    so guards can be called on the caster too.
	 *  - Every one of these summons (in town or out) gets karma -2000..-3000, so
	 *    it is red like any evil monster.
	 *  - They count as town monsters for GuardedRegion.CallGuards: anyone saying
	 *    "guards" within 14 tiles gets them killed (shared with the limit of 5
	 *    monsters per call).
	 */
	public static class TownSummons
	{
		[CombatSetting( "Sphere", "Summons in town", "Blade Spirits, Daemon, the four elementals and Energy Vortex can be cast in guarded towns." )]
		public static bool AllowInTown = true;

		[CombatSetting( "Sphere", "Guards on summons", "Saying \"guards\" in town sends guards after those summons." )]
		public static bool GuardsOnSummons = true;

		[CombatSetting( "Sphere", "Town summon is criminal", "Summoning one of them inside a guarded town makes the caster criminal." )]
		public static bool CriminalInTown = true;

		[CombatSetting( "Sphere", "Summon karma min", "Those summons get karma between this and the max below (red).", 100 )]
		public static int SummonKarmaMin = -3000;

		[CombatSetting( "Sphere", "Summon karma max", "Upper end of the summons' karma.", 100 )]
		public static int SummonKarmaMax = -2000;

		/// <summary>Spells that may be cast in town while AllowInTown is on.</summary>
		public static bool IsTownSummonSpell( ISpell spell )
		{
			if ( !AllowInTown )
				return false;

			return spell is Server.Spells.Fifth.BladeSpiritsSpell
				|| spell is SummonDaemonSpell
				|| spell is AirElementalSpell || spell is EarthElementalSpell
				|| spell is FireElementalSpell || spell is WaterElementalSpell
				|| spell is EnergyVortexSpell;
		}

		/// <summary>A summon from one of those spells, which guards may be called on.</summary>
		public static bool IsGuardableSummon( Mobile m )
		{
			if ( !GuardsOnSummons )
				return false;

			BaseCreature bc = m as BaseCreature;

			if ( bc == null || !bc.Summoned || bc.Deleted || !bc.Alive )
				return false;

			return IsTownSummonType( bc );
		}

		/// <summary>The creature types those spells summon.</summary>
		public static bool IsTownSummonType( BaseCreature bc )
		{
			return bc is BladeSpirits
				|| bc is Daemon || bc is SummonedDaemon
				|| bc is AirElemental || bc is SummonedAirElemental
				|| bc is EarthElemental || bc is SummonedEarthElemental
				|| bc is FireElemental || bc is SummonedFireElemental
				|| bc is WaterElemental || bc is SummonedWaterElemental
				|| bc is EnergyVortex;
		}

		/// <summary>Called from BaseCreature.Summon once the summon is in the world.</summary>
		public static void OnSummoned( BaseCreature creature, Mobile caster )
		{
			if ( creature == null || creature.Deleted || !IsTownSummonType( creature ) )
				return;

			int min = Math.Min( SummonKarmaMin, SummonKarmaMax );
			int max = Math.Max( SummonKarmaMin, SummonKarmaMax );

			creature.Karma = Utility.RandomMinMax( min, max );

			if ( !CriminalInTown || caster == null || caster.AccessLevel > AccessLevel.Player )
				return;

			Server.Regions.GuardedRegion town = (Server.Regions.GuardedRegion) creature.Region.GetRegion( typeof( Server.Regions.GuardedRegion ) );

			if ( town == null )
				town = (Server.Regions.GuardedRegion) caster.Region.GetRegion( typeof( Server.Regions.GuardedRegion ) );

			if ( town != null && !town.IsDisabled() )
				caster.CriminalAction( true );
		}
	}
}
