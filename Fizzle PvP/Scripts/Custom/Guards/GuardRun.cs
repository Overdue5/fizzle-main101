using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Regions;
using Server.Spells;

namespace Server.Misc
{
	/* Fizzle: guards that run.
	 *
	 *  - A called guard appears SpawnDistance tiles from its target and runs at
	 *    it at normal running speed (RunDelayMs per tile, pathing round walls),
	 *    then strikes (GuardStrike). Stock spawned it on the target and teleported.
	 *  - While the target is inside a guarded town, every 3-5 s (random) the
	 *    guard teleports straight onto them instead of running.
	 *  - With ChaseForever on, a guard follows its target out of town and
	 *    anywhere on the map for up to ChaseSeconds (3 min), then gives up. It
	 *    also stops if the target dies or someone casts Dispel on the guard. If
	 *    the target leaves the facet or logs out, the guard waits (the clock
	 *    keeps running). Off: a guard that is blocked, far behind or running for
	 *    3 s teleports in.
	 *  - An idle guard in town that sees a criminal or murderer within ScanRange
	 *    runs after them by itself.
	 *  - Townsfolk NPCs (vendors, healers, escorts and other peaceful humans) that
	 *    see a criminal or murderer within VendorRange call the guards on them,
	 *    and with NpcsCallOnMonsters also on wild monsters and the big summons.
	 *  - Never more than one guard on the same target (BaseGuard.FindChasing).
	 */
	public static class GuardRun
	{
		[CombatSetting( "Sphere", "Guards run in", "Called guards appear a few tiles away and run to the target. Off: they teleport onto it (stock)." )]
		public static bool Enabled = true;

		[CombatSetting( "Sphere", "Guard spawn distance", "Tiles from the target a called guard appears.", 1 )]
		public static int SpawnDistance = 6;

		[CombatSetting( "Sphere", "Guard run delay (ms)", "Milliseconds per tile a guard runs. 200 = running on foot, 100 = mounted.", 10 )]
		public static int RunDelayMs = 200;

		[CombatSetting( "Sphere", "Guards chase forever", "A guard follows its target anywhere (up to the chase time below) or until dispelled. Off: it teleports in if it can't reach them." )]
		public static bool ChaseForever = true;

		[CombatSetting( "Sphere", "Guard chase time (s)", "Seconds a guard chases before giving up. 0 = never gives up.", 10 )]
		public static int ChaseSeconds = 180;

		[CombatSetting( "Sphere", "Town teleport min (s)", "In town, a chasing guard teleports onto its target every this many seconds at least...", 1 )]
		public static int TownTeleportMin = 3;

		[CombatSetting( "Sphere", "Town teleport max (s)", "...and at most this many (random in between). 0 = never teleport in town.", 1 )]
		public static int TownTeleportMax = 5;

		[CombatSetting( "Sphere", "Guards spot criminals", "An idle guard in town runs after any criminal or murderer it sees.", 1 )]
		public static bool GuardsSpotCriminals = true;

		[CombatSetting( "Sphere", "Guard sight range", "Tiles an idle guard watches for criminals and murderers.", 1 )]
		public static int ScanRange = 14;

		[CombatSetting( "Sphere", "NPCs call guards", "Vendors and other townsfolk call guards on a criminal or murderer they see close by." )]
		public static bool VendorsCallGuards = true;

		[CombatSetting( "Sphere", "NPCs call on monsters", "Townsfolk also call guards on monsters and the big summons in town." )]
		public static bool NpcsCallOnMonsters = true;

		[CombatSetting( "Sphere", "NPC sight range", "Tiles a townsfolk NPC watches for criminals, murderers and monsters.", 1 )]
		public static int VendorRange = 8;

		[CombatSetting( "Sphere", "Dispel banishes guards", "Casting Dispel on a guard banishes it." )]
		public static bool DispelGuards = true;

		/// <summary>With ChaseForever off: ticks (0.1 s) of running before a guard teleports.</summary>
		public static int MaxRunTicks = 30;

		/// <summary>With ChaseForever off: further than this and the guard teleports.</summary>
		public static int MaxRunRange = 18;

		/// <summary>Seconds between one vendor's guard calls.</summary>
		public static TimeSpan VendorCallDelay = TimeSpan.FromSeconds( 10.0 );

		#region Spawning

