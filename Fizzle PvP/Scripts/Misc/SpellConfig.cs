using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using Server.Mobiles;
using Server.Spells;

namespace Server.Misc
{
	/// <summary>How a target's armour rating feeds into a spell's damage.</summary>
	public enum SpellArmorMode
	{
		/// <summary>Armour is ignored.</summary>
		None = 0,

		/// <summary>Flat bonuses against light armour, as Overdue5's Fireball does.</summary>
		StepBonus = 1,

		/// <summary>Damage is doubled then armour subtracted, as their Energy Bolt does.</summary>
		DoubleMinusArmor = 2,

		/// <summary>Armour scales up quadratically, as their Explosion does.</summary>
		Quadratic = 3
	}

	/// <summary>
	/// Everything tunable about one spell. A field left at <see cref="Inherit"/>
	/// falls back to the circle table, so a spell only carries the numbers that
	/// actually differ from its circle.
	/// </summary>
	public class SpellSetting
	{
		public const double Inherit = -1.0;

		private string m_Name;
		private SpellCircle m_Circle;

		public string Name { get { return m_Name; } }
		public SpellCircle Circle { get { return m_Circle; } }
		public int CircleIndex { get { return (int) m_Circle; } }

		/// <summary>Seconds to cast from the spellbook. Inherit uses the circle table.</summary>
		public double CastDelay = Inherit;

		/// <summary>Seconds to cast from a scroll. Inherit uses the circle table.</summary>
		public double ScrollCastDelay = Inherit;

		/// <summary>Mana for a book cast. Inherit uses the circle table.</summary>
		public double Mana = Inherit;

		/// <summary>Mana for a scroll cast. Inherit divides the book cost by the scroll divisor.</summary>
		public double ScrollMana = Inherit;

		/// <summary>
		/// Flat damage before the skill difference is added. Inherit means the spell
		/// keeps whatever formula is written into its own script and ignores the rest
		/// of this record's damage fields.
		/// </summary>
		public double DamageBase = Inherit;

		/// <summary>Flat damage from a scroll. Inherit uses <see cref="DamageBase"/>.</summary>
		public double ScrollDamageBase = Inherit;

		/// <summary>Divides (caster magery - target resist) into bonus damage.</summary>
		public double DamageDivisor = 10.0;

		public SpellArmorMode ArmorMode = SpellArmorMode.None;

		/// <summary>Floor and ceiling applied after armour. Inherit means unbounded.</summary>
		public double DamageMin = Inherit;
		public double DamageMax = Inherit;

		/* Sphere damage. A flat roll between two numbers, with no skill difference,
		 * no armour mode and no scroll variant -- fireball is 10 to 18 whoever
		 * throws it. Set, this replaces the whole formula above.
		 */
		public double RollMin = Inherit;
		public double RollMax = Inherit;

		/// <summary>Magery needed to cast at all. Inherit means circle x 10.</summary>
		public double SkillReq = Inherit;

		/* What the spell does when it is not damage: stat points for a curse or a
		 * buff, hit points for a heal. Rolled between the two.
		 */
		public double EffectMin = Inherit;
		public double EffectMax = Inherit;

		/// <summary>How long it lasts, in seconds. Rolled between the two.</summary>
		public double DurationMin = Inherit;
		public double DurationMax = Inherit;

		public bool HasDamage { get { return DamageBase >= 0.0 || RollMin >= 0.0; } }

		/// <summary>A flat Sphere damage roll rather than the skill based formula.</summary>
		public bool HasRoll { get { return RollMin >= 0.0 && RollMax >= RollMin; } }

		public bool HasEffect { get { return EffectMin >= 0.0 && EffectMax >= EffectMin; } }

		public bool HasDuration { get { return DurationMin >= 0.0 && DurationMax >= DurationMin; } }

		public SpellSetting( string name, SpellCircle circle )
		{
			m_Name = name;
			m_Circle = circle;
		}

		public SpellSetting Timing( double castDelay, double scrollCastDelay )
		{
			CastDelay = castDelay;
			ScrollCastDelay = scrollCastDelay;
			return this;
		}

		public SpellSetting Costs( double mana, double scrollMana )
		{
			Mana = mana;
			ScrollMana = scrollMana;
			return this;
		}

		public SpellSetting Damage( double damageBase, double scrollDamageBase, double divisor )
		{
			DamageBase = damageBase;
			ScrollDamageBase = scrollDamageBase;
			DamageDivisor = divisor;
			return this;
		}

		public SpellSetting Armor( SpellArmorMode mode, double min, double max )
		{
			ArmorMode = mode;
			DamageMin = min;
			DamageMax = max;
			return this;
		}

		/// <summary>Sphere: flat damage roll, no skill and no armour.</summary>
		public SpellSetting Roll( double min, double max )
		{
			RollMin = min;
			RollMax = max;
			return this;
		}

		/// <summary>Sphere: magery needed to cast it at all.</summary>
		public SpellSetting Requires( double skill )
		{
			SkillReq = skill;
			return this;
		}

		/// <summary>Sphere: stat points, or hit points healed.</summary>
		public SpellSetting Effect( double min, double max )
		{
			EffectMin = min;
			EffectMax = max;
			return this;
		}

		/// <summary>Sphere: how long it lasts, in seconds.</summary>
		public SpellSetting Lasts( double min, double max )
		{
			DurationMin = min;
			DurationMax = max;
			return this;
		}
	}

	/// <summary>
	/// Casting speed, mana, fizzle chance, resist and damage for every magery spell,
	/// editable live from the [combat gump and saved to Data/SpellConfig.xml.
	/// </summary>
	public class SpellConfig
	{
		#region Circle tables

