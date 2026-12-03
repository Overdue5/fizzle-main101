using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Mobiles;

namespace Server.Events
{
	/* Fizzle: event system state. Only a placeholder for now -- there are no
	 * games yet. A GM starts and stops an "event" by name so the Event Master
	 * NPC and its gump can be seen in both states:
	 *
	 *   [EventStart <name>   Event Masters dress in gold, Join adds you to the list
	 *   [EventStop           Event Masters change back, the list is cleared
	 *
	 * Nothing here is saved: after a restart no event is running.
	 */
	public static class EventManager
	{
		private static string m_CurrentEvent;
		private static List<Mobile> m_Participants = new List<Mobile>();

		/// <summary>True while an event is running.</summary>
		public static bool Active{ get{ return m_CurrentEvent != null; } }

		/// <summary>Name of the running event, or null.</summary>
		public static string CurrentEvent{ get{ return m_CurrentEvent; } }

		public static List<Mobile> Participants{ get{ return m_Participants; } }

		public static void Initialize()
		{
			CommandSystem.Register( "EventStart", AccessLevel.GameMaster, new CommandEventHandler( EventStart_OnCommand ) );
			CommandSystem.Register( "EventStop", AccessLevel.GameMaster, new CommandEventHandler( EventStop_OnCommand ) );
		}

		[Usage( "EventStart <name>" )]
		[Description( "Starts a placeholder event: Event Masters dress in gold and players can join." )]
		private static void EventStart_OnCommand( CommandEventArgs e )
		{
			string name = e.ArgString.Trim();

			if ( name.Length == 0 )
				name = "Fizzle Event";

			Start( name );
			e.Mobile.SendMessage( 0x35, "Event started: {0}.", name );
		}

		[Usage( "EventStop" )]
		[Description( "Stops the running event." )]
		private static void EventStop_OnCommand( CommandEventArgs e )
		{
			if ( !Active )
			{
				e.Mobile.SendMessage( "No event is running." );
				return;
			}

			string name = m_CurrentEvent;
			Stop();
			e.Mobile.SendMessage( 0x35, "Event stopped: {0}.", name );
		}

		public static void Start( string name )
		{
			m_CurrentEvent = name;
			m_Participants.Clear();

			World.Broadcast( 0x35, true, "An event has started: {0}! Speak to an Event Master to join.", name );
			RefreshMasters();
		}

		public static void Stop()
		{
			m_CurrentEvent = null;
			m_Participants.Clear();

			RefreshMasters();
		}

		/// <summary>Adds a player to the running event. False if none is running or they already joined.</summary>
		public static bool Join( Mobile m )
		{
			if ( !Active || m == null || m_Participants.Contains( m ) )
				return false;

			m_Participants.Add( m );
			return true;
		}

		public static bool IsParticipant( Mobile m )
		{
			return m_Participants.Contains( m );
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
