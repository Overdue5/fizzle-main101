using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Xml;

namespace Server.Misc
{
	/// <summary>
	/// Marks a static field on <see cref="CombatConfig"/> as a live-tunable combat
	/// setting. Anything carrying this attribute is picked up automatically by the
	/// registry, shown in the [combat gump, and written to Data/CombatConfig.xml.
	/// Adding a new knob is a matter of adding a field -- nothing else to touch.
	/// </summary>
	[AttributeUsage( AttributeTargets.Field )]
	public class CombatSettingAttribute : Attribute
	{
		private string m_Category;
		private string m_Title;
		private string m_Description;
		private double m_Step;

		public string Category { get { return m_Category; } }
		public string Title { get { return m_Title; } }
		public string Description { get { return m_Description; } }
		public double Step { get { return m_Step; } }

		public CombatSettingAttribute( string category, string title, string description )
			: this( category, title, description, 1.0 )
		{
		}

		public CombatSettingAttribute( string category, string title, string description, double step )
		{
			m_Category = category;
			m_Title = title;
			m_Description = description;
			m_Step = step;
		}
	}

	/// <summary>One tunable value: the field behind it plus its presentation.</summary>
	public class CombatSettingInfo
	{
		private FieldInfo m_Field;
		private CombatSettingAttribute m_Attribute;
		private object m_Default;	// the base value: INX 2 where INX 2 sets it (see CombatPresets.BasePreset)
		private object m_Shipped;	// the value written in the code, before INX 2 was laid over it
		private int m_Index;

		public FieldInfo Field { get { return m_Field; } }
		public string Name { get { return m_Field.Name; } }
		public Type Type { get { return m_Field.FieldType; } }
		public string Category { get { return m_Attribute.Category; } }
		public string Title { get { return m_Attribute.Title; } }
		public string Description { get { return m_Attribute.Description; } }
		public double Step { get { return m_Attribute.Step; } }
		public object Default { get { return m_Default; } }
		public object Shipped { get { return m_Shipped; } }
		public int Index { get { return m_Index; } }

		public bool IsBoolean { get { return m_Field.FieldType == typeof( bool ); } }
		public bool IsInteger { get { return m_Field.FieldType == typeof( int ); } }

		public CombatSettingInfo( FieldInfo field, CombatSettingAttribute attribute, int index )
		{
			m_Field = field;
			m_Attribute = attribute;
			m_Index = index;
			m_Default = m_Shipped = field.GetValue( null );
		}

		/// <summary>Makes this value the setting's default (and its current value).</summary>
		public void SetBase( object value )
		{
			m_Default = value;
			Value = value;
		}

		/// <summary>Whether the live value is the one written in the code.</summary>
		public bool IsShipped
		{
			get { return Display == Format( m_Shipped ); }
		}

		/// <summary>Back to the value written in the code (presets start from here).</summary>
		public void ResetToShipped()
		{
			Value = m_Shipped;
		}

		public object Value
		{
			get { return m_Field.GetValue( null ); }
			set { m_Field.SetValue( null, value ); }
		}

		public bool IsDefault
		{
			get { return Display == Format( m_Default ); }
		}

		public string Display { get { return Format( Value ); } }

		private static string Format( object value )
		{
			if ( value is bool )
				return ( (bool) value ) ? "On" : "Off";

			if ( value is double )
				return ( (double) value ).ToString( "0.####", CultureInfo.InvariantCulture );

			return Convert.ToString( value, CultureInfo.InvariantCulture );
		}

		/// <summary>Reads text into a value of this setting's type, touching nothing.</summary>
		public bool TryParse( string text, out object result )
		{
			result = null;

			if ( text == null )
				return false;

			text = text.Trim();

			if ( text.Length == 0 )
				return false;

			try
			{
				if ( IsBoolean )
				{
					string lower = text.ToLower();

					if ( lower == "1" || lower == "on" || lower == "true" || lower == "yes" )
						result = true;
					else if ( lower == "0" || lower == "off" || lower == "false" || lower == "no" )
						result = false;
					else
						return false;
				}
				else if ( IsInteger )
				{
					result = int.Parse( text, CultureInfo.InvariantCulture );
				}
				else
				{
					result = double.Parse( text, NumberStyles.Float, CultureInfo.InvariantCulture );
				}
			}
			catch
			{
				return false;
			}

			return true;
		}

