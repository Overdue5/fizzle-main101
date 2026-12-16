using System;
using System.Collections.Generic;
using Server;
using Server.Mobiles;
using Server.Network;
using Server.Custom;
using Server.Items;

namespace Server.Events
{
	/* Fizzle: the 1v1 event.
	 *
	 *  - [EventStart opens it. For the first JoinTime minutes (2 while testing,
	 *    normally 10) players can Join (or Spectate) at an Event Master. After
	 *    that, only Spectate.
	 *  - Joining stores all your own gear (see EventItems.cs), gives you the
	 *    event kit and puts you in one of the two waiting rooms. Waiting players
	 *    can't be hurt.
	 *  - When joining closes, two waiting players are picked at random and put
	 *    in the arena, turned to stone (like [stone) for 10 seconds with a
	 *    countdown over their heads, then they fight. Arena stone walls
	 *    (ArenaWall.cs) drop when the countdown ends and come back when the
	 *    fight is over. Both get a horse in the arena and can't dismount. The
	 *    winner loses the horse, gets a fresh kit and goes back to a waiting
	 *    room to fight again; the loser loses the horse, gets all their own
	 *    items back at once and goes to the spectate room. Last one standing is
	 *    the champion.
	 *  - When the event ends (champion, or [EventStop), every joiner goes to the
	 *    spectate room and gets all their own items back.
	 *
	 * A fighter who disconnects loses the fight. A waiting player who is
	 * offline when picked is knocked out.
	 */
	public static class OneVsOne
	{
		// -----------------------------------------------------------------
		//  SETTINGS
		// -----------------------------------------------------------------

		public static Map EventMap { get { return Map.Felucca; } }

		public static readonly Point3D SpectateRoom = new Point3D( 5190, 2165, 0 );

		public static readonly Point3D[] WaitingRooms = new Point3D[]
			{
				new Point3D( 5198, 2175, 0 ),
				new Point3D( 5198, 2155, 0 )
			};

		public static readonly Point3D ArenaA = new Point3D( 5196, 2165, 0 );
		public static readonly Point3D ArenaB = new Point3D( 5210, 2165, 0 );

		public static readonly TimeSpan JoinTime = TimeSpan.FromMinutes( 2.0 );	// 2 for GM testing; set back to 10.0 for real events
		public const int CountdownSeconds = 10;
		public static readonly TimeSpan AfterFightDelay = TimeSpan.FromSeconds( 3.0 );	// before winner/loser are moved
		public static readonly TimeSpan BetweenFights = TimeSpan.FromSeconds( 10.0 );	// before the next pair is picked
		public static readonly TimeSpan ChampionDelay = TimeSpan.FromSeconds( 2.0 );	// after the final fight, before everyone is sent back

		public const int AnnounceHue = 0x35;	// yellow
		public const int CountdownHue = 0x22;	// red

		// -----------------------------------------------------------------
		//  STATE (not saved: no event survives a restart)
		// -----------------------------------------------------------------

		private static bool m_Running;
		private static DateTime m_JoinEnds;
		private static List<Mobile> m_Joiners = new List<Mobile>();
		private static List<Mobile> m_Out = new List<Mobile>();	// knocked out, waiting in the spectate room

		private static Mobile m_FighterA, m_FighterB;
		private static bool m_Fighting;		// countdown over, they can hit each other

		private static Timer m_JoinTimer, m_MatchTimer, m_NextTimer;

		private static Dictionary<Mobile, BaseMount> m_Horses = new Dictionary<Mobile, BaseMount>();

		// Every joiner's surcoat gets its own hue from this range, kept for the whole event.
		public const int SurcoatHueMin = 2, SurcoatHueMax = 500;
		private static Dictionary<Mobile, int> m_SurcoatHues = new Dictionary<Mobile, int>();

		/// <summary>This joiner's surcoat hue: picked once at random, never shared with another joiner (unless all 499 are taken).</summary>
		public static int SurcoatHue( Mobile m )
		{
			int hue;

			if ( m_SurcoatHues.TryGetValue( m, out hue ) )
				return hue;

			List<int> free = new List<int>();

			for ( int h = SurcoatHueMin; h <= SurcoatHueMax; ++h )
				if ( !m_SurcoatHues.ContainsValue( h ) )
					free.Add( h );

			hue = ( free.Count > 0 ) ? free[Utility.Random( free.Count )] : Utility.RandomMinMax( SurcoatHueMin, SurcoatHueMax );
			m_SurcoatHues[m] = hue;
			return hue;
		}

