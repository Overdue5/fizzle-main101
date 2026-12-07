using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Items
{
	/// <summary>
	/// The countdown between choosing a destination and actually going.
	///
	/// There is no core hook for "this mobile was damaged", so rather than edit
	/// Mobile.cs the timer samples on a short tick and watches for hit points
	/// dropping. A spell landing, an arrow, a hit -- anything that takes hits off
	/// shows up on the next tick and ends the trip.
	///
	/// Distance is measured from where the traveller stood when they chose, not
	/// from the stone, so they may walk about a little while they wait.
	/// </summary>
	public class TravelTimer : Timer
	{
		private static readonly Dictionary<Mobile, TravelTimer> m_Active = new Dictionary<Mobile, TravelTimer>();

		/// <summary>True while this mobile already has a trip pending.</summary>
		public static bool IsTravelling( Mobile m )
		{
			return ( m != null && m_Active.ContainsKey( m ) );
		}

		/// <summary>Hue of the overhead fizzle notice.</summary>
		public static int FizzleHue = 0x22; // red

		/// <summary>Ends any pending trip, as when the traveller is disturbed elsewhere.</summary>
		public static void Cancel( Mobile m )
		{
			TravelTimer timer;

			if ( m == null || !m_Active.TryGetValue( m, out timer ) )
				return;

			timer.Abort();
		}

		private readonly TravelStone m_Stone;
		private readonly Mobile m_From;
		private readonly TravelDestination m_Destination;
		private readonly int m_Cost;

		private readonly Point3D m_Origin;
		private readonly Map m_Map;
		private readonly DateTime m_End;

		/* Compared against the previous tick rather than the starting value, so a
		 * hit that is healed back up before the next sample still counts.
		 */
		private int m_LastHits;
		private int m_LastAnnounced;

		public TravelTimer( TravelStone stone, Mobile from, TravelDestination destination, int cost )
			: base( TimeSpan.FromSeconds( 0.25 ), TimeSpan.FromSeconds( 0.25 ) )
		{
			m_Stone = stone;
			m_From = from;
			m_Destination = destination;
			m_Cost = cost;

			m_Origin = from.Location;
			m_Map = from.Map;
			m_LastHits = from.Hits;
			m_End = DateTime.Now + TimeSpan.FromSeconds( stone.Delay );

			m_LastAnnounced = stone.Delay + 1;

			m_Active[from] = this;

			Priority = TimerPriority.FiftyMS;
		}

		protected override void OnTick()
		{
			if ( m_From == null || m_From.Deleted )
			{
				Release();
				return;
			}

			if ( !m_From.Alive )
			{
				Abort();
				return;
			}

			if ( m_Stone == null || m_Stone.Deleted )
			{
				Abort();
				return;
			}

			// Damage: any drop in hit points between one sample and the next.
			if ( m_From.Hits < m_LastHits )
			{
				Abort();
				return;
			}

			m_LastHits = m_From.Hits;

			// Distance: measured from where they stood when they chose.
			if ( m_From.Map != m_Map || !m_From.InRange( m_Origin, m_Stone.MaxRange ) )
			{
				Abort();
				return;
			}

			TimeSpan remaining = m_End - DateTime.Now;

			if ( remaining <= TimeSpan.Zero )
			{
				Release();
				m_Stone.CompleteTravel( m_From, m_Destination, m_Cost );
				return;
			}

			// One message per whole second, counting down.
			int seconds = (int)Math.Ceiling( remaining.TotalSeconds );

			if ( seconds < m_LastAnnounced )
			{
				m_LastAnnounced = seconds;

				// Plain grey ASCII, the normal shard font.
				m_From.PrivateOverheadMessage( MessageType.Regular, 0x3B2, true, seconds.ToString(), m_From.NetState );

				// A soft pulse each second, so the wait feels like the stone is working.
				m_From.PlaySound( TravelStone.PulseSound );
				m_From.FixedParticles( 0x376A, 1, 20, 5030, TravelStone.ChannelHue - 1, 0, EffectLayer.Waist );
			}
		}

		/// <summary>
		/// Ends the trip the way a broken spell ends: the pre-AoS fizzle effect and
		/// sound, with the notice over the traveller's head rather than in their
		/// journal. Matches Spell.DoFizzle so a disturbed trip reads like a
		/// disturbed cast.
		/// </summary>
		private void Abort()
		{
			Release();

			if ( m_From == null || m_From.Deleted )
				return;

			m_From.PublicOverheadMessage( MessageType.Regular, FizzleHue, true, "* Travel has fizzled *" );

			m_From.FixedEffect( 0x3735, 6, 30 );
			m_From.PlaySound( 0x5C );
		}

		private void Release()
		{
			Stop();

			if ( m_From != null )
				m_Active.Remove( m_From );
		}
	}
}
