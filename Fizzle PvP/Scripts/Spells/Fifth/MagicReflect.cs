using System;
using System.Collections.Generic;
using Server;
using Server.Targeting;
using Server.Network;

namespace Server.Spells.Fifth
{
	/// <summary>
	/// Sphere-era magic reflection: cast it on yourself or an ally, it soaks a
	/// flat number of spell circles, and it runs on a timer rather than sticking
	/// around until it is used up or re-cast.
	/// </summary>
	public class MagicReflectSpell : MagerySpell
	{
		private static SpellInfo m_Info = new SpellInfo(
				"Magic Reflection", "In Jux Sanct",
				242,
				9012,
				Reagent.Garlic,
				Reagent.MandrakeRoot,
				Reagent.SpidersSilk
			);

		/// <summary>
		/// The shield is a single charge: any one spell, of any circle, comes
		/// straight back and the reflect is gone. The value only has to be above
		/// zero -- SpellHelper.CheckReflect clears it on the first hit.
		/// </summary>
		public const int AbsorbValue = 1;

		/// <summary>Seconds of reflect per point of magery.</summary>
		public const double DurationPerSkill = 2.4;

		public const int SoundID = 488;

		public override SpellCircle Circle { get { return SpellCircle.Fifth; } }

		public MagicReflectSpell( Mobile caster, Item scroll ) : base( caster, scroll, m_Info )
		{
		}

		/// <summary>No "already in effect" refusal -- re-casting simply refreshes it.</summary>
		public override bool CheckCast()
		{
			return true;
		}

		private static Dictionary<Mobile, Timer> m_Timers = new Dictionary<Mobile, Timer>();

		public static Dictionary<Mobile, Timer> Registry{ get{ return m_Timers; } }

		public override void OnCast()
		{
			Caster.Target = new InternalTarget( this );
		}

		public void Target( Mobile m )
		{
			if ( !Caster.CanSee( m ) )
			{
				Caster.SendLocalizedMessage( 500237 ); // Target can not be seen.
			}
			else if ( CheckBSequence( m ) )
			{
				// Whatever was on them already gives way to the new casting.
				StopTimer( m );

				m.MagicDamageAbsorb = AbsorbValue;

				Timer timer = new InternalTimer( m );
				timer.Start();

				m_Timers[m] = timer;

				m.FixedParticles( 0x373A, 10, 15, 5016, EffectLayer.Waist );
				m.PlaySound( SoundID );
			}

			FinishSequence();
		}

		/// <summary>Drops reflect early -- used when it is dispelled or consumed.</summary>
		public static bool StopTimer( Mobile m )
		{
			Timer timer;

			if ( m == null || !m_Timers.TryGetValue( m, out timer ) )
				return false;

			timer.Stop();
			m.MagicDamageAbsorb = 0;

			m_Timers.Remove( m );

			return true;
		}

		/// <summary>Kept for callers of the old API, such as talismans.</summary>
		public static void EndReflect( Mobile m )
		{
			StopTimer( m );
		}

		private class InternalTarget : Target
		{
			private MagicReflectSpell m_Owner;

			public InternalTarget( MagicReflectSpell owner ) : base( Server.Custom.Combat.CombatRange.SpellRange, false, TargetFlags.Beneficial )
			{
				m_Owner = owner;
			}

			protected override void OnTarget( Mobile from, object o )
			{
				if ( o is Mobile )
					m_Owner.Target( (Mobile)o );
			}

			protected override void OnTargetFinish( Mobile from )
			{
				m_Owner.FinishSequence();
			}
		}

		private class InternalTimer : Timer
		{
			private Mobile m_Owner;

			public InternalTimer( Mobile owner ) : base( TimeSpan.Zero )
			{
				m_Owner = owner;

				Delay = TimeSpan.FromSeconds( owner.Skills[SkillName.Magery].Value * DurationPerSkill );
				Priority = TimerPriority.OneSecond;
			}

			protected override void OnTick()
			{
				m_Owner.MagicDamageAbsorb = 0;

				m_Timers.Remove( m_Owner );
			}
		}
	}
}
