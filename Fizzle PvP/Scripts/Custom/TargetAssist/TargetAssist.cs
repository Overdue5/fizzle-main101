using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Targeting;

namespace Server.Custom.Targeting
{
	/// <summary>
	/// Makes assistant macros work without a delay step between casting and targeting.
	///
	/// Two things stop a no-delay macro from working, and neither is the client's
	/// fault:
	///
	///   1. The reply carries the wrong cursor id. ClassicUO answers with the id of
	///      the cursor it last saw, which on a target-first shard is often the one
	///      before this cast. TargetResponse treats a mismatched id as a forged
	///      reply and silently drops it, so the cursor just sits there.
	///
	///   2. The reply arrives before the cursor does. A macro's target step runs the
	///      instant the macro reaches it, which can beat the server's cursor down
	///      the wire. Stock has nothing to match the reply against and throws it
	///      away, which is what the 400ms delay in the macro was really paying for.
	///
	/// The first is handled by turning off id validation: every Target still checks
	/// range, line of sight and what kind of thing it will accept, so a reply can
	/// only ever do what the player could do by hand. The second is handled by
	/// holding an unmatched reply for a moment and answering the next cursor with it.
	/// </summary>
	public static class TargetAssist
	{
		/// <summary>
		/// Accept a reply whose cursor id does not match the cursor the server is
		/// holding. Needed for ClassicUO; harmless because the target itself still
		/// validates everything that matters.
		/// </summary>
		public static bool IgnoreTargetID = true;

		/// <summary>Hold a reply that arrived early and answer the next cursor with it.</summary>
		public static bool QueueEarlyReplies = true;

		/// <summary>
		/// How long an early reply is worth keeping. Long enough to cover the round
		/// trip and the cast that follows, short enough that it cannot escape the
		/// macro that sent it and answer some unrelated cursor later on.
		/// </summary>
		public static TimeSpan QueueWindow = TimeSpan.FromSeconds( 1.0 );

		private class PendingReply
		{
			public Serial Serial;
			public DateTime Expires;

			public PendingReply( Serial serial )
			{
				Serial = serial;
				Expires = DateTime.Now + QueueWindow;
			}
		}

		private static readonly Dictionary<Mobile, PendingReply> m_Pending = new Dictionary<Mobile, PendingReply>();

		public static void Configure()
		{
			Target.TargetIDValidation = !IgnoreTargetID;

			Target.EarlyResponse = new Target.EarlyResponseHandler( OnEarlyResponse );
			Target.Raised = new Target.RaisedHandler( OnTargetRaised );
			Target.ResponseSeen = new Target.ResponseSeenHandler( OnResponseSeen );
		}

		public static void Initialize()
		{
			CommandSystem.Register( "TargetAssist", AccessLevel.Administrator, new CommandEventHandler( TargetAssist_OnCommand ) );
			CommandSystem.Register( "TargetDebug", AccessLevel.Administrator, new CommandEventHandler( TargetDebug_OnCommand ) );
		}

		#region Diagnostics

		/// <summary>Who is watching their own targeting traffic.</summary>
		private static readonly List<Mobile> m_Watching = new List<Mobile>();

		private static DateTime m_Started;

		private static void Trace( Mobile from, string format, params object[] args )
		{
			if ( from == null || !m_Watching.Contains( from ) )
				return;

			string line = String.Format( "[{0,7:F3}s] {1}", ( DateTime.Now - m_Started ).TotalSeconds, String.Format( format, args ) );

			from.SendMessage( line );
			Console.WriteLine( "TargetDebug {0}: {1}", from.Name, line );
		}

		/// <summary>Every reply, before anything is done with it.</summary>
		private static void OnResponseSeen( Mobile from, int targetID, Serial serial, Target current )
		{
			if ( current == null )
				Trace( from, "reply in: id={0} serial=0x{1:X} -- NO cursor up", targetID, serial.Value );
			else if ( current.TargetID != targetID )
				Trace( from, "reply in: id={0} serial=0x{1:X} -- cursor is {2} (id {3}), ids differ", targetID, serial.Value, current.GetType().Name, current.TargetID );
			else
				Trace( from, "reply in: id={0} serial=0x{1:X} -- matches cursor {2}", targetID, serial.Value, current.GetType().Name );
		}