		/* Overdue5's numbers. Their MagerySpell.GetCastDelay switches on the circle
		 * and gives scrolls their own, faster figure from the third circle up; a
		 * handful of spells then override the whole thing with a flat value of
		 * their own, which is what the per-spell records below carry.
		 */

		[CombatSetting( "Spells", "Book cast 1st", "Seconds to cast a first circle spell from the book.", 0.05 )]
		public static double CastDelay1 = 0.75;

		[CombatSetting( "Spells", "Book cast 2nd", "Seconds to cast a second circle spell from the book.", 0.05 )]
		public static double CastDelay2 = 1.00;

		[CombatSetting( "Spells", "Book cast 3rd", "Seconds to cast a third circle spell from the book.", 0.05 )]
		public static double CastDelay3 = 2.10;

		[CombatSetting( "Spells", "Book cast 4th", "Seconds to cast a fourth circle spell from the book.", 0.05 )]
		public static double CastDelay4 = 2.10;

		[CombatSetting( "Spells", "Book cast 5th", "Seconds to cast a fifth circle spell from the book.", 0.05 )]
		public static double CastDelay5 = 3.20;

		[CombatSetting( "Spells", "Book cast 6th", "Seconds to cast a sixth circle spell from the book.", 0.05 )]
		public static double CastDelay6 = 3.20;

		[CombatSetting( "Spells", "Book cast 7th", "Seconds to cast a seventh circle spell from the book.", 0.05 )]
		public static double CastDelay7 = 3.20;

		[CombatSetting( "Spells", "Book cast 8th", "Seconds to cast an eighth circle spell from the book.", 0.05 )]
		public static double CastDelay8 = 4.30;

		// Fizzle: unused -- scrolls cast at book speed.
		public static double ScrollCastDelay1 = 0.75;

		// Fizzle: unused -- scrolls cast at book speed.
		public static double ScrollCastDelay2 = 1.00;

		// Fizzle: unused -- scrolls cast at book speed.
		public static double ScrollCastDelay3 = 1.00;

		// Fizzle: unused -- scrolls cast at book speed.
		public static double ScrollCastDelay4 = 1.00;

		// Fizzle: unused -- scrolls cast at book speed.
		public static double ScrollCastDelay5 = 2.10;

		// Fizzle: unused -- scrolls cast at book speed.
		public static double ScrollCastDelay6 = 2.10;

		// Fizzle: unused -- scrolls cast at book speed.
		public static double ScrollCastDelay7 = 2.10;

		// Fizzle: unused -- scrolls cast at book speed.
		public static double ScrollCastDelay8 = 3.10;

		[CombatSetting( "Spells", "PvP cast 1st", "First circle cast time inside a slow-cast region.", 0.05 )]
		public static double PvPCastDelay1 = 0.75;

		[CombatSetting( "Spells", "PvP cast 2nd", "Second circle cast time inside a slow-cast region.", 0.05 )]
		public static double PvPCastDelay2 = 1.80;

		[CombatSetting( "Spells", "PvP cast 3rd", "Third circle cast time inside a slow-cast region.", 0.05 )]
		public static double PvPCastDelay3 = 2.10;

		[CombatSetting( "Spells", "PvP cast 4th", "Fourth circle cast time inside a slow-cast region.", 0.05 )]
		public static double PvPCastDelay4 = 2.10;

		[CombatSetting( "Spells", "PvP cast 5th", "Fifth circle cast time inside a slow-cast region.", 0.05 )]
		public static double PvPCastDelay5 = 3.20;

		[CombatSetting( "Spells", "PvP cast 6th", "Sixth circle cast time inside a slow-cast region.", 0.05 )]
		public static double PvPCastDelay6 = 3.20;

		[CombatSetting( "Spells", "PvP cast 7th", "Seventh circle cast time inside a slow-cast region.", 0.05 )]
		public static double PvPCastDelay7 = 3.20;

		[CombatSetting( "Spells", "PvP cast 8th", "Eighth circle cast time inside a slow-cast region.", 0.05 )]
		public static double PvPCastDelay8 = 4.30;

		[CombatSetting( "Spells", "Mana 1st", "Mana for a first circle spell.", 1 )]
		public static int Mana1 = 4;

		[CombatSetting( "Spells", "Mana 2nd", "Mana for a second circle spell.", 1 )]
		public static int Mana2 = 6;

		[CombatSetting( "Spells", "Mana 3rd", "Mana for a third circle spell.", 1 )]
		public static int Mana3 = 9;

		[CombatSetting( "Spells", "Mana 4th", "Mana for a fourth circle spell.", 1 )]
		public static int Mana4 = 11;

		[CombatSetting( "Spells", "Mana 5th", "Mana for a fifth circle spell.", 1 )]
		public static int Mana5 = 14;

		[CombatSetting( "Spells", "Mana 6th", "Mana for a sixth circle spell.", 1 )]
		public static int Mana6 = 20;

		[CombatSetting( "Spells", "Mana 7th", "Mana for a seventh circle spell.", 1 )]
		public static int Mana7 = 40;

		[CombatSetting( "Spells", "Mana 8th", "Mana for an eighth circle spell.", 1 )]
		public static int Mana8 = 50;

		[CombatSetting( "Spells", "Wand Cast Time", "Fixed cast time for a wand, whatever the circle.", 0.1 )]
		public static double WandCastDelay = 1.5;