		/// <summary>Parses user input and applies it. Returns false on bad input.</summary>
		public bool TrySet( string text )
		{
			object parsed;

			if ( !TryParse( text, out parsed ) )
				return false;

			Value = parsed;

			return true;
		}

		/// <summary>Whether the live value already equals what this text describes.</summary>
		public bool Matches( string text )
		{
			object parsed;

			if ( !TryParse( text, out parsed ) )
				return false;

			return Object.Equals( parsed, Value );
		}

		/// <summary>Steps the value up or down by one increment, or flips a boolean.</summary>
		public void Nudge( int direction )
		{
			if ( IsBoolean )
			{
				Value = !( (bool) Value );
			}
			else if ( IsInteger )
			{
				int step = (int) Math.Max( 1.0, Math.Round( Step ) );
				Value = (int) Value + ( step * direction );
			}
			else
			{
				double current = (double) Value;
				double next = current + ( Step * direction );

				// Kill the floating point dust that accumulates from repeated stepping.
				Value = Math.Round( next, 6 );
			}
		}

		public void Reset()
		{
			Value = m_Default;
		}
	}

	/// <summary>
	/// Every combat number that used to be buried in BaseWeapon, gathered in one
	/// place so it can be edited live from the [combat gump. Changes take effect on
	/// the next swing and are written to Data/CombatConfig.xml as they are made.
	/// </summary>
	public class CombatConfig
	{
		#region Swing Speed

		[CombatSetting( "Combat", "Use sphere speed", "Flat swing times instead of the stamina formula." )]
		public static bool UseSphereSwingSpeed = true;

		[CombatSetting( "Combat", "Speed scalar", "Multiplies every swing time. Above 1.0 is slower.", 0.05 )]
		public static double SwingSpeedScalar = 1.0;

		[CombatSetting( "Combat", "Reference Dex", "The dexterity whose stock swing time weapons use.", 5 )]
		public static int ReferenceDex = 100;

		[CombatSetting( "Combat", "Minimum swing", "Nothing swings faster than this, in seconds.", 0.05 )]
		public static double MinimumSwingSeconds = 0.25;

		[CombatSetting( "Combat", "Dex affects players", "Whether dexterity still shifts the flat swing time." )]
		public static bool DexterityAffectsPlayers = true;

		[CombatSetting( "Combat", "Max Dex bonus", "Most dex above reference that can speed the swing.", 5 )]
		public static int MaxDexBonus = 25;

		[CombatSetting( "Combat", "Max Dex penalty", "Most dex below reference that can slow the swing.", 5 )]
		public static int MaxDexPenalty = -50;

		[CombatSetting( "Combat", "Dex bonus rate", "Fraction of swing time removed per point of bonus dex.", 0.001 )]
		public static double DexBonusRate = 0.008;

		[CombatSetting( "Combat", "Dex penalty rate", "Fraction of swing time added per point of missing dex.", 0.001 )]
		public static double DexPenaltyRate = 0.004;

		[CombatSetting( "Combat", "Discount animation", "Subtract the client swing animation from the wait." )]
		public static bool SubtractPlayerAnimationDelay = true;

		#endregion

		#region Animation

		[CombatSetting( "Combat", "Anim long swing cutoff", "Swings at or above this length use the long animation.", 0.1 )]
		public static double AnimationDelayThreshold = 4.3;

		[CombatSetting( "Combat", "Anim long seconds", "Seconds discounted for a slow weapon's swing animation.", 0.1 )]
		public static double AnimationDelayLong = 1.4;

		[CombatSetting( "Combat", "Anim short seconds", "Seconds discounted for a fast weapon's swing animation.", 0.1 )]
		public static double AnimationDelayShort = 1.0;

		#endregion

		#region Stock Swing Formulas

		[CombatSetting( "Combat", "Stock pre-AoS divisor", "Numerator of 15000 / ((Stam + 100) * Speed).", 500 )]
		public static double StockPreAosDivisor = 15000.0;

		[CombatSetting( "Combat", "Stock AoS divisor", "Numerator of the AoS delay formula.", 1000 )]
		public static double StockAosDivisor = 40000.0;

