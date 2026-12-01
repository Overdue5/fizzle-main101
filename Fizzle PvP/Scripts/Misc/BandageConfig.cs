using System;

namespace Server.Misc
{
	/// <summary>
	/// The numbers behind bandaging, pulled out of Bandage.cs so they can be tuned
	/// live from the [combat gump. Only the pre-AoS branch is wired -- that is the
	/// one a T2A shard runs -- but the AoS figures are here too for completeness.
	/// </summary>
	public class BandageConfig
	{
		#region Timing

		/* Bandage speed no longer depends on dexterity.
		 *
		 * The old pre-AoS formula ran off dex -- a long self-heal scaled against a
		 * 120 reference, and three fixed bands for healing someone else. That made
		 * dex the deciding stat for how fast anyone could patch up. Every bandage
		 * now takes the same time, self or otherwise, rolled somewhere in the
		 * window below.
		 */
		[CombatSetting( "Bandages", "Heal seconds min", "Fastest a bandage can take. Dexterity is not used.", 0.1 )]
		public static double HealDelayMin = 5.0;

		[CombatSetting( "Bandages", "Heal seconds max", "Slowest a bandage can take. Dexterity is not used.", 0.1 )]
		public static double HealDelayMax = 6.0;

		[CombatSetting( "Bandages", "Resurrect extra", "Extra seconds added when the patient is dead.", 0.5 )]
		public static double ResurrectDelay = 5.0;

		[CombatSetting( "Bandages", "Range", "Tiles you may stray from the patient.", 1 )]
		public static int Range = 1;

		#endregion

		#region Healing amount

		/* Two ways to decide how much a bandage heals.
		 *
		 * Off (the default) keeps the skill formula below: anatomy and healing are
		 * divided down and added to a flat bonus, so the range climbs with skill.
		 * On ignores all of that and heals somewhere between the two figures that
		 * follow, which is the straightforward "bandages heal X to Y" setup.
		 */
		[CombatSetting( "Bandages", "Flat heal range", "On: heal between the min and max below, ignoring anatomy and healing skill.", 1 )]
		public static bool UseFlatHeal = false;

		[CombatSetting( "Bandages", "Flat min heal", "Fewest hit points a bandage restores when the flat range is on.", 1 )]
		public static double FlatMinHeal = 10.0;

		[CombatSetting( "Bandages", "Flat max heal", "Most hit points a bandage restores when the flat range is on.", 1 )]
		public static double FlatMaxHeal = 20.0;

		[CombatSetting( "Bandages", "Min anatomy divisor", "Anatomy per point of the minimum heal.", 0.5 )]
		public static double MinAnatomyDivisor = 5.0;

		[CombatSetting( "Bandages", "Min healing divisor", "Healing per point of the minimum heal.", 0.5 )]
		public static double MinHealingDivisor = 5.0;

		[CombatSetting( "Bandages", "Min flat bonus", "Flat hit points added to the minimum heal.", 1 )]
		public static double MinFlatBonus = 3.0;

		[CombatSetting( "Bandages", "Max anatomy divisor", "Anatomy per point of the maximum heal.", 0.5 )]
		public static double MaxAnatomyDivisor = 5.0;

		[CombatSetting( "Bandages", "Max healing divisor", "Healing per point of the maximum heal.", 0.5 )]
		public static double MaxHealingDivisor = 2.0;

		[CombatSetting( "Bandages", "Max flat bonus", "Flat hit points added to the maximum heal.", 1 )]
		public static double MaxFlatBonus = 10.0;

		[CombatSetting( "Bandages", "Slip penalty", "Hit points lost from the heal per slip.", 1 )]
		public static double SlipPenalty = 4.0;

		#endregion

		#region Success chance

		[CombatSetting( "Bandages", "Chance offset", "Added to healing skill before dividing.", 1 )]
		public static double ChanceOffset = 10.0;

		[CombatSetting( "Bandages", "Chance divisor", "Divides the total into a success chance.", 5 )]
		public static double ChanceDivisor = 100.0;

		[CombatSetting( "Bandages", "Chance slip penalty", "Success chance lost per slip.", 0.005 )]
		public static double ChanceSlipPenalty = 0.02;

		#endregion

		/// <summary>
		/// Seconds a bandage takes. The same for everyone -- neither dexterity nor
		/// whether the patient is yourself changes it. The parameters are kept so
		/// existing callers still compile, but only patientAlive is read.
		/// </summary>
		public static double GetDelay( bool onSelf, int dex, bool patientAlive )
		{
			double extra = patientAlive ? 0.0 : ResurrectDelay;

			double min = HealDelayMin;
			double max = HealDelayMax;

			if ( max < min )
			{
				double swap = min;
				min = max;
				max = swap;
			}

			if ( max <= min )
				return min + extra;

			return min + ( Utility.RandomDouble() * ( max - min ) ) + extra;
		}

		public static double GetMinHeal( double anatomy, double healing )
		{
			if ( UseFlatHeal )
				return Math.Min( FlatMinHeal, FlatMaxHeal );

			return Divide( anatomy, MinAnatomyDivisor ) + Divide( healing, MinHealingDivisor ) + MinFlatBonus;
		}

		public static double GetMaxHeal( double anatomy, double healing )
		{
			if ( UseFlatHeal )
				return Math.Max( FlatMinHeal, FlatMaxHeal );

			return Divide( anatomy, MaxAnatomyDivisor ) + Divide( healing, MaxHealingDivisor ) + MaxFlatBonus;
		}

		public static double GetChance( double healing, int slips )
		{
			double divisor = ChanceDivisor;

			if ( divisor == 0.0 )
				divisor = 1.0;

			return ( ( healing + ChanceOffset ) / divisor ) - ( slips * ChanceSlipPenalty );
		}

		private static double Divide( double value, double divisor )
		{
			return divisor == 0.0 ? value : value / divisor;
		}
	}
}
