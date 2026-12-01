using System;
using Server.Mobiles;
using Server.Spells;

namespace Server.Misc
{
	/// <summary>
	/// Imagine Nation Xtreme spell damage, read from jyourstone/imaginenation
	/// (Scripts/Spells). Used when CombatConfig.UseInxSpells is on, ahead of the
	/// flat Sphere table in SpellConfig.
	///
	/// Every damage spell builds Eval Int against Magic Resist into its own
	/// formula, so resist lowers damage directly and there is no "you resisted"
	/// roll on these. (eval - resist) is cut to a whole number and then divided
	/// as whole numbers, as their code does.
	///
	/// Against players, Fireball and Flame Strike gain a little against light
	/// armour, as on INX. INX's heavy armour cuts on Energy Bolt and Explosion
	/// are left out here; those two get the same slight cut as every spell from
	/// SpellArmor.cs instead. INX uses a separate spell armour figure; this
	/// server has none, so the normal armour rating is used.
	///
	/// Chain Lightning and Meteor Swarm are not here: they keep their own roll,
	/// split between targets and halved on a resist (see their scripts).
	/// </summary>
	public static class InxSpellTable
	{
		public static bool Enabled
		{
			get { return !Core.AOS && CombatConfig.UseInxSpells; }
		}

		/// <summary>Spells whose INX rules live in their own script instead of here.</summary>
		public static bool HandledInScript( Spell spell )
		{
			string name = ( spell == null || spell.Info == null ) ? null : spell.Info.Name;

			return name == "Chain Lightning" || name == "Meteor Swarm";
		}

		/// <summary>INX damage for this spell on this target, or -1 when INX has no formula for it.</summary>
		public static double GetDamage( MagerySpell spell, Mobile target )
		{
			if ( !Enabled || spell == null || spell.Info == null || target == null )
				return -1.0;

			Mobile caster = spell.Caster;
			bool scroll = false; // Fizzle: scrolls hit exactly like the book (INX scroll variants off)
			double eval = spell.GetDamageSkill( caster );
			double resist = spell.GetResistSkill( target );
			int gap = (int)( eval - resist );

			PlayerMobile player = target as PlayerMobile;
			double armor = ( player != null ) ? player.ArmorRating : 0.0;

			double damage;

			switch ( spell.Info.Name )
			{
				case "Magic Arrow":
				{
					damage = ( scroll ? 8 : 1 ) + ( gap / 15 );
					break;
				}
				case "Harm":
				{
					damage = 21 + ( gap / 12 );
					break;
				}
				case "Fireball":
				{
					damage = 14 + ( gap / 10 );

					if ( player != null )
					{
						if ( armor < 30 )
							damage += 8;
						else if ( armor < 40 )
							damage += 4;
						else if ( armor < 45 )
							damage += 2;
					}

					break;
				}
				case "Lightning":
				{
					damage = 16 + ( gap / 12 );
					break;
				}
				case "Mind Blast":
				{
					damage = 30 + ( gap / 10 );

					if ( player != null && target.RawDex != target.RawInt )
						damage += ( Math.Max( target.RawDex, target.RawInt ) - Math.Min( target.RawDex, target.RawInt ) ) / 8;

					break;
				}
				case "Energy Bolt":
				{
					double evalBonus = eval / 100.0;

					if ( evalBonus < 0.5 )
						evalBonus = 0.5;

					damage = (int)( ( ( scroll ? 41 : 44 ) - ( target.Skills[SkillName.MagicResist].Value / 10.0 ) ) * evalBonus );

					// Fizzle: INX's x2 - armor (20 to 49) against players is left out;
					// armor gets the same slight cut as every spell (SpellArmor.cs).
					break;
				}
				case "Explosion":
				{
					damage = 60 + ( gap / 12 );

					if ( scroll )
						damage -= 4;

					// Fizzle: INX's armor curve (20 to 60) against players is left out;
					// armor gets the same slight cut as every spell (SpellArmor.cs).
					break;
				}
				case "Flame Strike":
				case "Flamestrike":
				{
					damage = 17 + ( (int)( ( eval * 3 ) - resist ) / 8 );

					if ( !scroll )
						damage += 5;

					if ( player != null )
					{
						if ( armor < 55 )
							damage += 1;
						if ( armor < 45 )
							damage += 1;
						if ( armor < 35 )
							damage += 1;
						if ( armor < 25 )
							damage += 1;
					}

					break;
				}
				default:
					return -1.0;
			}

			return damage < 1.0 ? 1.0 : damage;
		}

		/// <summary>Mind Blast also drains 3 mana, 4 from a player whose Dex and Int differ.</summary>
		public static void MindBlastDrain( Mobile target )
		{
			if ( !Enabled || target == null )
				return;

			int drain = 3;

			if ( target is PlayerMobile && target.RawDex != target.RawInt )
				drain += 1;

			target.Mana -= drain;
		}

		/// <summary>Paralyze lasts 30s + a quarter of magery, 35% shorter when resisted.</summary>
		public static double ParalyzeSeconds( MagerySpell spell, Mobile target )
		{
			double duration = 30.0 + ( spell.Caster.Skills[SkillName.Magery].Value / 4.0 );

			if ( spell.CheckResisted( target ) )
			{
				duration *= 0.65;
				target.SendLocalizedMessage( 501783 ); // You feel yourself resisting magical energy.
			}

			return duration;
		}

		/// <summary>
		/// Mana Drain: never resisted. 18 + (eval - resist) / 10 from players,
		/// 32 more from anything else, handed back after 12 seconds.
		/// </summary>
		public static int ManaDrainAmount( MagerySpell spell, Mobile target )
		{
			int toDrain = 18 + (int)( ( spell.GetDamageSkill( spell.Caster ) - spell.GetResistSkill( target ) ) / 10 );

			if ( !( target is PlayerMobile ) )
				toDrain += 32;

			if ( toDrain < 0 )
				toDrain = 0;
			else if ( toDrain > target.Mana )
				toDrain = target.Mana;

			return toDrain;
		}

		public static readonly TimeSpan ManaDrainReturn = TimeSpan.FromSeconds( 12.0 );

		/// <summary>Mana Vampire is resisted 98% of the time; the other 2% takes everything.</summary>
		public const double ManaVampireResistPercent = 98.0;
	}
}