		// Set when a champion is decided: 1st, 2nd, 3rd... Rewards are handed out when the event ends.
		private static List<Mobile> m_Placings = new List<Mobile>();

		/// <summary>Tourney scrolls for 1st, 2nd and 3rd place; everyone else who joined gets ParticipantReward.</summary>
		public static readonly int[] PlaceRewards = new int[] { 15, 8, 5 };
		public const int ParticipantReward = 1;

		/// <summary>Fight results are only shown to people near the arena, not the whole shard.</summary>
		public const int ArenaMessageRange = 40;

		public static bool Running { get { return m_Running; } }
		public static bool JoinOpen { get { return m_Running && DateTime.UtcNow < m_JoinEnds; } }
		public static TimeSpan JoinTimeLeft { get { return JoinOpen ? m_JoinEnds - DateTime.UtcNow : TimeSpan.Zero; } }
		public static int JoinerCount { get { return m_Joiners.Count; } }

		public static void Initialize()
		{
			EventSink.PlayerDeath += new PlayerDeathEventHandler( OnPlayerDeath );
		}

		/// <summary>Joined and not knocked out yet.</summary>
		public static bool IsJoiner( Mobile m )
		{
			return m_Running && m != null && m_Joiners.Contains( m ) && !m_Out.Contains( m );
		}

		public static bool IsFighter( Mobile m )
		{
			return m_Running && m != null && ( m == m_FighterA || m == m_FighterB );
		}

		/// <summary>True for the two fighters once their countdown is over.</summary>
		public static bool AreOpponents( Mobile a, Mobile b )
		{
			return m_Fighting && a != null && b != null && a != b && IsFighter( a ) && IsFighter( b );
		}

		// -----------------------------------------------------------------
		//  NOTORIETY (called from Scripts/Misc/Notoriety.cs)
		// -----------------------------------------------------------------

		/// <summary>The player behind a mobile: itself, or the master of a pet or summon.</summary>
		private static Mobile PlayerOf( Mobile m )
		{
			BaseCreature bc = m as BaseCreature;

			if ( bc != null )
			{
				Mobile master = bc.GetMaster();

				if ( master != null )
					return master;
			}

			return m;
		}

		/// <summary>
		/// Null if the event has no say. Otherwise: joiners can only hurt, and be
		/// hurt by, their opponent during a fight.
		/// </summary>
		public static bool? AllowHarmful( Mobile from, Mobile target )
		{
			if ( !m_Running )
				return null;

			Mobile a = PlayerOf( from ), b = PlayerOf( target );

			if ( !IsJoiner( a ) && !IsJoiner( b ) )
				return null;

			return AreOpponents( a, b );
		}

		/// <summary>Null if the event has no say. Otherwise joiners can only help themselves (no outside heals).</summary>
		public static bool? AllowBeneficial( Mobile from, Mobile target )
		{
			if ( !m_Running )
				return null;

			Mobile a = PlayerOf( from ), b = PlayerOf( target );

			if ( !IsJoiner( a ) && !IsJoiner( b ) )
				return null;

			return a == b;
		}

		/// <summary>Fighters see each other orange: attacking is never criminal and the loser can't report murder.</summary>
		public static bool IsEnemy( Mobile source, Mobile target )
		{
			return m_Running && AreOpponents( PlayerOf( source ), PlayerOf( target ) );
		}

		// -----------------------------------------------------------------
		//  START / END
		// -----------------------------------------------------------------

		public static void Begin()
		{
			StopTimers();

			m_Running = true;
			m_JoinEnds = DateTime.UtcNow + JoinTime;
			m_Joiners.Clear();
			m_Out.Clear();
			m_Placings.Clear();
			m_SurcoatHues.Clear();
			m_FighterA = m_FighterB = null;
			m_Fighting = false;

			m_JoinTimer = Timer.DelayCall( TimeSpan.FromMinutes( 1.0 ), TimeSpan.FromMinutes( 1.0 ), new TimerCallback( JoinTick ) );
		}

