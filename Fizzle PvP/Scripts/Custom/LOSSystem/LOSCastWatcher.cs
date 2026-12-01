using System;
using Server;
using Server.Mobiles;
using Server.Spells;
using Server.Targeting;

namespace Server.Custom.LOS
{
	/// <summary>
	/// Optional early fizzle: kills a cast the moment the caster loses sight of the
	/// target, instead of waiting for the cast to finish.
	///
	/// Off by default (LOSConfig.FizzleDuringCast), because the normal expectation
	/// is that sight is judged when the cast timer ends, not continuously while it
	/// runs -- duck behind a blocker and come back out in time and the spell should
	/// still land. That end-of-cast test already exists in Spell.TargetStillValid,
	/// which is what fizzles the spell when the caster is still hidden.
	///
	/// The other two cases need nothing from this class at all:
	///   - target picked while a blocker is in the way -- Target.Invoke refuses with
	///     "Target can not be seen." and no cast ever begins.
	///   - still hidden when the cast lands -- Spell.CompleteTargetFirstCast fizzles.
	///
	/// Started from Spell.StartTargetFirstCast.
	/// </summary>
	public class LOSCastWatcher : Timer
	{
		private Spell m_Spell;
		private Mobile m_Caster;
		private object m_Target;

		private LOSCastWatcher( Spell spell, Mobile caster, object target )
			: base( LOSConfig.CastCheckInterval, LOSConfig.CastCheckInterval )
		{
			m_Spell = spell;
			m_Caster = caster;
			m_Target = target;

			Priority = TimerPriority.FiftyMS;
		}

		/// <summary>
		/// Hook. Safe to call for any cast -- it returns immediately when there is
		/// nothing worth watching.
		/// </summary>
		public static void Watch( Spell spell, object target )
		{
			// Normal case: nothing to watch. Sight is judged when the cast ends.
			if ( !LOSConfig.Enabled || !LOSConfig.FizzleDuringCast )
				return;

			if ( spell == null || target == null )
				return;

			Mobile caster = spell.Caster;

			if ( caster == null || caster.Deleted || caster.AccessLevel > AccessLevel.Player )
				return;

			if ( !LOSConfig.AffectsCreatures && !caster.Player )
				return;

			// Only things with a position in the world can be hidden behind anything.
			if ( !( target is Mobile ) && !( target is Item ) && !( target is IPoint3D ) )
				return;

			if ( target == caster )
				return;

			new LOSCastWatcher( spell, caster, target ).Start();
		}

		protected override void OnTick()
		{
			if ( m_Spell == null || m_Caster == null || m_Caster.Deleted )
			{
				Stop();
				return;
			}

			// The cast ended, was interrupted, or another spell took over.
			if ( m_Spell.State != SpellState.Casting || m_Caster.Spell != m_Spell )
			{
				Stop();
				return;
			}

			if ( !LOSConfig.Enabled || !LOSConfig.FizzleDuringCast )
			{
				Stop();
				return;
			}

			if ( TargetGone() )
			{
				Stop();
				return;
			}

			if ( !LostSight() )
				return;

			Stop();
			Fizzle();
		}

		private bool TargetGone()
		{
			if ( m_Target is Mobile )
			{
				Mobile m = (Mobile)m_Target;

				return ( m.Deleted || m.Map != m_Caster.Map );
			}

			if ( m_Target is Item )
			{
				Item item = (Item)m_Target;

				return ( item.Deleted || item.Map != m_Caster.Map );
			}

			return false;
		}

		private bool LostSight()
		{
			if ( LOSConfig.FizzleOnlyOnCustomBlockers )
			{
				// A registered blocker moved between the two -- ordinary walls and
				// terrain are left to the stock end-of-cast check.
				return LOSCore.BlocksBetween( m_Caster, m_Target );
			}

			if ( m_Target is Mobile )
				return !m_Caster.InLOS( (Mobile)m_Target );

			if ( m_Target is Item )
				return !m_Caster.InLOS( (object)m_Target );

			if ( m_Target is IPoint3D )
				return !m_Caster.InLOS( new Point3D( (IPoint3D)m_Target ) );

			return false;
		}

		private void Fizzle()
		{
			if ( m_Spell.State != SpellState.Casting || m_Caster.Spell != m_Spell )
				return;

			m_Caster.SendLocalizedMessage( LOSConfig.CannotBeSeen ); // Target can not be seen.

			if ( LOSConfig.FizzleConsumesMana )
			{
				int mana = m_Spell.ScaleMana( m_Spell.GetMana() );

				if ( m_Caster.Mana >= mana )
					m_Caster.Mana -= mana;
				else
					m_Caster.Mana = 0;
			}

			/* NewCast is the one disturb type every spell honours -- CheckDisturb
			 * shrugs off Hurt for all but the fragile spells, which would leave the
			 * cast running. It is also the "you did this to yourself" flavour: the
			 * spell fizzles, the cast and animation timers are stopped, and no
			 * recovery delay is applied, so the next cast can start straight away.
			 */
			m_Spell.Disturb( DisturbType.NewCast, true, false );

			if ( LOSConfig.FizzleAppliesRecovery )
				m_Caster.NextSpellTime = DateTime.Now + m_Spell.GetDisturbRecovery();
		}
	}
}