		/* Fizzle: a scroll casts exactly like the book -- same speed, damage and
		 * skill check -- and costs the book's mana divided by this, rounded up.
		 * 2.0 = half (Flame Strike 40 -> 20). Renamed from ScrollManaDivisor so an
		 * old saved 1.755 does not carry over.
		 */
		[CombatSetting( "Spells", "Scroll mana divisor", "A scroll costs the book's mana divided by this, rounded up.", 0.05 )]
		public static double ScrollManaDivider = 2.0;

		[CombatSetting( "Spells", "Use Spell Config", "Off hands casting speed, mana and resist back to the stock code." )]
		public static bool Enabled = true;

		[CombatSetting( "Spells", "Staff Cast Free", "Staff cast instantly and spend no mana." )]
		public static bool StaffCastsFree = true;

		#endregion

		#region Fizzle and resist

		/* GetCastSkills: avg = ChanceLength * circle, with a scroll counting two
		 * circles lower. Their window is deliberately lopsided -- a wide margin
		 * below and almost none above -- so seventh circle never fizzles at
		 * grandmaster while eighth still does about one cast in ten.
		 */

		[CombatSetting( "Spells", "Fizzle Step", "Skill each circle adds to the required cast skill.", 0.5 )]
		public static double FizzleChanceLength = 100.0 / 7.0;

		[CombatSetting( "Spells", "Fizzle Spread", "Width of the cast skill window before scaling.", 1 )]
		public static double FizzleChanceOffset = 20.0;

		[CombatSetting( "Spells", "Fizzle Low Scalar", "Multiplies the spread below the average. Higher is easier.", 0.05 )]
		public static double FizzleMinScalar = 1.25;

		[CombatSetting( "Spells", "Fizzle High Divisor", "Divides the spread above the average. Higher is easier.", 0.1 )]
		public static double FizzleMaxDivisor = 5.6;

		[CombatSetting( "Spells", "Scroll Circle Bonus", "Circles a scroll counts lower when checking fizzle.", 1 )]
		public static int FizzleScrollCircleBonus = 2;

		/* GetResistPercentForCircle: the better of a flat fifth of the target's
		 * resist, or their resist less the caster's magery advantage, halved.
		 */

		[CombatSetting( "Spells", "Resist flat divisor", "Resist skill over this is the floor on resist chance.", 0.5 )]
		public static double ResistFlatDivisor = 5.0;

		[CombatSetting( "Spells", "Resist caster offset", "Subtracted from the caster's magery first.", 1 )]
		public static double ResistCasterOffset = 20.0;

		[CombatSetting( "Spells", "Resist caster divisor", "Divides the caster's magery advantage.", 0.5 )]
		public static double ResistCasterDivisor = 5.0;

		[CombatSetting( "Spells", "Resist circle penalty", "Resist lost per circle of the spell.", 0.5 )]
		public static double ResistCirclePenalty = 5.0;

		[CombatSetting( "Spells", "Resist final divisor", "Halves the result, as their comment intends.", 0.5 )]
		public static double ResistFinalDivisor = 2.0;

		[CombatSetting( "Spells", "Resist gain cap", "Cap on the passive resist gain check each offensive spell runs.", 5 )]
		public static double ResistGainCap = 30.0;

		/// <summary>
		/// Sphere rules: a spell you have the magery for never fails on its own.
		/// There is no roll against your skill at the end of a cast -- meet the
		/// requirement and it goes off. Spells can still be lost to a broken line
		/// of sight, an interruption, or a target that walked away.
		/// </summary>
		[CombatSetting( "Spells", "No skill fizzle", "Sphere rules: a spell you have the skill for always succeeds.", 1.0 )]
		public static bool NoSkillFizzle = true;

		/// <summary>
		/// Refuse a cast the caster has not got the magery for, rather than letting
		/// them burn the mana on a spell that was always going to fail.
		/// </summary>
		[CombatSetting( "Spells", "Enforce skill req", "Refuse a spell the caster lacks the magery for.", 1.0 )]
		public static bool EnforceSkillReq = true;

		#endregion

		#region Sphere lookups

		/* Magic resist against flat Sphere damage.
		 *
		 * At the mark below, damage is exactly what the table says and never a
		 * point more -- a master resister knows what a flamestrike costs. Every
		 * point short of it is a chance for the spell to bite deeper: the gap
		 * decides both how often that happens and how much it adds, so an
		 * untrained target is hit harder more of the time, and someone halfway
		 * there sees it about half the time for about half the extra.
		 *
		 * Resist never reduces damage below the table. It buys certainty, not
		 * mitigation, which is what keeps the flat numbers meaningful.
		 */
		[CombatSetting( "Spells", "Resist flat at skill", "Magic resist at or above this takes exactly the table damage.", 5 )]
		public static double ResistFlatAtSkill = 100.0;

		[CombatSetting( "Spells", "Resist shortfall bonus", "Most extra damage, as a percent, against zero magic resist.", 1 )]
		public static double ResistShortfallBonusPercent = 15.0;

		/// <summary>
		/// Adds the occasional extra bite to a flat roll when the target has not
		/// mastered magic resist. Returns the damage unchanged at or above the mark.
		/// </summary>
		public static double AddResistShortfall( double damage, double resistSkill )
		{
			double mark = ResistFlatAtSkill;

			if ( mark <= 0.0 || resistSkill >= mark )
				return damage;

			if ( resistSkill < 0.0 )
				resistSkill = 0.0;

			// 0 at the mark, 1 with no resist at all.
			double shortfall = ( mark - resistSkill ) / mark;

			// The same figure is the chance, so the extra arrives often at low
			// resist and rarely just short of the mark.
			if ( shortfall <= Utility.RandomDouble() )
				return damage;

			double bonus = damage * ( ResistShortfallBonusPercent / 100.0 ) * shortfall;

			// Always worth at least a point, or the roll would be wasted.
			if ( bonus < 1.0 )
				bonus = 1.0;

			return damage + bonus;
		}

