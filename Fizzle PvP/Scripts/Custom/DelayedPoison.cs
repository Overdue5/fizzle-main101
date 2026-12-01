using System;
using System.Collections.Generic;
using Server;
using Server.Misc;

namespace Server.Custom
{
	/// <summary>
	/// Poison that takes hold slowly. Whatever the source -- the poison spell, a
	/// poisoned blade, a spider's bite -- nothing happens at the moment of the
	/// hit: no green, no message, no ticking. The venom sits quietly for a few
	/// seconds and only then becomes real poison.
	///
	/// A cure spell landed during that window scrubs it before it ever kicks in.
	/// Bandages do not: there is no poison on the patient yet for them to find.
	///
	/// Timings live on <see cref="CombatConfig"/> and can be edited live from the
	/// [combat gump.
	/// </summary>
	public class DelayedPoison
	{
		private static Dictionary<Mobile, PendingTimer> m_Pending = new Dictionary<Mobile, PendingTimer>();

		/// <summary>
		/// Set while the delay timer is applying the real poison, so the
		/// ApplyPoison overrides let that one call through instead of
		/// rescheduling it forever.
		/// </summary>
		private static bool m_Applying;

		public static bool Applying{ get{ return m_Applying; } }

		/// <summary>
		/// Called from a mobile's ApplyPoison override. Returns true when the
		/// poison has been taken over and scheduled, meaning the caller should
		/// not apply it now.
		/// </summary>
		public static bool Intercept( Mobile from, Mobile target, Poison poison )
		{
			if ( m_Applying || !CombatConfig.DelayedPoisonEnabled )
				return false;

			if ( target == null || poison == null || target.Deleted || !target.Alive )
				return false;

			// A stronger dose replaces a weaker one that has not landed yet;
			// a weaker one is ignored while something worse is already coming.
			PendingTimer existing;

			if ( m_Pending.TryGetValue( target, out existing ) )
			{
				if ( existing.Poison.Level >= poison.Level )
					return true;

				existing.Stop();
				m_Pending.Remove( target );
			}

			// Anything already visibly poisoned harder than this shrugs it off.
			if ( target.Poison != null && target.Poison.Level >= poison.Level )
				return false;

			PendingTimer timer = new PendingTimer( from, target, poison, RollDelay() );

			m_Pending[target] = timer;
			timer.Start();

			return true;
		}

		/// <summary>Seconds before the venom takes hold, from the configured range.</summary>
		public static double RollDelay()
		{
			double min = CombatConfig.DelayedPoisonMinSeconds;
			double max = CombatConfig.DelayedPoisonMaxSeconds;

			if ( max < min )
			{
				double swap = min;
				min = max;
				max = swap;
			}

			if ( max <= min )
				return min;

			return min + ( Utility.RandomDouble() * ( max - min ) );
		}

		/// <summary>Is there venom in this mobile that has not taken hold yet?</summary>
		public static bool HasPending( Mobile m )
		{
			return ( m != null && m_Pending.ContainsKey( m ) );
		}

		/// <summary>The dose waiting to land, or null.</summary>
		public static Poison GetPending( Mobile m )
		{
			PendingTimer timer;

			if ( m != null && m_Pending.TryGetValue( m, out timer ) )
				return timer.Poison;

			return null;
		}

		/// <summary>
		/// Clears venom that has not taken hold. This is what a cure spell does;
		/// bandages deliberately do not call it.
		/// </summary>
		public static bool ClearPending( Mobile m )
		{
			PendingTimer timer;

			if ( m == null || !m_Pending.TryGetValue( m, out timer ) )
				return false;

			timer.Stop();
			m_Pending.Remove( m );

			return true;
		}

		/// <summary>Applies the dose for real, now that the delay has run out.</summary>
		private static void Land( Mobile from, Mobile target, Poison poison )
		{
			m_Pending.Remove( target );

			if ( target.Deleted || !target.Alive )
				return;

			m_Applying = true;

			try
			{
				target.ApplyPoison( from, poison );
			}
			finally
			{
				m_Applying = false;
			}
		}

		private class PendingTimer : Timer
		{
			private Mobile m_From;
			private Mobile m_Target;
			private Poison m_Poison;

			public Poison Poison{ get{ return m_Poison; } }

			public PendingTimer( Mobile from, Mobile target, Poison poison, double seconds )
				: base( TimeSpan.FromSeconds( seconds ) )
			{
				m_From = from;
				m_Target = target;
				m_Poison = poison;

				Priority = TimerPriority.OneSecond;
			}

			protected override void OnTick()
			{
				Land( m_From, m_Target, m_Poison );
			}
		}
	}
}