		[CombatSetting( "Combat", "Stock SE divisor", "Numerator of the SE delay formula.", 1000 )]
		public static double StockSEDivisor = 80000.0;

		[CombatSetting( "Combat", "Stock min ticks (SE)", "Floor on the SE swing, in quarter seconds.", 1 )]
		public static int StockMinimumTicks = 5;

		[CombatSetting( "Combat", "Stock min delay (AoS)", "Floor on the AoS swing, in seconds.", 0.05 )]
		public static double StockAosMinimumDelay = 1.25;

		[CombatSetting( "Combat", "Stock max speed bonus", "Cap on total swing speed increase, in percent.", 5 )]
		public static int StockMaxSwingSpeedBonus = 60;

		#endregion

		#region Hit Chance

		/* Imagine Nation ignore the defender's weapon skill entirely: the roll is
		 * the attacker's own weapon skill plus weighted tactics over a divisor,
		 * scaled by a flat percentage. Off by default; the preset turns it on.
		 */

		[CombatSetting( "Combat", "Sphere hit enabled", "Roll on attack skill and tactics, ignoring the defender." )]
		public static bool UseSphereHitChance = false;

		[CombatSetting( "Combat", "Sphere hit scalar", "Flat multiplier on the whole Sphere hit chance.", 0.01 )]
		public static double SphereHitScalar = 0.69;

		[CombatSetting( "Combat", "Sphere hit tactics weight", "How many times tactics counts toward the roll.", 0.5 )]
		public static double SphereHitTacticsWeight = 2.0;

		[CombatSetting( "Combat", "Sphere hit divisor", "Divides the combined skill total.", 10 )]
		public static double SphereHitDivisor = 300.0;

		[CombatSetting( "Combat", "Hit pre-AoS offset", "Added to attack and defense before comparing them.", 5 )]
		public static double OldHitChanceOffset = 50.0;

		[CombatSetting( "Combat", "Hit chance divisor", "Divides the defender's value. Higher means more misses.", 0.1 )]
		public static double HitChanceDivisor = 2.0;

		[CombatSetting( "Combat", "Hit pre-AoS floor", "Lowest possible hit chance, 0.0 to 1.0.", 0.01 )]
		public static double OldMinimumHitChance = 0.0;

		[CombatSetting( "Combat", "Hit pre-AoS ceiling", "Highest possible hit chance, 0.0 to 1.0.", 0.01 )]
		public static double OldMaximumHitChance = 1.0;

		[CombatSetting( "Combat", "Hit AoS offset", "Added to both values in the AoS formula.", 5 )]
		public static double AosHitChanceOffset = 20.0;

		[CombatSetting( "Combat", "Hit AoS floor", "Lowest possible AoS hit chance.", 0.01 )]
		public static double AosMinimumHitChance = 0.02;

		[CombatSetting( "Combat", "Hit max HCI", "Cap on Hit Chance Increase, in percent.", 5 )]
		public static int AosMaxHitChanceIncrease = 45;

		[CombatSetting( "Combat", "Hit max DCI", "Cap on Defense Chance Increase, in percent.", 5 )]
		public static int AosMaxDefendChanceIncrease = 45;

		#endregion

		#region Damage (Pre-AoS)

		[CombatSetting( "Combat", "Dmg tactics pivot", "Tactics at which damage is unchanged.", 5 )]
		public static double OldTacticsPivot = 50.0;

		[CombatSetting( "Combat", "Dmg tactics divisor", "Divides tactics above the pivot into a damage fraction.", 5 )]
		public static double OldTacticsDivisor = 100.0;

		[CombatSetting( "Combat", "Dmg str divisor", "Strength per 1% damage bonus.", 1 )]
		public static double OldStrengthDivisor = 5.0;

		[CombatSetting( "Combat", "Dmg anatomy divisor", "Anatomy per 1% damage bonus.", 1 )]
		public static double OldAnatomyDivisor = 5.0;

		[CombatSetting( "Combat", "Dmg anatomy GM bonus", "Extra damage fraction at grandmaster anatomy.", 0.05 )]
		public static double OldAnatomyGrandmasterBonus = 0.1;