		/// <summary>Where a new guard appears: SpawnDistance tiles away, inside the target's region.</summary>
		public static Point3D PickSpawnPoint( Mobile target )
		{
			Map map = target.Map;

			if ( !Enabled || map == null || map == Map.Internal || SpawnDistance <= 0 )
				return target.Location;

			for ( int i = 0; i < 12; ++i )
			{
				double angle = Utility.RandomDouble() * Math.PI * 2.0;
				int x = target.X + (int)Math.Round( Math.Cos( angle ) * SpawnDistance );
				int y = target.Y + (int)Math.Round( Math.Sin( angle ) * SpawnDistance );

				Point3D p = new Point3D( x, y, target.Z );

				if ( !SpellHelper.FindValidSpawnLocation( map, ref p, false ) )
					continue;

				Region r = Region.Find( p, map );

				if ( !r.IsPartOf( target.Region ) && !target.Region.IsPartOf( r ) )
					continue;

				if ( !map.LineOfSight( new Point3D( p.X, p.Y, p.Z + 14 ), new Point3D( target.X, target.Y, target.Z + 14 ) ) )
					continue;

				return p;
			}

			return target.Location;
		}

		#endregion

		#region Chasing

		/// <summary>Per-chase state, held by the guard's attack timer.</summary>
		public class Chase
		{
			public PathFollower Path;
			public Mobile Target;
			public DateTime NextStep;
			public DateTime Started;
			public DateTime NextTeleport;
			public int Ticks;
		}

		private static void Reset( Chase chase, Mobile target )
		{
			chase.Target = target;
			chase.Path = null;
			chase.Ticks = 0;
			chase.Started = DateTime.Now;
			chase.NextTeleport = DateTime.Now + RandomTownTeleport();
		}

		private static TimeSpan RandomTownTeleport()
		{
			int min = Math.Max( 0, Math.Min( TownTeleportMin, TownTeleportMax ) );
			int max = Math.Max( TownTeleportMin, TownTeleportMax );

			return TimeSpan.FromSeconds( min + ( Utility.RandomDouble() * ( max - min ) ) );
		}

		/// <summary>True once the guard has chased this target for ChaseSeconds.</summary>
		public static bool ChaseExpired( Chase chase, Mobile target )
		{
			if ( chase.Target != target )
				Reset( chase, target );

			return ChaseSeconds > 0 && DateTime.Now >= chase.Started + TimeSpan.FromSeconds( ChaseSeconds );
		}

		private static bool InTown( Mobile m )
		{
			return m.Map != null && m.Map != Map.Internal && GetTown( m ) != null;
		}

		/// <summary>True when the guard should drop this target for good.</summary>
		public static bool TargetGone( Mobile guard, Mobile target )
		{
			if ( target == null || target.Deleted || !target.Alive )
				return true;

			if ( ChaseForever )
				return false;

			return !guard.CanBeHarmful( target );
		}

		/// <summary>
		/// One timer tick (0.1 s) of chasing. True once the guard is next to the
		/// target and may strike.
		/// </summary>
		public static bool Approach( Mobile guard, Mobile target, Chase chase )
		{
			if ( chase.Target != target )
				Reset( chase, target );

			// Target gone off this facet or logged out: wait for them (or teleport, old style).
			if ( guard.Map != target.Map || target.Map == null || target.Map == Map.Internal )
			{
				if ( ChaseForever )
					return false;

				TeleportTo( guard, target );
				return CanStrike( guard, target );
			}

			if ( guard.InRange( target, 1 ) )
				return CanStrike( guard, target );

			// In town: every 3-5 s the guard jumps straight onto its target.
			if ( TownTeleportMax > 0 && DateTime.Now >= chase.NextTeleport && InTown( target ) )
			{
				chase.NextTeleport = DateTime.Now + RandomTownTeleport();
				chase.Path = null;

				TeleportTo( guard, target );
				return CanStrike( guard, target );
			}

			if ( !Enabled )
			{
				TeleportTo( guard, target );
				return CanStrike( guard, target );
			}

			if ( !ChaseForever && ( ++chase.Ticks > MaxRunTicks || !guard.InRange( target, MaxRunRange ) ) )
			{
				TeleportTo( guard, target );
				return CanStrike( guard, target );
			}

			if ( DateTime.Now < chase.NextStep )
				return false;

			chase.NextStep = DateTime.Now + TimeSpan.FromMilliseconds( Math.Max( 50, RunDelayMs ) );

			if ( chase.Path == null )
				chase.Path = new PathFollower( guard, target );

			guard.Stam = guard.StamMax;
			chase.Path.Follow( true, 1 );

			return guard.InRange( target, 1 ) && CanStrike( guard, target );
		}

		/// <summary>Next to the target: drag a hidden one out, then check it can be hit.</summary>
		private static bool CanStrike( Mobile guard, Mobile target )
		{
			if ( !guard.InRange( target, 1 ) )
				return false;

			if ( target.Hidden && target.AccessLevel == AccessLevel.Player )
			{
				target.RevealingAction();
				target.SendLocalizedMessage( 500814 ); // You have been revealed!
			}

			return guard.CanBeHarmful( target, false );
		}