		[Usage( "TargetDebug" )]
		[Description( "Logs your own target cursors and replies to the journal and console. Run it again to stop." )]
		public static void TargetDebug_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( m_Watching.Contains( from ) )
			{
				m_Watching.Remove( from );
				from.SendMessage( "Target debug off." );
				return;
			}

			m_Watching.Add( from );
			m_Started = DateTime.Now;

			from.SendMessage( "Target debug on. Every cursor and reply will be logged. Run " + Server.Commands.CommandSystem.Prefix + "targetdebug again to stop." );
		}

		#endregion

		/// <summary>A reply landed with no cursor to answer. Keep it for a moment.</summary>
		private static void OnEarlyResponse( Mobile from, Serial serial )
		{
			if ( !QueueEarlyReplies || from == null || from.Deleted )
				return;

			if ( !serial.IsMobile && !serial.IsItem )
				return;

			m_Pending[from] = new PendingReply( serial );

			Trace( from, "  -> held for the next cursor ({0:F2}s)", QueueWindow.TotalSeconds );
		}

		/// <summary>A cursor just went up. If a reply is already waiting, use it.</summary>
		private static void OnTargetRaised( Mobile from, Target target )
		{
			if ( from == null || target == null )
				return;

			Trace( from, "cursor up: {0} (id {1}){2}", target.GetType().Name, target.TargetID,
				m_Pending.ContainsKey( from ) ? ", a reply is waiting" : "" );

			if ( !QueueEarlyReplies )
				return;

			if ( !m_Pending.ContainsKey( from ) )
				return;

			/* Off the current call stack on purpose, and deliberately not tied to
			 * the cursor that triggered it.
			 *
			 * This fires from inside the Mobile.Target setter, so invoking a target
			 * here would run a whole spell inside an assignment that has not
			 * finished. Worse, a target-first cast raises two cursors in a row --
			 * the spell's own, then the proxy that replaces it -- and answering the
			 * first would skip the cast delay entirely. Waiting a slice and then
			 * answering whatever cursor is actually up lands on the proxy, which is
			 * the one that matters.
			 */
			Timer.DelayCall( TimeSpan.Zero, delegate { Answer( from ); } );
		}

		private static void Answer( Mobile from )
		{
			if ( from == null || from.Deleted )
				return;

			PendingReply reply;

			if ( !m_Pending.TryGetValue( from, out reply ) || reply == null )
				return;

			if ( DateTime.Now > reply.Expires )
			{
				m_Pending.Remove( from );
				return;
			}

			Target target = from.Target;

			// No cursor after all -- leave the reply queued, it may still be early.
			if ( target == null )
				return;

			m_Pending.Remove( from );

			object toTarget;

			if ( reply.Serial.IsMobile )
				toTarget = World.FindMobile( reply.Serial );
			else if ( reply.Serial.IsItem )
				toTarget = World.FindItem( reply.Serial );
			else
				return;

			if ( toTarget == null )
				return;

			Trace( from, "  -> answering {0} with the held reply", target.GetType().Name );

			target.Invoke( from, toTarget );
		}

		[Usage( "TargetAssist [on|off]" )]
		[Description( "Shows or sets assistant macro support: loose cursor ids and held early replies." )]
		public static void TargetAssist_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( e.Length == 1 )
			{
				string arg = e.GetString( 0 ).ToLower();

				if ( arg == "on" || arg == "true" )
				{
					IgnoreTargetID = true;
					QueueEarlyReplies = true;
				}
				else if ( arg == "off" || arg == "false" )
				{
					IgnoreTargetID = false;
					QueueEarlyReplies = false;
				}
				else
				{
					from.SendMessage( "Usage: [TargetAssist on | off" );
					return;
				}

				Target.TargetIDValidation = !IgnoreTargetID;
			}

			from.SendMessage( "Target assist: cursor id checking is {0}, early replies are {1} (window {2:F2}s).",
				IgnoreTargetID ? "off" : "on",
				QueueEarlyReplies ? "held" : "dropped",
				QueueWindow.TotalSeconds );
		}
	}
}