		[CombatSetting( "Combat", "Dmg lumber divisor", "Lumberjacking per 1% axe damage bonus.", 1 )]
		public static double OldLumberjackDivisor = 5.0;

		[CombatSetting( "Combat", "Dmg lumber GM bonus", "Extra axe damage fraction at grandmaster lumberjacking.", 0.05 )]
		public static double OldLumberjackGrandmasterBonus = 0.1;

		[CombatSetting( "Combat", "Dmg quality bonus", "Damage fraction added per weapon quality level.", 0.05 )]
		public static double OldQualityBonusPerLevel = 0.2;

		[CombatSetting( "Combat", "Dmg GM threshold", "Skill value counted as grandmaster.", 5 )]
		public static double GrandmasterThreshold = 100.0;

		[CombatSetting( "Combat", "Dmg scale PvP damage", "Apply a scalar when the defender is a player." )]
		public static bool ScaleDamageVersusPlayers = true;

		[CombatSetting( "Combat", "Dmg PvP scalar", "Damage multiplier when the defender is a player.", 0.05 )]
		public static double DamageScalarVersusPlayer = 0.5;

		[CombatSetting( "Combat", "Dmg creature scalar", "Damage multiplier when the attacker is not a player.", 0.05 )]
		public static double DamageScalarFromCreature = 0.5;

		#endregion

		#region Pet emotes

		/* Tamed animals and mounts emote now and then. See Custom/PetEmotes.
		 * Chances are per pet, rolled once a minute, for pets of online players.
		 */

		[CombatSetting( "Pets", "Pet emotes", "Tamed animals and mounts emote, and now and then poop." )]
		public static bool PetEmotesEnabled = true;

		[CombatSetting( "Pets", "Hungry at loyalty", "Loyalty at or below this counts as hungry (100 is full, -10 an hour).", 5 )]
		public static int PetHungryLoyalty = 50;

		[CombatSetting( "Pets", "Hungry emote chance", "Chance a minute a hungry pet looks hungry or confused.", 0.01 )]
		public static double PetHungryEmoteChance = 0.10;

		[CombatSetting( "Pets", "Grunt chance", "Chance a minute a horse grunts and takes a poop (emote only).", 0.005 )]
		public static double PetGruntChance = 0.01;

		[CombatSetting( "Pets", "Poop chance", "Chance a minute a horse leaves dung you can pick up.", 0.001 )]
		public static double PetPoopChance = 0.002;

		/* Fizzle: monsters never dispel summons -- not the instant banish on
		 * melee (dragons, wyrms, ore elementals, golems...) and not by casting
		 * the Dispel spell. Players' Dispel is not affected.
		 */
		[CombatSetting( "Monsters", "Monsters dispel summons", "Monsters banish summons in melee and cast Dispel on them." )]
		public static bool MonstersDispelSummons = false;

		/* Fizzle, Sphere style: a wild monster chasing its target walks straight
		 * at it and does not work out a way around walls, so going behind cover
		 * shakes it off. Pets, summons and NPCs walking anywhere else still
		 * pathfind as normal.
		 */
		[CombatSetting( "Monsters", "Monster pathfinding", "Wild monsters path around walls to reach their target." )]
		public static bool MonsterPathfinding = false;

		#endregion

		#region Spell armor

		/* Armour cuts spell damage a little against players. See SpellArmor.cs.
		 * At the defaults, 81 AR takes about 4 off a spell and 58 AR about 3,
		 * never more than a quarter of it.
		 */

		[CombatSetting( "Spell Armor", "Armor cuts spells", "Armor rating takes a little off spell damage to players." )]
		public static bool SpellArmorEnabled = true;

		[CombatSetting( "Spell Armor", "Cut per AR point", "Damage removed for each point of armor rating.", 0.01 )]
		public static double SpellArmorPerPoint = 0.05;

		[CombatSetting( "Spell Armor", "Minimum AR", "Armor rating needed before it cuts anything.", 5 )]
		public static double SpellArmorMinimumAR = 0.0;

		[CombatSetting( "Spell Armor", "Max cut percent", "Most of a spell's damage armor can remove.", 5 )]
		public static double SpellArmorMaxPercent = 25.0;