		public static void TeleportTo( Mobile guard, Mobile target )
		{
			if ( target.Map == null || target.Map == Map.Internal )
				return;

			Point3D from = guard.Location;
			Map fromMap = guard.Map;
			Point3D to = target.Location;

			guard.MoveToWorld( to, target.Map );

			Effects.SendLocationParticles( EffectItem.Create( from, fromMap, EffectItem.DefaultDuration ), 0x3728, 10, 10, 2023 );
			Effects.SendLocationParticles( EffectItem.Create( to, target.Map, EffectItem.DefaultDuration ), 0x3728, 10, 10, 5023 );

			guard.PlaySound( 0x1FE );
		}

		#endregion

		#region Spotting criminals

		private static GuardedRegion GetTown( Mobile m )
		{
			GuardedRegion town = (GuardedRegion) m.Region.GetRegion( typeof( GuardedRegion ) );

			if ( town == null || town.IsDisabled() )
				return null;

			return town;
		}

		/// <summary>A player the guards may be called on, standing in that town.</summary>
		private static bool IsWanted( GuardedRegion town, Mobile m )
		{
			return m.Player && town.IsGuardCandidate( m ) && m.Region.IsPartOf( town );
		}

		/// <summary>For an idle guard: the nearest criminal or murderer it can see, not already chased.</summary>
		public static Mobile FindCriminal( Mobile guard )
		{
			if ( !GuardsSpotCriminals || guard.Map == null || guard.Map == Map.Internal )
				return null;

			GuardedRegion town = GetTown( guard );

			if ( town == null )
				return null;

			Mobile best = null;
			double bestDist = 0;

			foreach ( Mobile m in guard.GetMobilesInRange( ScanRange ) )
			{
				if ( m == guard || !IsWanted( town, m ) || !guard.CanSee( m ) || !guard.InLOS( m ) )
					continue;

				if ( BaseGuard.FindChasing( m ) != null )
					continue;

				double dist = guard.GetDistanceToSqrt( m );

				if ( best == null || dist < bestDist )
				{
					best = m;
					bestDist = dist;
				}
			}

			return best;
		}

		private static Dictionary<Mobile, DateTime> m_VendorCalls = new Dictionary<Mobile, DateTime>();

		private static readonly int[] m_GuardShouts = new int[]
		{
			1007037, 501603, 1013037, 1013038, 1013039, 1013041, 1013042, 1013043, 1013052
		};

		/// <summary>
		/// A peaceful townsperson who would shout for the guards: a vendor or healer,
		/// an escort, or any other wild human NPC that isn't evil or a fighter.
		/// </summary>
		public static bool IsTownsfolk( BaseCreature npc )
		{
			if ( npc.Controlled || npc.Summoned || npc.Deleted || !npc.Alive || npc.Criminal )
				return false;

			if ( npc is BaseVendor || npc is BaseEscortable )
				return true;

			if ( !npc.Body.IsHuman || npc.Karma < 0 || npc.AlwaysMurderer )
				return false;

			return npc.FightMode == FightMode.None || npc.FightMode == FightMode.Aggressor;
		}

		/// <summary>From BaseCreature.OnMovement: a townsperson who sees trouble calls the guards.</summary>
		public static void NpcSees( BaseCreature npc, Mobile m )
		{
			if ( !VendorsCallGuards || m == null || m == npc || m.Map != npc.Map )
				return;

			if ( !m.Player && !( NpcsCallOnMonsters && m is BaseCreature ) )
				return;

			if ( !npc.InRange( m, VendorRange ) || !IsTownsfolk( npc ) )
				return;

			DateTime next;

			if ( m_VendorCalls.TryGetValue( npc, out next ) && DateTime.Now < next )
				return;

			GuardedRegion town = GetTown( npc );

			if ( town == null )
				return;

			bool wanted;

			if ( m.Player )
				wanted = IsWanted( town, m );
			else
				wanted = town.IsTownMonster( m ) || ( TownSummons.IsGuardableSummon( m ) && m.Region.IsPartOf( town ) );

			if ( !wanted || !npc.CanSee( m ) || !npc.InLOS( m ) || BaseGuard.FindChasing( m ) != null )
				return;

			m_VendorCalls[npc] = DateTime.Now + VendorCallDelay;

			if ( m_VendorCalls.Count > 500 )
				m_VendorCalls.Clear();

			npc.Say( m_GuardShouts[Utility.Random( m_GuardShouts.Length )] );
			town.MakeGuard( m );
		}

		#endregion
	}
}