		/// <summary>Ends the event: every joiner goes to the spectate room with their own items back.</summary>
		public static void End()
		{
			if ( !m_Running )
				return;

			StopTimers();

			if ( m_FighterA != null ) StoneSystem.Unstone( m_FighterA, false );
			if ( m_FighterB != null ) StoneSystem.Unstone( m_FighterB, false );

			m_Running = false;
			m_Fighting = false;
			m_FighterA = m_FighterB = null;

			ArenaWall.CloseAll();

			List<Mobile> all = new List<Mobile>( m_Joiners );
			List<Mobile> outs = new List<Mobile>( m_Out );

			m_Joiners.Clear();
			m_Out.Clear();

			foreach ( Mobile m in all )
			{
				RemoveHorse( m );

				// Knocked-out players already have their items back and may have left.
				if ( outs.Contains( m ) && EventItemsDeed.Find( m ) == null )
					continue;

				Release( m );
			}

			m_Horses.Clear();
			m_SurcoatHues.Clear();

			GiveRewards();
		}

		/// <summary>Only when there was a champion: 15 / 8 / 5 tourney scrolls for the top three, 1 for everyone else.</summary>
		private static void GiveRewards()
		{
			List<Mobile> placings = new List<Mobile>( m_Placings );
			m_Placings.Clear();

			for ( int i = 0; i < placings.Count; ++i )
			{
				Mobile m = placings[i];

				if ( m == null || m.Deleted )
					continue;

				int amount = ( i < PlaceRewards.Length ) ? PlaceRewards[i] : ParticipantReward;

				TourneyScroll scrolls = new TourneyScroll( amount );

				if ( m.Backpack != null )
					m.Backpack.DropItem( scrolls );
				else if ( m.BankBox != null )
					m.BankBox.DropItem( scrolls );
				else
				{
					scrolls.Delete();
					continue;
				}

				if ( m.NetState != null )
					m.SendMessage( AnnounceHue, "You placed {0} and earned {1} tourney scroll{2}.", Ordinal( i + 1 ), amount, amount == 1 ? "" : "s" );
			}
		}

		private static string Ordinal( int n )
		{
			switch ( n )
			{
				case 1: return "1st";
				case 2: return "2nd";
				case 3: return "3rd";
				default: return n + "th";
			}
		}

		/// <summary>A line for everyone near the arena (spectators, waiting players and fighters).</summary>
		private static void ArenaMessage( string text )
		{
			IPooledEnumerable eable = EventMap.GetClientsInRange( ArenaA, ArenaMessageRange );

			foreach ( NetState ns in eable )
			{
				if ( ns.Mobile != null )
					ns.Mobile.SendMessage( AnnounceHue, text );
			}

			eable.Free();
		}

		private static void StopTimers()
		{
			if ( m_JoinTimer != null ) { m_JoinTimer.Stop(); m_JoinTimer = null; }
			if ( m_MatchTimer != null ) { m_MatchTimer.Stop(); m_MatchTimer = null; }
			if ( m_NextTimer != null ) { m_NextTimer.Stop(); m_NextTimer = null; }
		}

		/// <summary>Back to normal: alive, unfrozen, own items back, in the spectate room.</summary>
		private static void Release( Mobile m )
		{
			if ( m == null || m.Deleted )
				return;

			StoneSystem.Unstone( m, false );

			if ( !m.Alive )
				m.Resurrect();

			if ( m.Corpse != null && !m.Corpse.Deleted )
				m.Corpse.Delete();	// empty anyway: event gear is blessed

			Heal( m );

			m.Frozen = false;
			m.Blessed = false;

			EventItemsDeed deed = EventItemsDeed.Find( m );

			if ( deed != null )
				deed.Restore( false );

			if ( m.NetState == null && m.Map == Map.Internal )
			{
				// Logged out: they'll appear in the spectate room next time they log in.
				m.LogoutLocation = SpectateRoom;
				m.LogoutMap = EventMap;
			}
			else
			{
				m.MoveToWorld( SpectateRoom, EventMap );
			}
		}

		// -----------------------------------------------------------------
		//  JOIN / SPECTATE
		// -----------------------------------------------------------------

