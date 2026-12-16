using System;
using System.Collections.Generic;

namespace Server.Misc
{
	/// <summary>
	/// A named bundle of combat settings that can be dropped onto the live server in
	/// one action from the [combat gump. A preset holds text, not typed values, so it
	/// reads the same way the gump's own entry boxes do and needs no upkeep when a
	/// setting changes type.
	/// </summary>
	public class CombatPreset
	{
		private string m_Name;
		private string m_Description;
		private List<string> m_Names;
		private List<string> m_Values;

		public string Name { get { return m_Name; } }
		public string Description { get { return m_Description; } }

		public CombatPreset( string name, string description )
		{
			m_Name = name;
			m_Description = description;
			m_Names = new List<string>();
			m_Values = new List<string>();
		}

		public CombatPreset Set( string settingName, string value )
		{
			m_Names.Add( settingName );
			m_Values.Add( value );

			return this;
		}

		public CombatPreset Set( string settingName, bool value )
		{
			return Set( settingName, value ? "true" : "false" );
		}

		/// <summary>Makes this preset's values the defaults of their settings (no file write).</summary>
		public void MakeBase()
		{
			for ( int i = 0; i < m_Names.Count; ++i )
			{
				CombatSettingInfo setting = CombatConfig.GetSetting( m_Names[i] );
				object parsed;

				if ( setting == null || !setting.TryParse( m_Values[i], out parsed ) )
				{
					Console.WriteLine( "CombatPresets: base preset setting '{0}' could not be used.", m_Names[i] );
					continue;
				}

				setting.SetBase( parsed );
			}
		}

		/// <summary>Applies the preset and writes the file. Returns anything it could not set.</summary>
		public List<string> Apply()
		{
			List<string> problems = new List<string>();

			// Everything goes back to its shipped value (the one in the code, not the
			// INX 2 base) first, so each preset means exactly what it always did and
			// switching never leaves a stray setting from the previous one behind.
			List<CombatSettingInfo> all = CombatConfig.Settings;

			for ( int i = 0; i < all.Count; ++i )
				all[i].ResetToShipped();

			for ( int i = 0; i < m_Names.Count; ++i )
			{
				CombatSettingInfo setting = CombatConfig.GetSetting( m_Names[i] );

				if ( setting == null )
					problems.Add( m_Names[i] + " (no such setting)" );
				else if ( !setting.TrySet( m_Values[i] ) )
					problems.Add( m_Names[i] + " (could not read '" + m_Values[i] + "')" );
			}

			CombatConfig.Save();

			return problems;
		}

		/// <summary>
		/// Whether the server currently matches this preset exactly: every listed
		/// value in place, and everything else still at its default.
		/// </summary>
		public bool IsActive
		{
			get
			{
				for ( int i = 0; i < m_Names.Count; ++i )
				{
					CombatSettingInfo setting = CombatConfig.GetSetting( m_Names[i] );

					if ( setting == null || !setting.Matches( m_Values[i] ) )
						return false;
				}

				List<CombatSettingInfo> all = CombatConfig.Settings;

				for ( int i = 0; i < all.Count; ++i )
				{
					if ( all[i].IsShipped || m_Names.Contains( all[i].Name ) )
						continue;

					return false;
				}

				return true;
			}
		}
	}

	/// <summary>The presets offered by the [combat gump.</summary>
	public class CombatPresets
	{
		/// <summary>Fizzle: the preset whose values are the defaults of every setting.</summary>
		public const string BasePreset = "INX 2";

		/// <summary>Lays the base preset (INX 2) over the shipped values as the defaults.</summary>
		public static void MakeBase()
		{
			foreach ( CombatPreset preset in All )
			{
				if ( preset.Name == BasePreset )
				{
					preset.MakeBase();
					return;
				}
			}

			Console.WriteLine( "CombatPresets: base preset '{0}' not found; shipped values stay the defaults.", BasePreset );
		}

		private static List<CombatPreset> m_Presets;

		public static List<CombatPreset> All
		{
			get
			{
				if ( m_Presets == null )
					Build();

				return m_Presets;
			}
		}

		public static CombatPreset Get( int index )
		{
			List<CombatPreset> list = All;

			if ( index < 0 || index >= list.Count )
				return null;

			return list[index];
		}