		[CombatSetting( "Spell Armor", "Naked spell bonus", "Extra spell damage percent to a player with no armor. 0 is off.", 5 )]
		public static double SpellNakedBonusPercent = 10.0;

		#endregion

		#region Sphere damage (Imagine Nation Xtreme)

		/* Everything in this region is off or stock by default, so the server
		 * plays exactly as before until a preset (INX 2) or the gump turns it on.
		 * Formulas read from jyourstone/imaginenation, Scripts/Items/Weapons/BaseWeapon.cs,
		 * Items/Armor/BaseArmor.cs and Items/Shields/BaseShield.cs.
		 */

		[CombatSetting( "Sphere", "INX weapon table", "Weapons use INX damage, swing time and strength." )]
		public static bool UseInxWeaponTable = false;

		[CombatSetting( "Sphere", "Flat weapon damage", "Roll plus damage level only; no skill or stat bonus." )]
		public static bool FlatWeaponDamage = false;

		[CombatSetting( "Sphere", "Damage level step", "Level bonus is step x level - offset. INX 2.2.", 0.1 )]
		public static double DamageLevelStep = 2.0;

		[CombatSetting( "Sphere", "Damage level offset", "Taken off step x level. Legendary Vanq stays +14.", 0.1 )]
		public static double DamageLevelOffset = 1.0;

		[CombatSetting( "Sphere", "Slayer bonus", "Damage percent a slayer adds. Stock 100, INX 25.", 5 )]
		public static int SlayerBonusPercent = 100;

		[CombatSetting( "Sphere", "Silver vs players", "Damage percent when silver hits a player. INX -25.", 5 )]
		public static int SilverVersusPlayerPercent = 0;

		[CombatSetting( "Sphere", "Sphere armor absorb", "A player's total armor rating soaks every hit." )]
		public static bool UseSphereArmorAbsorb = false;

		[CombatSetting( "Sphere", "Absorb min divisor", "Least absorbed is armor rating / this.", 0.1 )]
		public static double SphereAbsorbMinDivisor = 4.3;

		[CombatSetting( "Sphere", "Absorb max divisor", "Most absorbed is armor rating / this.", 0.1 )]
		public static double SphereAbsorbMaxDivisor = 2.4;

		[CombatSetting( "Sphere", "Low absorb chance", "Chance a hit gets the reduced absorb.", 0.05 )]
		public static double SphereLowAbsorbChance = 0.2;

		[CombatSetting( "Sphere", "Low absorb divisor", "Reduced absorb is the normal roll / this.", 0.1 )]
		public static double SphereLowAbsorbDivisor = 1.5;

		[CombatSetting( "Sphere", "Naked damage scalar", "Damage multiplier on a player with no armor.", 0.05 )]
		public static double SphereNakedDamageScalar = 1.1;

		[CombatSetting( "Sphere", "Critical hit chance", "Chance a hit ignores armor for max damage.", 0.01 )]
		public static double SphereCriticalChance = 0.0;

		[CombatSetting( "Sphere", "Silver weapon vs undead", "Extra damage percent a Silver damage-level weapon does to undead.", 5 )]
		public static int SilverUndeadBonusPercent = 25;

		[CombatSetting( "Sphere", "Golden devastating blow", "Chance a Golden damage-level weapon lands a devastating blow (normal weapons 3%).", 0.01 )]
		public static double GoldenCriticalChance = 0.25;

		[CombatSetting( "Sphere", "INX spells", "Eval vs resist spell damage, INX paralyze and mana drain." )]
		public static bool UseInxSpells = false;

		[CombatSetting( "Sphere", "Sphere parry", "Parry chance parry^2/150000; blocks the whole hit." )]
		public static bool UseSphereParry = false;

		[CombatSetting( "Sphere", "Chaos/Order parry %", "Parry chance of Chaos, Order and Lord shields, as a percent of normal.", 1 )]
		public static int ChaosOrderParryPercent = 67;

		[CombatSetting( "Sphere", "Chaos/Order absorb %", "Melee damage a Chaos, Order or Lord shield parry absorbs, as a percent of normal.", 1 )]
		public static int ChaosOrderMeleeAbsorbPercent = 67;

		#endregion

		#region Damage (AoS)

