using System;
using Server.Misc;
using Server.Items;
using Server.Targeting;
using Server.Network;
using Server.Mobiles;

namespace Server.Spells.Sixth
{
	public class DispelSpell : MagerySpell
	{
		private static SpellInfo m_Info = new SpellInfo(
				"Dispel", "An Ort",
				218,
				9002,
				Reagent.Garlic,
				Reagent.MandrakeRoot,
				Reagent.SulfurousAsh
			);

		public override SpellCircle Circle { get { return SpellCircle.Sixth; } }

		public DispelSpell( Mobile caster, Item scroll ) : base( caster, scroll, m_Info )
		{
		}

		public override void OnCast()
		{
			Caster.Target = new InternalTarget( this );
		}

		/// <summary>
		/// Fizzle: removes every lasting spell effect from a mobile, good or bad,
		/// except poison. Returns how many kinds of effect were removed.
		///
		/// Stat buffs and curses (Bless, Strength, Agility, Cunning, Clumsy,
		/// Feeblemind, Weaken, Curse, Mass Curse, and the stat potions, which use
		/// the same slots), Protection, Arch Protection, Reactive Armor, Magic
		/// Reflection, Night Sight, Paralyze, Incognito, Polymorph and
		/// Invisibility.
		/// </summary>
		public static int StripEffects( Mobile m )
		{
			int removed = 0;

			// Stat buffs and curses all live in the three [Magic] stat slots.
			foreach ( StatType type in new StatType[]{ StatType.Str, StatType.Dex, StatType.Int } )
			{
				string name = String.Format( "[Magic] {0} Offset", type );

				if ( m.GetStatMod( name ) != null )
				{
					m.RemoveStatMod( name );
					++removed;
				}
			}

			Server.Spells.Fourth.CurseSpell.Dispel( m );

			if ( Server.Spells.Second.ProtectionSpell.Dispel( m ) )
				++removed;

			if ( Server.Spells.Fourth.ArchProtectionSpell.Dispel( m ) )
				++removed;

			if ( m.MeleeDamageAbsorb > 0 )
			{
				m.MeleeDamageAbsorb = 0;
				DefensiveSpell.Nullify( m );
				++removed;
			}

			Server.Spells.First.ReactiveArmorSpell.EndArmor( m );

			if ( Server.Spells.Fifth.MagicReflectSpell.StopTimer( m ) )
				++removed;
			else if ( m.MagicDamageAbsorb > 0 )
			{
				m.MagicDamageAbsorb = 0;
				++removed;
			}

			if ( Server.LightCycle.NightSightTimer.Dispel( m ) )
				++removed;

			if ( m.Paralyzed )
			{
				m.Paralyzed = false;
				++removed;
			}

			if ( Server.Spells.Fifth.IncognitoSpell.Dispel( m ) )
				++removed;

			if ( Server.Spells.Seventh.PolymorphSpell.IsPolymorphed( m ) )
			{
				Server.Spells.Seventh.PolymorphSpell.EndPolymorph( m );
				Server.Spells.Seventh.PolymorphSpell.PlayMorphEffect( m );
				++removed;
			}

			if ( m.Hidden && m.AccessLevel == AccessLevel.Player )
			{
				Server.Spells.Sixth.InvisibilitySpell.RemoveTimer( m );
				m.RevealingAction();
				++removed;
			}

			return removed;
		}

		public class InternalTarget : Target
		{
			private DispelSpell m_Owner;

			public InternalTarget( DispelSpell owner ) : base( Server.Custom.Combat.CombatRange.SpellRange, false, TargetFlags.Harmful )
			{
				m_Owner = owner;
			}

			protected override void OnTarget( Mobile from, object o )
			{
				if ( o is Mobile )
				{
					Mobile m = (Mobile)o;
					BaseCreature bc = m as BaseCreature;

					if ( !from.CanSee( m ) )
					{
						from.SendLocalizedMessage( 500237 ); // Target can not be seen.
					}
					/* Fizzle: a summoned creature is still banished (below). Anyone
					 * else -- yourself, another player, an NPC -- has every spell
					 * effect stripped except poison. See StripEffects.
					 */
					// Fizzle: Dispel banishes a guard (GuardRun.DispelGuards).
					else if ( m is BaseGuard && Server.Misc.GuardRun.DispelGuards )
					{
						if ( m_Owner.CheckSequence() )
						{
							SpellHelper.Turn( from, m );

							Effects.SendLocationParticles( EffectItem.Create( m.Location, m.Map, EffectItem.DefaultDuration ), 0x3728, 8, 20, 5042 );
							Effects.PlaySound( m, m.Map, 0x201 );

							m.Delete();
						}
					}
					else if ( bc == null || !bc.IsDispellable )
					{
						bool self = ( m == from );

						if ( self ? m_Owner.CheckSequence() : m_Owner.CheckHSequence( m ) )
						{
							SpellHelper.Turn( from, m );

							int removed = StripEffects( m );

							m.FixedParticles( 0x3728, 10, 15, 5042, EffectLayer.Waist );
							m.PlaySound( 0x201 );

							if ( removed > 0 )
							{
								m.SendMessage( "The magic affecting you has been dispelled." );

								if ( !self )
									from.SendMessage( "You dispel the magic affecting {0}.", m.Name );
							}
							else
							{
								from.SendMessage( self ? "There is no magic on you to dispel." : "There is no magic on them to dispel." );
							}
						}
					}
					else if ( m_Owner.CheckHSequence( m ) )
					{
						SpellHelper.Turn( from, m );

						double dispelChance = (50.0 + ((100 * (from.Skills.Magery.Value - bc.DispelDifficulty)) / (bc.DispelFocus*2))) / 100;

						if ( dispelChance > Utility.RandomDouble() )
						{
							Effects.SendLocationParticles( EffectItem.Create( m.Location, m.Map, EffectItem.DefaultDuration ), 0x3728, 8, 20, 5042 );
							Effects.PlaySound( m, m.Map, 0x201 );

							m.Delete();
						}
						else
						{
							m.FixedEffect( 0x3779, 10, 20 );
							from.SendLocalizedMessage( 1010084 ); // The creature resisted the attempt to dispel it!
						}
					}
				}
			}

			protected override void OnTargetFinish( Mobile from )
			{
				m_Owner.FinishSequence();
			}
		}
	}
}