		/// <summary>Magery needed to cast, falling back to circle x 10.</summary>
		public static double GetSkillReq( SpellSetting setting, int circle )
		{
			if ( setting != null && setting.SkillReq >= 0.0 )
				return setting.SkillReq;

			return ( circle + 1 ) * 10.0;
		}

		/// <summary>
		/// The spell's rolled effect -- stat points, or hit points healed -- or -1
		/// when the record carries none and the spell should keep its own formula.
		/// </summary>
		public static int GetEffect( SpellSetting setting )
		{
			if ( !Enabled || setting == null || !setting.HasEffect )
				return -1;

			return Utility.RandomMinMax( (int) setting.EffectMin, (int) setting.EffectMax );
		}

		/// <summary>
		/// How long the spell lasts, or TimeSpan.Zero when the record carries no
		/// duration and the spell should keep its own.
		/// </summary>
		public static TimeSpan GetDuration( SpellSetting setting )
		{
			if ( !Enabled || setting == null || !setting.HasDuration )
				return TimeSpan.Zero;

			double min = setting.DurationMin;
			double max = setting.DurationMax;

			return TimeSpan.FromSeconds( min + ( ( max - min ) * Utility.RandomDouble() ) );
		}

		#endregion

		#region Registry

		private static Dictionary<string, SpellSetting> m_ByName;
		private static List<SpellSetting> m_Ordered;

		public static List<SpellSetting> All
		{
			get
			{
				if ( m_Ordered == null )
					Build();

				return m_Ordered;
			}
		}

		public static SpellSetting Get( string name )
		{
			if ( m_ByName == null )
				Build();

			SpellSetting setting;

			return m_ByName.TryGetValue( name, out setting ) ? setting : null;
		}

		public static SpellSetting Get( Spell spell )
		{
			if ( spell == null || spell.Info == null )
				return null;

			return Get( spell.Info.Name );
		}

		private static SpellSetting Add( string name, SpellCircle circle )
		{
			SpellSetting setting = new SpellSetting( name, circle );

			m_Ordered.Add( setting );
			m_ByName[name] = setting;

			return setting;
		}