		/// <summary>Joins the event. Returns why not, or null if it worked.</summary>
		public static string TryJoin( Mobile m )
		{
			if ( !m_Running )
				return "There is no event running right now.";

			if ( m_Joiners.Contains( m ) )
				return "You have already joined.";

			if ( !JoinOpen )
				return "Joining is closed, but you can still spectate.";

			if ( !m.Alive )
				return "You must be alive to join.";

			if ( m.Holding != null )
				return "Put down what you are holding first.";

			if ( Server.Spells.SpellHelper.CheckCombat( m ) )
				return "You can't join while you are in combat.";

			if ( m.Backpack == null )
				return "You need a backpack to join.";

			EventItemsDeed deed = EventItemsDeed.StoreFrom( m );

			if ( deed == null )
				return "Your items could not be stored, so you can't join.";

			EventKit.Give( m, deed );

			m_Joiners.Add( m );

			Heal( m );
			m.Blessed = true;	// safe while waiting
			m.Combatant = null;
			m.Warmode = false;

			m.MoveToWorld( WaitingRooms[Utility.Random( WaitingRooms.Length )], EventMap );

			m.SendMessage( AnnounceHue, "You joined the 1v1 Event. Fights start in {0}.", FormatTime( JoinTimeLeft ) );

			return null;
		}

		/// <summary>Goes to the spectate room. Returns why not, or null if it worked.</summary>
		public static string TrySpectate( Mobile m )
		{
			if ( !m_Running )
				return "There is no event running right now.";

			if ( IsJoiner( m ) )
				return "You are taking part in the event.";

			if ( !m.Alive )
				return "You must be alive to spectate.";

			if ( Server.Spells.SpellHelper.CheckCombat( m ) )
				return "You can't do that while you are in combat.";

			m.MoveToWorld( SpectateRoom, EventMap );

			return null;
		}

		/// <summary>Once a minute while joining is open: reminders, then close it.</summary>
		private static void JoinTick()
		{
			if ( !m_Running )
				return;

			TimeSpan left = m_JoinEnds - DateTime.UtcNow;
			int minutes = (int)Math.Round( left.TotalMinutes );

			if ( minutes <= 0 )
			{
				if ( m_JoinTimer != null ) { m_JoinTimer.Stop(); m_JoinTimer = null; }
				CloseJoining();
			}

		}

		private static void CloseJoining()
		{
			DropOffline();

			if ( m_Joiners.Count < 2 )
			{
				World.Broadcast( AnnounceHue, true, "1v1 Event cancelled: not enough players joined." );
				EventManager.Stop( false );
				return;
			}

			World.Broadcast( AnnounceHue, true, "1v1 Event: joining is closed. Let the fights begin!" );
			ScheduleNext( TimeSpan.FromSeconds( 5.0 ) );
		}

		/// <summary>Anyone not knocked out who has logged off is out.</summary>
		private static void DropOffline()
		{
			List<Mobile> gone = new List<Mobile>();

			foreach ( Mobile m in m_Joiners )
			{
				if ( !m_Out.Contains( m ) && ( m.Deleted || m.NetState == null ) )
					gone.Add( m );
			}

			foreach ( Mobile m in gone )
				KnockOut( m );
		}

		/// <summary>Out of the event: horse gone, alive, all their own items back, in the spectate room.</summary>
		private static void KnockOut( Mobile m )
		{
			if ( !m_Out.Contains( m ) )
				m_Out.Add( m );

			RemoveHorse( m );

			if ( m.Deleted )
				return;

			if ( !m.Alive )
				m.Resurrect();

			if ( m.Corpse != null && !m.Corpse.Deleted )
				m.Corpse.Delete();	// empty anyway: event gear is blessed

			Heal( m );
			ClearCombat( m );

			Release( m );

			if ( m.NetState != null )
				m.SendMessage( AnnounceHue, "You're out. Your items have been returned." );
		}

		// -----------------------------------------------------------------
		//  ARENA HORSES
		// -----------------------------------------------------------------

		/// <summary>Puts the fighter on a fresh horse. They can't get off it in the arena.</summary>
		private static void GiveHorse( Mobile m )
		{
			RemoveHorse( m );

			if ( m.Mount != null )
				return;

			Horse horse = new Horse();
			horse.Name = "an arena horse";
			horse.SetControlMaster( m );
			horse.Rider = m;

			m_Horses[m] = horse;
		}

		/// <summary>Takes the fighter's arena horse away, ridden or not.</summary>
		private static void RemoveHorse( Mobile m )
		{
			BaseMount horse;

			if ( m == null || !m_Horses.TryGetValue( m, out horse ) )
				return;

			m_Horses.Remove( m );

			if ( horse == null || horse.Deleted )
				return;

			if ( horse.Rider != null )
				horse.Rider = null;

			horse.Delete();
		}