		[CombatSetting( "Combat", "AoS dmg str scalar", "Damage percent per point of strength.", 0.025 )]
		public static double AosStrengthScalar = 0.300;

		[CombatSetting( "Combat", "AoS dmg str GM offset", "Extra damage percent at the strength threshold.", 0.25 )]
		public static double AosStrengthOffset = 5.00;

		[CombatSetting( "Combat", "AoS dmg anatomy scalar", "Damage percent per point of anatomy.", 0.025 )]
		public static double AosAnatomyScalar = 0.500;

		[CombatSetting( "Combat", "AoS dmg anatomy GM offset", "Extra damage percent at grandmaster anatomy.", 0.25 )]
		public static double AosAnatomyOffset = 5.00;

		[CombatSetting( "Combat", "AoS dmg tactics scalar", "Damage percent per point of tactics.", 0.025 )]
		public static double AosTacticsScalar = 0.625;

		[CombatSetting( "Combat", "AoS dmg tactics GM offset", "Extra damage percent at grandmaster tactics.", 0.25 )]
		public static double AosTacticsOffset = 6.25;

		[CombatSetting( "Combat", "AoS dmg lumber scalar", "Damage percent per point of lumberjacking.", 0.025 )]
		public static double AosLumberjackScalar = 0.200;

		[CombatSetting( "Combat", "AoS dmg lumber GM offset", "Extra axe damage percent at grandmaster lumberjacking.", 0.25 )]
		public static double AosLumberjackOffset = 10.00;

		[CombatSetting( "Combat", "AoS dmg bonus threshold", "Stat or skill value at which the offsets apply.", 5 )]
		public static double AosBonusThreshold = 100.0;

		[CombatSetting( "Combat", "AoS dmg max damage bonus", "Cap on total Damage Increase, in percent.", 5 )]
		public static int AosMaxDamageBonus = 100;

		#endregion

		#region Skills

		/* Sphere style skill gain: repetition counts.
		 *
		 * Stock keeps an anti-macro table of every target and spot a skill was
		 * used on and stops awarding gain after three uses inside five minutes.
		 * That is the rule that makes a tamer hunt for fresh animals and a thief
		 * for fresh pockets. Off, every attempt is eligible, so working the same
		 * horse over and over trains taming exactly as Sphere does.
		 */
		[CombatSetting( "Skills", "Repetition gain", "Sphere style: the same target keeps giving skill gain." )]
		public static bool RepetitionSkillGain = true;

		/* Re-taming an animal you already own trains taming.
		 *
		 * Stock short-circuits the skill check for a creature already on your
		 * owners list -- it succeeds without ever rolling, so nothing is gained.
		 * On, the roll happens anyway and the tame still always succeeds.
		 */
		[CombatSetting( "Skills", "Retame gives gain", "Taming an animal you already own still trains the skill." )]
		public static bool RetameGivesGain = true;

		#endregion

		#region Poison

		/* Dead. Poison lands the moment it is dealt, whatever the source.
		 *
		 * ApplyPoison no longer asks DelayedPoison anything, so this switch does
		 * nothing wherever it is left -- including in a CombatConfig.xml saved
		 * while the feature was still on. The file it used to drive is still in
		 * Scripts/Custom/DelayedPoison.cs if it is ever wanted back.
		 */
		[CombatSetting( "Poison", "Delayed poison", "Retired. Poison always lands instantly." )]
		public static bool DelayedPoisonEnabled = false;

		/* Being hurt ruins a cast. Read by Spell.CheckDisturb, which is reached
		 * from Mobile.Damage through Spell.OnCasterHurt, so this covers every
		 * source of damage: spells, weapons, poison ticks, fields.
		 */
		[CombatSetting( "Spells", "Damage interrupts casting", "Taking damage mid-cast fizzles the spell." )]
		public static bool DisturbOnDamage = true;

		[CombatSetting( "Poison", "Onset minimum", "Shortest wait before the venom kicks in, in seconds.", 0.5 )]
		public static double DelayedPoisonMinSeconds = 7.0;

		[CombatSetting( "Poison", "Onset maximum", "Longest wait before the venom kicks in, in seconds.", 0.5 )]
		public static double DelayedPoisonMaxSeconds = 15.0;