		private static void Build()
		{
			m_Ordered = new List<SpellSetting>();
			m_ByName = new Dictionary<string, SpellSetting>();

			/* Sphere 51a table, transcribed from alter_realm0_spell1..60.
			 *
			 * Timing is the Sphere cast_time, given to book and scroll alike --
			 * Sphere has no separate scroll speed. Costs is manause, doubled up for
			 * the same reason. Roll is the Sphere effect range for damage spells,
			 * flat with no skill or armour in it. Effect is the same range where it
			 * means stat points or hit points instead. Lasts is the duration in
			 * seconds, with Sphere's "2*60.0,3*60.0" written out. Requires is
			 * skillreq -- circle x 10, so a first circle spell needs 10 magery.
			 */

			// First circle
			Add( "Clumsy", SpellCircle.First )
				.Timing( 0.7, 0.7 ).Costs( 4, 4 ).Requires( 10.0 )
				.Effect( 5, 10 ).Lasts( 120, 180 );
			Add( "Create Food", SpellCircle.First )
				.Timing( 4.5, 4.5 ).Costs( 25, 25 ).Requires( 10.0 );
			Add( "Feeblemind", SpellCircle.First )
				.Timing( 0.7, 0.7 ).Costs( 4, 4 ).Requires( 10.0 )
				.Effect( 5, 10 ).Lasts( 120, 180 );
			Add( "Heal", SpellCircle.First )
				.Timing( 1.5, 1.5 ).Costs( 4, 4 ).Requires( 10.0 )
				.Effect( 1, 5 );
			Add( "Magic Arrow", SpellCircle.First )
				.Timing( 0.7, 0.7 ).Costs( 4, 4 ).Requires( 10.0 )
				.Roll( 2, 5 );
			Add( "Night Sight", SpellCircle.First )
				.Timing( 0.5, 0.5 ).Costs( 4, 4 ).Requires( 10.0 )
				.Lasts( 180, 600 );
			Add( "Reactive Armor", SpellCircle.First )
				.Timing( 1.5, 1.5 ).Costs( 4, 4 ).Requires( 10.0 )
				.Effect( 2, 10 ).Lasts( 180, 300 );
			Add( "Weaken", SpellCircle.First )
				.Timing( 0.7, 0.7 ).Costs( 4, 4 ).Requires( 10.0 )
				.Effect( 5, 16 ).Lasts( 120, 180 );

			// Second circle
			Add( "Agility", SpellCircle.Second )
				.Timing( 1.0, 1.0 ).Costs( 6, 6 ).Requires( 20.0 )
				.Effect( 5, 20 ).Lasts( 120, 180 );
			Add( "Cunning", SpellCircle.Second )
				.Timing( 1.0, 1.0 ).Costs( 6, 6 ).Requires( 20.0 )
				.Effect( 5, 20 ).Lasts( 120, 180 );
			Add( "Cure", SpellCircle.Second )
				.Timing( 1.0, 1.0 ).Costs( 6, 6 ).Requires( 20.0 );
			Add( "Harm", SpellCircle.Second )
				.Timing( 1.2, 1.2 ).Costs( 8, 8 ).Requires( 20.0 )
				.Roll( 4, 8 );
			Add( "Magic Trap", SpellCircle.Second )
				.Timing( 0.8, 0.8 ).Costs( 6, 6 ).Requires( 20.0 );
			Add( "Magic Untrap", SpellCircle.Second )
				.Timing( 0.8, 0.8 ).Costs( 6, 6 ).Requires( 20.0 );
			Add( "Protection", SpellCircle.Second )
				.Timing( 1.0, 1.0 ).Costs( 6, 6 ).Requires( 20.0 )
				.Effect( 2, 10 ).Lasts( 180, 300 );
			Add( "Strength", SpellCircle.Second )
				.Timing( 1.0, 1.0 ).Costs( 6, 6 ).Requires( 20.0 )
				.Effect( 5, 15 ).Lasts( 120, 180 );

			// Third circle
			Add( "Bless", SpellCircle.Third )
				.Timing( 1.5, 1.5 ).Costs( 9, 9 ).Requires( 30.0 )
				.Effect( 5, 15 ).Lasts( 120, 180 );
			Add( "Fireball", SpellCircle.Third )
				.Timing( 1.5, 1.5 ).Costs( 9, 9 ).Requires( 30.0 )
				.Roll( 10, 18 );
			Add( "Magic Lock", SpellCircle.Third )
				.Timing( 1.0, 1.0 ).Costs( 9, 9 ).Requires( 30.0 );
			Add( "Poison", SpellCircle.Third )
				.Timing( 1.5, 1.5 ).Costs( 9, 9 ).Requires( 30.0 )
				.Lasts( 1, 15 );
			Add( "Telekinesis", SpellCircle.Third )
				.Timing( 2.0, 2.0 ).Costs( 9, 9 ).Requires( 30.0 );
			Add( "Teleport", SpellCircle.Third )
				.Timing( 2.5, 2.5 ).Costs( 9, 9 ).Requires( 30.0 );
			Add( "Unlock", SpellCircle.Third )
				.Timing( 1.0, 1.0 ).Costs( 9, 9 ).Requires( 30.0 );
			Add( "Wall of Stone", SpellCircle.Third )
				.Timing( 2.0, 2.0 ).Costs( 25, 25 ).Requires( 30.0 )
				.Lasts( 30, 90 );

			// Fourth circle
			Add( "Arch Cure", SpellCircle.Fourth )
				.Timing( 2.0, 2.0 ).Costs( 11, 11 ).Requires( 40.0 );
			Add( "Arch Protection", SpellCircle.Fourth )
				.Timing( 2.0, 2.0 ).Costs( 11, 11 ).Requires( 40.0 )
				.Effect( 5, 15 );
			Add( "Curse", SpellCircle.Fourth )
				.Timing( 2.3, 2.3 ).Costs( 11, 11 ).Requires( 40.0 )
				.Effect( 5, 15 ).Lasts( 10, 60 );
			Add( "Fire Field", SpellCircle.Fourth )
				.Timing( 4.0, 4.0 ).Costs( 25, 25 ).Requires( 40.0 )
				.Roll( 1, 6 ).Lasts( 10, 20 );
			Add( "Greater Heal", SpellCircle.Fourth )
				.Timing( 3.0, 3.0 ).Costs( 11, 11 ).Requires( 40.0 )
				.Effect( 20, 40 );
			Add( "Lightning", SpellCircle.Fourth )
				.Timing( 2.2, 2.2 ).Costs( 11, 11 ).Requires( 40.0 )
				.Roll( 10, 20 );
			Add( "Mana Drain", SpellCircle.Fourth )
				.Timing( 2.3, 2.3 ).Costs( 11, 11 ).Requires( 40.0 );
			Add( "Recall", SpellCircle.Fourth )
				.Timing( 4.0, 4.0 ).Costs( 11, 11 ).Requires( 40.0 );

			// Fifth circle
			Add( "Blade Spirits", SpellCircle.Fifth )
				.Timing( 5.0, 5.0 ).Costs( 40, 40 ).Requires( 50.0 )
				.Lasts( 60, 120 );
			Add( "Dispel Field", SpellCircle.Fifth )
				.Timing( 2.5, 2.5 ).Costs( 14, 14 ).Requires( 50.0 );
			Add( "Incognito", SpellCircle.Fifth )
				.Timing( 2.5, 2.5 ).Costs( 14, 14 ).Requires( 50.0 )
				.Lasts( 60, 120 );
			Add( "Magic Reflection", SpellCircle.Fifth )
				.Timing( 2.5, 2.5 ).Costs( 14, 14 ).Requires( 50.0 )
				.Lasts( 240, 480 );
			Add( "Mind Blast", SpellCircle.Fifth )
				.Timing( 2.5, 2.5 ).Costs( 14, 14 ).Requires( 50.0 )
				.Roll( 15, 25 );
			Add( "Paralyze", SpellCircle.Fifth )
				.Timing( 2.5, 2.5 ).Costs( 24, 24 ).Requires( 50.0 )
				.Lasts( 10, 15 );
			Add( "Poison Field", SpellCircle.Fifth )
				.Timing( 4.0, 4.0 ).Costs( 14, 14 ).Requires( 50.0 )
				.Roll( 1, 10 ).Lasts( 10, 20 );
			Add( "Summon Creature", SpellCircle.Fifth )
				.Timing( 5.5, 5.5 ).Costs( 14, 14 ).Requires( 50.0 )
				.Lasts( 180, 300 );

			// Sixth circle
			Add( "Dispel", SpellCircle.Sixth )
				.Timing( 3.0, 3.0 ).Costs( 20, 20 ).Requires( 60.0 );
			Add( "Energy Bolt", SpellCircle.Sixth )
				.Timing( 3.0, 3.0 ).Costs( 20, 20 ).Requires( 60.0 )
				.Roll( 30, 40 );
			Add( "Explosion", SpellCircle.Sixth )
				.Timing( 3.0, 3.0 ).Costs( 20, 20 ).Requires( 60.0 )
				.Roll( 20, 40 );
			Add( "Invisibility", SpellCircle.Sixth )
				.Timing( 3.0, 3.0 ).Costs( 20, 20 ).Requires( 60.0 )
				.Lasts( 180, 300 );
			Add( "Mark", SpellCircle.Sixth )
				.Timing( 3.0, 3.0 ).Costs( 20, 20 ).Requires( 60.0 );
			Add( "Mass Curse", SpellCircle.Sixth )
				.Timing( 4.8, 4.8 ).Costs( 20, 20 ).Requires( 60.0 )
				.Effect( 1, 5 );
			Add( "Paralyze Field", SpellCircle.Sixth )
				.Timing( 3.5, 3.5 ).Costs( 20, 20 ).Requires( 60.0 )
				.Lasts( 20, 30 );
			Add( "Reveal", SpellCircle.Sixth )
				.Timing( 3.0, 3.0 ).Costs( 20, 20 ).Requires( 60.0 );

			// Seventh circle
			Add( "Chain Lightning", SpellCircle.Seventh )
				.Timing( 4.0, 4.0 ).Costs( 50, 50 ).Requires( 70.0 )
				.Roll( 10, 20 );
			Add( "Energy Field", SpellCircle.Seventh )
				.Timing( 3.5, 3.5 ).Costs( 40, 40 ).Requires( 70.0 )
				.Lasts( 40, 90 );
			Add( "Flamestrike", SpellCircle.Seventh )
				.Timing( 3.5, 3.5 ).Costs( 40, 40 ).Requires( 70.0 )
				.Roll( 35, 50 );
			Add( "Gate Travel", SpellCircle.Seventh )
				.Timing( 4.0, 4.0 ).Costs( 40, 40 ).Requires( 70.0 )
				.Lasts( 15, 15 );
			Add( "Mana Vampire", SpellCircle.Seventh )
				.Timing( 5.0, 5.0 ).Costs( 40, 40 ).Requires( 70.0 );
			Add( "Mass Dispel", SpellCircle.Seventh )
				.Timing( 3.5, 3.5 ).Costs( 40, 40 ).Requires( 70.0 );
			Add( "Meteor Swarm", SpellCircle.Seventh )
				.Timing( 4.0, 4.0 ).Costs( 40, 40 ).Requires( 70.0 )
				.Roll( 35, 50 );
			Add( "Polymorph", SpellCircle.Seventh )
				.Timing( 6.5, 6.5 ).Costs( 40, 40 ).Requires( 70.0 )
				.Lasts( 300, 480 );

			// Eighth circle
			Add( "Earthquake", SpellCircle.Eighth )
				.Timing( 4.3, 4.3 ).Costs( 50, 50 ).Requires( 80.0 )
				.Roll( 30, 45 );
			Add( "Energy Vortex", SpellCircle.Eighth )
				.Timing( 7.0, 7.0 ).Costs( 50, 50 ).Requires( 80.0 )
				.Lasts( 60, 90 );
			Add( "Resurrection", SpellCircle.Eighth )
				.Timing( 4.3, 4.3 ).Costs( 50, 50 ).Requires( 80.0 );

			/* The elementals share the air elemental's line -- spell 60 is the last
			 * the Sphere table gives, and 61 through 64 are the same cast, cost and
			 * summon length in every Sphere table that carries them.
			 */
			Add( "Air Elemental", SpellCircle.Eighth )
				.Timing( 4.3, 4.3 ).Costs( 50, 50 ).Requires( 80.0 )
				.Lasts( 120, 180 );
			Add( "Summon Daemon", SpellCircle.Eighth )
				.Timing( 4.3, 4.3 ).Costs( 50, 50 ).Requires( 80.0 )
				.Lasts( 120, 180 );
			Add( "Earth Elemental", SpellCircle.Eighth )
				.Timing( 4.3, 4.3 ).Costs( 50, 50 ).Requires( 80.0 )
				.Lasts( 120, 180 );
			Add( "Fire Elemental", SpellCircle.Eighth )
				.Timing( 4.3, 4.3 ).Costs( 50, 50 ).Requires( 80.0 )
				.Lasts( 120, 180 );
			Add( "Water Elemental", SpellCircle.Eighth )
				.Timing( 4.3, 4.3 ).Costs( 50, 50 ).Requires( 80.0 )
				.Lasts( 120, 180 );
		}