		// -----------------------------------------------------------------
		//  FIGHTS
		// -----------------------------------------------------------------

		private static void ScheduleNext( TimeSpan delay )
		{
			if ( m_NextTimer != null )
				m_NextTimer.Stop();

			m_NextTimer = Timer.DelayCall( delay, new TimerCallback( NextMatch ) );
		}

		private static void NextMatch()
		{
			m_NextTimer = null;

			if ( !m_Running )
				return;

			DropOffline();

			List<Mobile> left = new List<Mobile>();

			foreach ( Mobile m in m_Joiners )
			{
				if ( !m_Out.Contains( m ) )
					left.Add( m );
			}

			if ( left.Count == 0 )
			{
				EventManager.Stop();
				return;
			}

			if ( left.Count == 1 )
			{
				Champion( left[0] );
				return;
			}

			Mobile a = left[Utility.Random( left.Count )];
			left.Remove( a );
			Mobile b = left[Utility.Random( left.Count )];

			StartMatch( a, b );
		}

		private static void StartMatch( Mobile a, Mobile b )
		{
			m_FighterA = a;
			m_FighterB = b;
			m_Fighting = false;

			Ready( a, ArenaA );
			Ready( b, ArenaB );

			a.Direction = a.GetDirectionTo( b );
			b.Direction = b.GetDirectionTo( a );

			ArenaMessage( String.Format( "{0} vs {1}", a.Name, b.Name ) );

			m_MatchTimer = new CountdownTimer();
			m_MatchTimer.Start();
		}

		/// <summary>Full health, nothing hanging over from before, frozen and safe in the arena.</summary>
		private static void Ready( Mobile m, Point3D spot )
		{
			if ( !m.Alive )
				m.Resurrect();

			Heal( m );
			ClearCombat( m );

			m.Blessed = true;

			m.MoveToWorld( spot, EventMap );
			GiveHorse( m );

			// Turned to stone (body, hair, gear and horse) until the countdown ends.
			StoneSystem.Stone( m, true, false );
			m.Frozen = true;
			m.PlaySound( 0x1F6 );	// stone sound, no message
		}

		private static void Heal( Mobile m )
		{
			m.Hits = m.HitsMax;
			m.Stam = m.StamMax;
			m.Mana = m.ManaMax;
			m.Poison = null;
			m.Paralyzed = false;
		}

		private static void ClearCombat( Mobile m )
		{
			m.Combatant = null;
			m.Warmode = false;
			m.Aggressors.Clear();
			m.Aggressed.Clear();
			m.Delta( MobileDelta.Noto );
		}

		/// <summary>10..1 over both fighters' heads, then "Fight!". Afterwards watches for a fighter leaving.</summary>
		private class CountdownTimer : Timer
		{
			private int m_Count = CountdownSeconds;

			public CountdownTimer() : base( TimeSpan.Zero, TimeSpan.FromSeconds( 1.0 ) )
			{
				Priority = TimerPriority.TwoFiftyMS;
			}

			protected override void OnTick()
			{
				if ( !m_Running || m_FighterA == null || m_FighterB == null )
				{
					Stop();
					return;
				}

				if ( CheckForfeit() )
					return;

				if ( m_Fighting )
					return;	// the fight is on: just watching for a forfeit

				if ( m_Count > 0 )
				{
					Say( m_Count.ToString() );
					--m_Count;
					return;
				}

				Say( "Fight!" );

				foreach ( Mobile m in new Mobile[]{ m_FighterA, m_FighterB } )
				{
					StoneSystem.Unstone( m, false );
					m.Frozen = false;
					m.Blessed = false;
					m.Delta( MobileDelta.Noto );
				}

				ArenaWall.OpenAll();	// the wall between them drops
				m_Fighting = true;
			}

			private static void Say( string text )
			{
				m_FighterA.PublicOverheadMessage( MessageType.Regular, CountdownHue, false, text );
				m_FighterB.PublicOverheadMessage( MessageType.Regular, CountdownHue, false, text );
			}
		}