		[CombatSetting( "Poison", "Cure clears pending", "A cure spell scrubs venom that has not taken hold yet." )]
		public static bool DelayedPoisonCurable = true;

		/* Player against player, a landed poison spell always poisons.
		 *
		 * Magic resist against poison is all or nothing in stock -- a successful
		 * roll means no poison whatsoever, and at GM resist that is roughly a third
		 * of casts thrown away. Creatures keep their roll either way.
		 */
		/* Poisoning skill at or above this makes the poison spell unresistable.
		 * Below it, the target still gets the ordinary magic resist roll.
		 */
		[CombatSetting( "Poison", "Unresistable at poisoning", "Poisoning skill that makes the poison spell impossible to resist.", 5 )]
		public static double PoisonUnresistableAtSkill = 100.0;

		/* Poison no longer locks a target out of being healed.
		 *
		 * Stock refuses heal and greater heal on anyone poisoned -- "you can not
		 * heal that which is not damaged" is the wrong message for it, but the
		 * refusal is real, and it means a poisoned player cannot be kept up at all
		 * until someone lands a cure first. Mortal strike still blocks healing;
		 * that is what mortal strike is for.
		 */
		[CombatSetting( "Poison", "Poison blocks healing", "Heal and greater heal refuse a poisoned target." )]
		public static bool PoisonBlocksHealing = false;

		#endregion

		#region Registry

		private static List<CombatSettingInfo> m_Settings;
		private static List<string> m_Categories;
		private static bool m_Loading;

		public static List<CombatSettingInfo> Settings { get { EnsureBuilt(); return m_Settings; } }
		public static List<string> Categories { get { EnsureBuilt(); return m_Categories; } }

		private static void EnsureBuilt()
		{
			if ( m_Settings != null )
				return;

			m_Settings = new List<CombatSettingInfo>();
			m_Categories = new List<string>();

			// Spell settings live on their own class but share this registry, so the
			// gump, the XML file and the presets all reach them the same way.
			Scan( typeof( CombatConfig ) );
			Scan( typeof( SpellConfig ) );
			Scan( typeof( BandageConfig ) );
			Scan( typeof( RegenSettings ) );
			Scan( typeof( FameKarmaConfig ) );
			Scan( typeof( TownSummons ) );
			Scan( typeof( GuardRun ) );
			Scan( typeof( Server.Spells.FieldRules ) );
			Scan( typeof( Server.Regions.GuardedRegion ) );
		}

		private static void Scan( Type type )
		{
			FieldInfo[] fields = type.GetFields( BindingFlags.Public | BindingFlags.Static );

			for ( int i = 0; i < fields.Length; ++i )
			{
				object[] attributes = fields[i].GetCustomAttributes( typeof( CombatSettingAttribute ), false );

				if ( attributes.Length == 0 )
					continue;

				CombatSettingAttribute attribute = (CombatSettingAttribute) attributes[0];
				CombatSettingInfo setting = new CombatSettingInfo( fields[i], attribute, m_Settings.Count );

				m_Settings.Add( setting );

				if ( !m_Categories.Contains( attribute.Category ) )
					m_Categories.Add( attribute.Category );
			}
		}

		public static CombatSettingInfo GetSetting( int index )
		{
			EnsureBuilt();

			if ( index < 0 || index >= m_Settings.Count )
				return null;

			return m_Settings[index];
		}

		public static CombatSettingInfo GetSetting( string name )
		{
			EnsureBuilt();

			for ( int i = 0; i < m_Settings.Count; ++i )
			{
				if ( Insensitive.Equals( m_Settings[i].Name, name ) )
					return m_Settings[i];
			}

			return null;
		}

		public static List<CombatSettingInfo> GetSettings( string category )
		{
			EnsureBuilt();

			List<CombatSettingInfo> list = new List<CombatSettingInfo>();

			for ( int i = 0; i < m_Settings.Count; ++i )
			{
				if ( m_Settings[i].Category == category )
					list.Add( m_Settings[i] );
			}

			return list;
		}

		public static void ResetAll()
		{
			EnsureBuilt();

			for ( int i = 0; i < m_Settings.Count; ++i )
				m_Settings[i].Reset();

			Save();
		}