		#endregion

		#region Lookups used by the spell code

		private static int Clamp( int circle )
		{
			if ( circle < 0 )
				return 0;

			return circle > 7 ? 7 : circle;
		}

		/* The per-circle numbers are separate fields rather than arrays so the
		 * settings registry can find them by reflection and the gump can edit them
		 * like anything else. These switches put them back into a table shape.
		 */

		public static double BookCastDelay( int circle )
		{
			switch ( Clamp( circle ) )
			{
				case 0: return CastDelay1;
				case 1: return CastDelay2;
				case 2: return CastDelay3;
				case 3: return CastDelay4;
				case 4: return CastDelay5;
				case 5: return CastDelay6;
				case 6: return CastDelay7;
				default: return CastDelay8;
			}
		}

		public static double ScrollCastDelay( int circle )
		{
			switch ( Clamp( circle ) )
			{
				case 0: return ScrollCastDelay1;
				case 1: return ScrollCastDelay2;
				case 2: return ScrollCastDelay3;
				case 3: return ScrollCastDelay4;
				case 4: return ScrollCastDelay5;
				case 5: return ScrollCastDelay6;
				case 6: return ScrollCastDelay7;
				default: return ScrollCastDelay8;
			}
		}

		public static double PvPCastDelay( int circle )
		{
			switch ( Clamp( circle ) )
			{
				case 0: return PvPCastDelay1;
				case 1: return PvPCastDelay2;
				case 2: return PvPCastDelay3;
				case 3: return PvPCastDelay4;
				case 4: return PvPCastDelay5;
				case 5: return PvPCastDelay6;
				case 6: return PvPCastDelay7;
				default: return PvPCastDelay8;
			}
		}

