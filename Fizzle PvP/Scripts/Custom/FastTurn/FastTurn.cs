using System;
using Server;
using Server.Commands;
using Server.Mobiles;

namespace Server.Custom.Movement
{
	/// <summary>
	/// Lets ClassicUO's and Orion's smooth/fast rotation work instead of fighting it.
	///
	/// Turning on the spot is not moving, but the server charges for it anyway. A
	/// player who only changes facing goes through PlayerMobile.Move, which adds
	/// ComputeMovementSpeed to m_NextMovementTime -- stock, that is Mobile.RunMount,
	/// a tenth of a second per turn. The movement throttle then refuses any request
	/// made while more than 0.4 seconds of credit is owed.
	///
	/// A client with smooth rotation sends a turn per frame, so four quick turns
	/// spend the whole 0.4 second budget and the throttle starts dropping packets.
	/// The client sees a rejection, snaps back to the facing the server last agreed
	/// to, and the rotation stutters -- and worse, the movement that follows the
	/// turn is throttled too.
	///
	/// The fix is to stop charging movement time for something that is not movement.
	/// Turning does not touch the fastwalk step queue and never did, so nothing here
	/// weakens speedhack protection: real steps still cost their real delay.
	/// </summary>
	public static class FastTurn
	{
		/// <summary>False restores the stock behaviour: a turn costs Mobile.RunMount.</summary>
		public static bool Enabled = true;

		/// <summary>
		/// What a pure direction change costs against the movement throttle.
		///
		/// 0.02 allows 50 turns a second, far more than any client asks for, while
		/// still leaving a ceiling on a client that spams turn packets. TimeSpan.Zero
		/// removes the ceiling entirely.
		/// </summary>
		public static TimeSpan TurnDelay = TimeSpan.FromSeconds( 0.02 );

		/// <summary>
		/// Called from PlayerMobile.ComputeMovementSpeed when the requested direction
		/// differs from the current one.
		/// </summary>
		public static TimeSpan GetTurnDelay()
		{
			if ( !Enabled )
				return Mobile.RunMount; // stock: 0.1s per turn

			return TurnDelay;
		}

		public static void Initialize()
		{
			CommandSystem.Register( "FastTurn", AccessLevel.Administrator, new CommandEventHandler( FastTurn_OnCommand ) );
		}

		[Usage( "FastTurn [on|off|<seconds>]" )]
		[Description( "Shows or sets what turning on the spot costs against the movement throttle." )]
		public static void FastTurn_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( e.Length == 1 )
			{
				string arg = e.GetString( 0 ).ToLower();

				if ( arg == "on" || arg == "true" )
				{
					Enabled = true;
				}
				else if ( arg == "off" || arg == "false" )
				{
					Enabled = false;
				}
				else
				{
					double seconds;

					if ( Double.TryParse( arg, out seconds ) && seconds >= 0.0 && seconds <= 1.0 )
					{
						TurnDelay = TimeSpan.FromSeconds( seconds );
						Enabled = true;
					}
					else
					{
						from.SendMessage( "Usage: [FastTurn on | off | <seconds between 0 and 1>" );
						return;
					}
				}
			}

			if ( Enabled )
				from.SendMessage( "Fast turning is on. A turn costs {0:F3}s against the movement throttle.", TurnDelay.TotalSeconds );
			else
				from.SendMessage( "Fast turning is off. A turn costs the stock {0:F3}s.", Mobile.RunMount.TotalSeconds );
		}
	}
}