		public static void ResetCategory( string category )
		{
			List<CombatSettingInfo> list = GetSettings( category );

			for ( int i = 0; i < list.Count; ++i )
				list[i].Reset();

			Save();
		}

		#endregion

		#region Persistence

		public static string FilePath
		{
			get { return Path.Combine( Core.BaseDirectory, "Data/CombatConfig.xml" ); }
		}

		/// <summary>Runs before the world loads, so the first swing already uses the saved values.</summary>
		public static void Configure()
		{
			EnsureBuilt();

			// Fizzle: INX 2 is the base. Its values become every setting's default
			// before the saved file is read, so a fresh server runs INX 2 and
			// Reset / Reset All go back to INX 2. Saved tweaks still load on top.
			CombatPresets.MakeBase();

			Load();
		}

		public static void Load()
		{
			string path = FilePath;

			if ( !File.Exists( path ) )
				return;

			m_Loading = true;

			try
			{
				XmlDocument document = new XmlDocument();
				document.Load( path );

				XmlElement root = document["combatConfig"];

				if ( root == null )
					return;

				foreach ( XmlElement element in root.GetElementsByTagName( "setting" ) )
				{
					string name = element.GetAttribute( "name" );

					if ( name == null || name.Length == 0 )
						continue;

					CombatSettingInfo setting = GetSetting( name );

					if ( setting == null )
					{
						Console.WriteLine( "CombatConfig: unknown setting '{0}' in {1}, ignored.", name, path );
						continue;
					}

					if ( !setting.TrySet( element.InnerText ) )
						Console.WriteLine( "CombatConfig: bad value for '{0}' in {1}, left at default.", name, path );
				}
			}
			catch ( Exception e )
			{
				Console.WriteLine( "CombatConfig: failed to read {0} -- {1}", path, e.Message );
			}
			finally
			{
				m_Loading = false;
			}
		}

		/// <summary>Writes the whole file. Called after every change made through the gump.</summary>
		public static void Save()
		{
			if ( m_Loading )
				return;

			EnsureBuilt();

			// Regeneration is the one group whose values the core caches rather than
			// reading each tick, so it needs a push after any edit.
			RegenSettings.Apply();
			RegenSettings.Save();

			string path = FilePath;

			try
			{
				string directory = Path.GetDirectoryName( path );

				if ( directory != null && directory.Length > 0 && !Directory.Exists( directory ) )
					Directory.CreateDirectory( directory );

				// Write to a temporary file first so a crash mid-write cannot leave a
				// truncated config behind.
				string temporary = path + ".tmp";

				using ( StreamWriter stream = new StreamWriter( temporary ) )
				{
					XmlTextWriter writer = new XmlTextWriter( stream );

					writer.Formatting = Formatting.Indented;
					writer.IndentChar = '\t';
					writer.Indentation = 1;

					writer.WriteStartDocument( true );
					writer.WriteStartElement( "combatConfig" );
					writer.WriteAttributeString( "saved", DateTime.Now.ToString( "s" ) );

					string category = null;

					for ( int i = 0; i < m_Settings.Count; ++i )
					{
						CombatSettingInfo setting = m_Settings[i];

						if ( setting.Category != category )
						{
							category = setting.Category;
							writer.WriteComment( " " + category + " " );
						}

						writer.WriteStartElement( "setting" );
						writer.WriteAttributeString( "name", setting.Name );
						writer.WriteString( RawValue( setting ) );
						writer.WriteEndElement();
					}

					writer.WriteEndElement();
					writer.WriteEndDocument();
					writer.Close();
				}

				if ( File.Exists( path ) )
					File.Delete( path );

				File.Move( temporary, path );
			}
			catch ( Exception e )
			{
				Console.WriteLine( "CombatConfig: failed to write {0} -- {1}", path, e.Message );
			}
		}

		/// <summary>Culture-invariant round-trippable form, unlike the display string.</summary>
		private static string RawValue( CombatSettingInfo setting )
		{
			object value = setting.Value;

			if ( value is bool )
				return ( (bool) value ) ? "true" : "false";

			if ( value is double )
				return ( (double) value ).ToString( "R", CultureInfo.InvariantCulture );

			return Convert.ToString( value, CultureInfo.InvariantCulture );
		}

		#endregion
	}
}
