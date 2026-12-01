using System;
using Server.Mobiles;
using Server.Spells;

namespace Server.Misc
{
	/// <summary>
	/// Armour takes a little off spell damage against players. Settings are on
	/// the "Spell Armor" tab of [combat (CombatConfig.SpellArmor*).
	///
	/// Once the target's armour rating reaches the minimum, each point of it cuts
	/// a fixed amount of damage, never more than the cap percent of the spell.
	/// A player with no armor at all takes SpellNakedBonusPercent more instead.
	/// Hooked into both SpellHelper.Damage funnels, so every damage spell gets it.
	/// </summary>
	public static class SpellArmor
	{
		public static double Apply( Spell spell, Mobile target, double damage )
		{
			if ( spell == null || damage <= 0.0 )
				return damage;

			PlayerMobile player = target as PlayerMobile;

			if ( player == null )
				return damage;

			double armor = player.ArmorRating;

			// No armor at all: spells hit harder (its own setting, on whatever the toggle says).
			if ( armor <= 0.0 )
				return damage * ( 1.0 + ( CombatConfig.SpellNakedBonusPercent / 100.0 ) );

			if ( !CombatConfig.SpellArmorEnabled || damage <= 1.0 || armor < CombatConfig.SpellArmorMinimumAR )
				return damage;

			double cut = armor * CombatConfig.SpellArmorPerPoint;
			double cap = damage * ( CombatConfig.SpellArmorMaxPercent / 100.0 );

			if ( cut > cap )
				cut = cap;

			if ( cut <= 0.0 )
				return damage;

			damage -= cut;

			return damage < 1.0 ? 1.0 : damage;
		}
	}
}