		/// <summary>A fighter who logged out or was deleted loses. True if the match ended.</summary>
		private static bool CheckForfeit()
		{
			bool aGone = m_FighterA.Deleted || m_FighterA.NetState == null;
			bool bGone = m_FighterB.Deleted || m_FighterB.NetState == null;

			if ( aGone && bGone )
			{
				Mobile a = m_FighterA, b = m_FighterB;

				EndMatchState();
				KnockOut( a );
				KnockOut( b );
				ScheduleNext( BetweenFights );
				return true;
			}

			if ( aGone )
			{
				EndMatch( m_FighterB, m_FighterA, true );
				return true;
			}

			if ( bGone )
			{
				EndMatch( m_FighterA, m_FighterB, true );
				return true;
			}

			return false;
		}

		private static void OnPlayerDeath( PlayerDeathEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( !IsFighter( m ) )
				return;

			Mobile winner = ( m == m_FighterA ) ? m_FighterB : m_FighterA;

			EndMatch( winner, m, false );
		}

		private static void EndMatchState()
		{
			if ( m_MatchTimer != null )
			{
				m_MatchTimer.Stop();
				m_MatchTimer = null;
			}

			foreach ( Mobile m in new Mobile[]{ m_FighterA, m_FighterB } )
			{
				if ( m == null )
					continue;

				StoneSystem.Unstone( m, false );
				m.Frozen = false;
				m.Blessed = true;
			}

			m_FighterA = m_FighterB = null;
			m_Fighting = false;

			ArenaWall.CloseAll();	// the wall comes back up
		}

		private static void EndMatch( Mobile winner, Mobile loser, bool forfeit )
		{
			EndMatchState();

			m_Out.Add( loser );

			ArenaMessage( String.Format( "{0} defeats {1}", winner.Name, loser.Name ) );

			// The final fight: no trip back to the waiting room, straight to the champion.
			if ( FightersLeft() <= 1 )
			{
				Champion( winner );
				return;
			}

			Timer.DelayCall( AfterFightDelay, new TimerStateCallback( SendBack ), new object[]{ winner, loser } );
			ScheduleNext( AfterFightDelay + BetweenFights );
		}

		/// <summary>Joiners not knocked out yet.</summary>
		private static int FightersLeft()
		{
			int count = 0;

			foreach ( Mobile m in m_Joiners )
			{
				if ( !m_Out.Contains( m ) )
					++count;
			}

			return count;
		}

		/// <summary>Winner: fresh kit, back to a waiting room. Loser: to the spectate room until the event ends.</summary>
		private static void SendBack( object state )
		{
			if ( !m_Running )
				return;

			object[] pair = (object[])state;
			Mobile winner = (Mobile)pair[0];
			Mobile loser = (Mobile)pair[1];

			if ( winner != null && !winner.Deleted )
			{
				RemoveHorse( winner );

				if ( !winner.Alive )
					winner.Resurrect();

				if ( winner.Corpse != null && !winner.Corpse.Deleted )
					winner.Corpse.Delete();

				Heal( winner );
				ClearCombat( winner );
				winner.Blessed = true;

				EventItemsDeed deed = EventItemsDeed.Find( winner );

				if ( deed != null )
					EventKit.Give( winner, deed );

				winner.MoveToWorld( WaitingRooms[Utility.Random( WaitingRooms.Length )], EventMap );
			}

			if ( loser != null )
				KnockOut( loser );
		}

		private static void Champion( Mobile m )
		{
			World.Broadcast( AnnounceHue, true, "1v1 Event: {0} is the champion!", m.Name );

			if ( m_NextTimer != null )
			{
				m_NextTimer.Stop();
				m_NextTimer = null;
			}

			// Placings for the rewards: the champion, then the players knocked out last.
			m_Placings.Clear();
			m_Placings.Add( m );

			for ( int i = m_Out.Count - 1; i >= 0; --i )
			{
				if ( !m_Placings.Contains( m_Out[i] ) )
					m_Placings.Add( m_Out[i] );
			}

			// Shortly after: everyone (champion included) to the spectate room with their items, mounts and rewards.
			Timer.DelayCall( ChampionDelay, new TimerCallback( EventManager.StopQuietly ) );
		}

		public static string FormatTime( TimeSpan t )
		{
			int minutes = (int)t.TotalMinutes;
			int seconds = t.Seconds;

			if ( minutes > 0 )
				return String.Format( "{0} min {1} sec", minutes, seconds );

			return String.Format( "{0} sec", seconds );
		}
	}
}