		private static void Build()
		{
			m_Presets = new List<CombatPreset>();

			m_Presets.Add( new CombatPreset(
				"Stock Values",
				"The values written in the code, before INX 2 (the default) is laid over them." ) );

			/* Overdue5's casting, from their MagerySpell.cs. Their per-circle tables
			 * are already the shipped defaults of SpellConfig, so this preset only
			 * needs to make sure the system is switched on -- Apply resets everything
			 * else to default first, which is exactly their numbers.
			 */
			m_Presets.Add( new CombatPreset(
				"Overdue5 Casting",
				"Their cast times, mana, fizzle window and resist formula." )
				.Set( "Enabled", true )
				.Set( "StaffCastsFree", true ) );

			// The stock RunUO casting rules, for comparison against the above.
			m_Presets.Add( new CombatPreset(
				"Stock Casting",
				"Hands casting speed, mana, fizzle and resist back to RunUO." )
				.Set( "Enabled", false ) );

			/* Imagine Nation, read from jyourstone/imaginenation.
			 *
			 * Swing speed (BaseWeapon.GetDelay): weapon Speed is a swing duration in
			 * hundredths of a second, adjusted by dexterity either side of 100 within
			 * a +25 / -50 band, at 0.008 and 0.004 a point. Players get the client
			 * swing animation discounted -- 1.4s for weapons of 4.3s or slower, 1.0s
			 * otherwise -- and there is no lower bound at all.
			 *
			 * Their dexterity term is written as += , which makes high dexterity swing
			 * SLOWER, against the intent of their own comment. Ours subtracts. The
			 * magnitudes below are theirs; the sign is the corrected one.
			 *
			 * Accuracy (BaseWeapon.CheckHit): 0.69 * ((attack skill + tactics * 2) / 300),
			 * with the defender's weapon skill playing no part.
			 *
			 * Their damage formula is NOT included. It lives past the point where
			 * their BaseWeapon.cs could be read, so nothing here touches the damage
			 * settings and those stay at RunUO defaults.
			 */
			m_Presets.Add( new CombatPreset(
				"Imagine Nation",
				"Their swing speed and accuracy. Damage left at RunUO defaults." )
				.Set( "UseSphereSwingSpeed", true )
				.Set( "SwingSpeedScalar", "1.75" )
				.Set( "ReferenceDex", "100" )
				.Set( "MinimumSwingSeconds", "0" )
				.Set( "DexterityAffectsPlayers", true )
				.Set( "MaxDexBonus", "25" )
				.Set( "MaxDexPenalty", "-50" )
				.Set( "DexBonusRate", "0.008" )
				.Set( "DexPenaltyRate", "0.004" )
				.Set( "SubtractPlayerAnimationDelay", true )
				.Set( "AnimationDelayThreshold", "4.3" )
				.Set( "AnimationDelayLong", "1.4" )
				.Set( "AnimationDelayShort", "1.0" )
				.Set( "UseSphereHitChance", true )
				.Set( "SphereHitScalar", "0.69" )
				.Set( "SphereHitTacticsWeight", "2" )
				.Set( "SphereHitDivisor", "300" ) );

			/* INX 2: Imagine Nation Xtreme in full, read from jyourstone/imaginenation.
			 *
			 * Everything the Imagine Nation preset has (swing speed and accuracy),
			 * plus what that one had to leave out:
			 *
			 *  - Their weapon table (InxWeaponTable.cs): min/max damage, swing time
			 *    in hundredths of a second (Spear 3.51s, Katana 3.31s, Halberd 6.16s)
			 *    and strength requirement, so the speed scalar goes back to 1.0.
			 *  - Damage is the weapon roll plus 2.2 x level - 1 (Ruin +1 ... Vanq +10).
			 *    No strength, tactics, anatomy, quality or durability bonus, and no
			 *    PvP or creature damage scalar.
			 *  - Armor: a player's total armor rating soaks AR/4.3 to AR/2.4 per hit,
			 *    20% of hits only two thirds of that; naked players take 10% more.
			 *  - 5% critical hits ignore armor: weapon max damage + half its level bonus.
			 *  - Spells (InxSpellTable.cs): Eval Int against Magic Resist is built into
			 *    each damage spell, with armour mattering for Fireball, Energy Bolt,
			 *    Explosion and Flamestrike against players. Paralyze 30s + magery/4
			 *    (x0.65 resisted), Mana Drain unresisted and returned after 12s,
			 *    Chain Lightning 40-74 split between targets. The resist roll itself
			 *    is already theirs (SpellConfig's resist defaults).
			 *
			 * Left at Fizzle's own rules on purpose: slayers (+100%), silver weapons
			 * against players (no change) and shield parry. The Sphere tab still has
			 * INX values for those if they're wanted later (25, -25, Sphere parry on).
			 *
			 * Their dexterity term still uses the corrected sign (high dex faster).
			 * Cast times, mana, poison and bandages are left at the shipped defaults.
			 */
			m_Presets.Add( new CombatPreset(
				"INX 2",
				"Imagine Nation weapons, swing, hit, damage, armor and spells." )
				.Set( "UseSphereSwingSpeed", true )
				.Set( "UseInxWeaponTable", true )
				.Set( "SwingSpeedScalar", "1.0" )
				.Set( "ReferenceDex", "100" )
				.Set( "MinimumSwingSeconds", "0" )
				.Set( "DexterityAffectsPlayers", true )
				.Set( "MaxDexBonus", "25" )
				.Set( "MaxDexPenalty", "-50" )
				.Set( "DexBonusRate", "0.008" )
				.Set( "DexPenaltyRate", "0.004" )
				.Set( "SubtractPlayerAnimationDelay", true )
				.Set( "AnimationDelayThreshold", "4.3" )
				.Set( "AnimationDelayLong", "1.4" )
				.Set( "AnimationDelayShort", "1.0" )
				.Set( "UseSphereHitChance", true )
				.Set( "SphereHitScalar", "0.69" )
				.Set( "SphereHitTacticsWeight", "2" )
				.Set( "SphereHitDivisor", "300" )
				.Set( "FlatWeaponDamage", true )
				.Set( "DamageLevelStep", "2.2" )
				.Set( "DamageLevelOffset", "1.0" )
				.Set( "ScaleDamageVersusPlayers", false )
				.Set( "UseSphereArmorAbsorb", true )
				.Set( "SphereAbsorbMinDivisor", "4.3" )
				.Set( "SphereAbsorbMaxDivisor", "2.4" )
				.Set( "SphereLowAbsorbChance", "0.2" )
				.Set( "SphereLowAbsorbDivisor", "1.5" )
				.Set( "SphereNakedDamageScalar", "1.1" )
				.Set( "SphereCriticalChance", "0.05" )
				.Set( "UseInxSpells", true ) );
		}
	}
}