		public static int CircleMana( int circle )
		{
			switch ( Clamp( circle ) )
			{
				case 0: return Mana1;
				case 1: return Mana2;
				case 2: return Mana3;
				case 3: return Mana4;
				case 4: return Mana5;
				case 5: return Mana6;
				case 6: return Mana7;
				default: return Mana8;
			}
		}

		public static double GetCastDelay( SpellSetting setting, int circle, bool scroll, bool pvpRegion )
		{
			circle = Clamp( circle );

			if ( setting != null )
			{
				double own = setting.CastDelay; // Fizzle: scrolls use the book's cast time

				if ( own >= 0.0 )
					return own;
			}

			if ( pvpRegion )
				return PvPCastDelay( circle );

			return BookCastDelay( circle );
		}

		public static int GetMana( SpellSetting setting, int circle, bool scroll )
		{
			circle = Clamp( circle );

			double book = ( setting != null && setting.Mana >= 0.0 ) ? setting.Mana : CircleMana( circle );

			if ( !scroll )
				return (int) book;

			// Fizzle: always the book's mana divided, so the two never drift apart.
			double divisor = ScrollManaDivider;

			if ( divisor <= 0.0 )
				divisor = 1.0;

			return (int) Math.Ceiling( book / divisor );
		}

		/// <summary>The lopsided skill window their fizzle check rolls against.</summary>
		public static void GetCastSkills( int circle, bool scroll, out double min, out double max )
		{
			if ( scroll )
				circle -= FizzleScrollCircleBonus;

			double avg = FizzleChanceLength * circle;

			min = avg - ( FizzleChanceOffset * FizzleMinScalar );

			double divisor = FizzleMaxDivisor;

			if ( divisor == 0.0 )
				divisor = 1.0;

			max = avg + ( FizzleChanceOffset / divisor );
		}

		public static double GetResistPercent( double targetResist, double casterMagery, int circle )
		{
			double flatDivisor = ResistFlatDivisor;

			if ( flatDivisor == 0.0 )
				flatDivisor = 1.0;

			double casterDivisor = ResistCasterDivisor;

			if ( casterDivisor == 0.0 )
				casterDivisor = 1.0;

			double finalDivisor = ResistFinalDivisor;

			if ( finalDivisor == 0.0 )
				finalDivisor = 1.0;

			double first = targetResist / flatDivisor;
			double second = targetResist - ( ( ( casterMagery - ResistCasterOffset ) / casterDivisor ) + ( ( 1 + circle ) * ResistCirclePenalty ) );

			return ( first > second ? first : second ) / finalDivisor;
		}

		/// <summary>
		/// The whole damage shape for a configured spell: flat base, plus the skill
		/// difference over a divisor, then whatever the armour mode does, then the
		/// floor and ceiling.
		/// </summary>
		public static double ComputeDamage( SpellSetting setting, bool scroll, double damageSkill, double resistSkill, Mobile target )
		{
			if ( setting == null || !setting.HasDamage )
				return -1.0;

			/* Sphere rolls a flat range and stops there: no skill difference, no
			 * armour, no scroll variant. A fireball is 10 to 18 from anyone, which
			 * is the whole point of the model -- damage is decided by which spell
			 * you cast, not by how much Eval Int you carry.
			 *
			 * Magic resist is the one thing that moves it, and only downward from a
			 * ceiling: a master resister takes the table figure and nothing more,
			 * while anyone short of that takes an occasional extra bite. See
			 * AddResistShortfall.
			 */
			if ( setting.HasRoll )
			{
				double rolled = Utility.RandomMinMax( (int) setting.RollMin, (int) setting.RollMax );

				return AddResistShortfall( rolled, resistSkill );
			}

			double flat = setting.DamageBase;

			if ( scroll && setting.ScrollDamageBase >= 0.0 )
				flat = setting.ScrollDamageBase;

			double divisor = setting.DamageDivisor;

			if ( divisor == 0.0 )
				divisor = 1.0;

			double damage = flat + (int) ( ( damageSkill - resistSkill ) / divisor );

			if ( setting.ArmorMode != SpellArmorMode.None && target is PlayerMobile )
			{
				double armor = target.ArmorRating;

				switch ( setting.ArmorMode )
				{
					case SpellArmorMode.StepBonus:
					{
						if ( armor < 30 )
							damage += 8;
						else if ( armor < 40 )
							damage += 4;
						else if ( armor < 45 )
							damage += 2;

						break;
					}
					case SpellArmorMode.DoubleMinusArmor:
					{
						damage = ( damage * 2 ) - armor;
						break;
					}
					case SpellArmorMode.Quadratic:
					{
						double scaled = armor / 8.0;
						damage -= 1.5 * ( ( scaled + 1 ) * scaled );
						break;
					}
				}

				if ( setting.DamageMax >= 0.0 && damage > setting.DamageMax )
					damage = setting.DamageMax;

				if ( setting.DamageMin >= 0.0 && damage < setting.DamageMin )
					damage = setting.DamageMin;
			}

			return damage < 1.0 ? 1.0 : damage;
		}

