using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Mobiles;

namespace Server.Events
{
	/* Fizzle: event system state. The event game is the 1v1 event (OneVsOne.cs).
	 *
	 *   [EventStart [name]   starts it: Event Masters dress in gold and shoot
	 *                        fireworks, players can Join for 10 minutes or Spectate
	 *   [EventStop           ends it: every joiner goes to the spectate room
	 *                        and gets their own items back
	 *
	 * Nothing here is saved: after a restart no event is running (players'
	 * stored items come back when they log in).
	 */
	public static class EventManager
	{
		public const string DefaultName = "1v1 Event";

		private static string m_CurrentEvent;

		/// <summary>True while an event is running.</summary>
		public static bool Active{ get{ return m_CurrentEvent != null; } }

		/// <summary>Name of the running event, or null.</summary>
		public static string CurrentEvent{ get{ return m_CurrentEvent; } }

		public static void Initialize()
		{
			CommandSystem.Register( "EventStart", AccessLevel.GameMaster, new CommandEventHandler( EventStart_OnCommand ) );
			CommandSystem.Register( "EventStop", AccessLevel.GameMaster, new CommandEventHandler( EventStop_OnCommand ) );
		}

		[Usage( "EventStart [name]" )]
		[Description( "Starts the 1v1 event: 10 minutes to join or spectate at an Event Master, then the fights begin." )]
		private static void EventStart_OnCommand( CommandEventArgs e )
		{
			if ( Active )
			{
				e.Mobile.SendMessage( "An event is already running: {0}. Use [EventStop first.", m_CurrentEvent );
				return;
			}

			string name = e.ArgString.Trim();

			if ( name.Length == 0 )
				name = DefaultName;

			Start( name );	// the shard-wide broadcast tells staff too
		}

		[Usage( "EventStop" )]
		[Description( "Stops the running event. Everyone who joined goes to the spectate room and gets their items back." )]
		private static void EventStop_OnCommand( CommandEventArgs e )
		{
			if ( !Active )
			{
				e.Mobile.SendMessage( "No event is running." );
				return;
			}

			Stop();	// the shard-wide broadcast tells staff too
		}

		public static void Start( string name )
		{
			m_CurrentEvent = name;

			OneVsOne.Begin();

			World.Broadcast( 0x35, true, "{0} has started! Visit an Event Master to join. Joining closes in {1} minutes.", name, (int)OneVsOne.JoinTime.TotalMinutes );
			RefreshMasters();
		}

		/// <summary>Ends the event and says so to everyone.</summary>
		public static void Stop()
		{
			Stop( true );
		}

		/// <summary>Ends the event. announce: false when a champion or cancel message was already sent.</summary>
		public static void Stop( bool announce )
		{
			if ( !Active )
				return;

			string name = m_CurrentEvent;

			OneVsOne.End();
			m_CurrentEvent = null;

			if ( announce )
				World.Broadcast( 0x35, true, "{0} has ended.", name );

			RefreshMasters();
		}

		/// <summary>Ends the event without another broadcast (timer callback).</summary>
		public static void StopQuietly()
		{
			Stop( false );
		}

		/// <summary>Re-dresses every Event Master for the current state.</summary>
		public static void RefreshMasters()
		{
			List<EventMaster> masters = new List<EventMaster>();

			foreach ( Mobile m in World.Mobiles.Values )
			{
				if ( m is EventMaster && !m.Deleted )
					masters.Add( (EventMaster)m );
			}

			foreach ( EventMaster master in masters )
				master.UpdateOutfit();
		}
	}
}