		#endregion

		#region Persistence

		public static string FilePath
		{
			get { return Path.Combine( Core.BaseDirectory, "Data/SpellConfig.xml" ); }
		}

		public static void Configure()
		{
			Build();
			Load();
		}

		private static double ReadDouble( XmlElement element, string name, double fallback )
		{
			string text = element.GetAttribute( name );

			if ( text == null || text.Length == 0 )
				return fallback;

			double value;

			if ( double.TryParse( text, NumberStyles.Float, CultureInfo.InvariantCulture, out value ) )
				return value;

			return fallback;
		}

		public static void Load()
		{
			string path = FilePath;

			if ( !File.Exists( path ) )
				return;

			try
			{
				XmlDocument document = new XmlDocument();
				document.Load( path );

				XmlElement root = document["spellConfig"];

				if ( root == null )
					return;

				foreach ( XmlElement element in root.GetElementsByTagName( "spell" ) )
				{
					SpellSetting setting = Get( element.GetAttribute( "name" ) );

					if ( setting == null )
						continue;

					setting.CastDelay = ReadDouble( element, "castDelay", setting.CastDelay );
					setting.ScrollCastDelay = ReadDouble( element, "scrollCastDelay", setting.ScrollCastDelay );
					setting.Mana = ReadDouble( element, "mana", setting.Mana );
					setting.ScrollMana = ReadDouble( element, "scrollMana", setting.ScrollMana );
					setting.DamageBase = ReadDouble( element, "damageBase", setting.DamageBase );
					setting.ScrollDamageBase = ReadDouble( element, "scrollDamageBase", setting.ScrollDamageBase );
					setting.DamageDivisor = ReadDouble( element, "damageDivisor", setting.DamageDivisor );
					setting.DamageMin = ReadDouble( element, "damageMin", setting.DamageMin );
					setting.DamageMax = ReadDouble( element, "damageMax", setting.DamageMax );
					setting.ArmorMode = (SpellArmorMode) (int) ReadDouble( element, "armorMode", (double) (int) setting.ArmorMode );

					setting.RollMin = ReadDouble( element, "rollMin", setting.RollMin );
					setting.RollMax = ReadDouble( element, "rollMax", setting.RollMax );
					setting.SkillReq = ReadDouble( element, "skillReq", setting.SkillReq );
					setting.EffectMin = ReadDouble( element, "effectMin", setting.EffectMin );
					setting.EffectMax = ReadDouble( element, "effectMax", setting.EffectMax );
					setting.DurationMin = ReadDouble( element, "durationMin", setting.DurationMin );
					setting.DurationMax = ReadDouble( element, "durationMax", setting.DurationMax );
				}
			}
			catch ( Exception e )
			{
				Console.WriteLine( "SpellConfig: failed to read {0} -- {1}", path, e.Message );
			}
		}

		private static void Write( XmlTextWriter writer, string name, double value )
		{
			writer.WriteAttributeString( name, value.ToString( "R", CultureInfo.InvariantCulture ) );
		}

		public static void Save()
		{
			string path = FilePath;

			try
			{
				string directory = Path.GetDirectoryName( path );

				if ( directory != null && directory.Length > 0 && !Directory.Exists( directory ) )
					Directory.CreateDirectory( directory );

				string temporary = path + ".tmp";

				using ( StreamWriter stream = new StreamWriter( temporary ) )
				{
					XmlTextWriter writer = new XmlTextWriter( stream );

					writer.Formatting = Formatting.Indented;
					writer.IndentChar = '\t';
					writer.Indentation = 1;

					writer.WriteStartDocument( true );
					writer.WriteStartElement( "spellConfig" );
					writer.WriteAttributeString( "saved", DateTime.Now.ToString( "s" ) );

					List<SpellSetting> list = All;

					for ( int i = 0; i < list.Count; ++i )
					{
						SpellSetting setting = list[i];

						writer.WriteStartElement( "spell" );
						writer.WriteAttributeString( "name", setting.Name );
						writer.WriteAttributeString( "circle", ( setting.CircleIndex + 1 ).ToString( CultureInfo.InvariantCulture ) );

						Write( writer, "castDelay", setting.CastDelay );
						Write( writer, "scrollCastDelay", setting.ScrollCastDelay );
						Write( writer, "mana", setting.Mana );
						Write( writer, "scrollMana", setting.ScrollMana );
						Write( writer, "damageBase", setting.DamageBase );
						Write( writer, "scrollDamageBase", setting.ScrollDamageBase );
						Write( writer, "damageDivisor", setting.DamageDivisor );
						Write( writer, "damageMin", setting.DamageMin );
						Write( writer, "damageMax", setting.DamageMax );
						Write( writer, "armorMode", (double) (int) setting.ArmorMode );

						Write( writer, "rollMin", setting.RollMin );
						Write( writer, "rollMax", setting.RollMax );
						Write( writer, "skillReq", setting.SkillReq );
						Write( writer, "effectMin", setting.EffectMin );
						Write( writer, "effectMax", setting.EffectMax );
						Write( writer, "durationMin", setting.DurationMin );
						Write( writer, "durationMax", setting.DurationMax );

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
				Console.WriteLine( "SpellConfig: failed to write {0} -- {1}", path, e.Message );
			}
		}

		#endregion
	}
}
