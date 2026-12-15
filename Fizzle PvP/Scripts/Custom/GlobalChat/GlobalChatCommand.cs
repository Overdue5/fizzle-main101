using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Misc;
using Server.Network;

namespace Server.Commands
{
	/// <summary>
	/// Fizzle: .c / .chat -- shard-wide chat. Everyone online sees
	/// "[Name]: text", coloured by the sender's name colour:
	/// blue (innocent), grey (criminal or karma grey), red (murderer or karma red).
	/// </summary>
	public class GlobalChatCommand
	{
		/// <summary>Message hues. Change these to recolour the chat.</summary>
		public static int HueBlue  = 0x59;  // light blue
		public static int HueGrey  = 0x3B2; // light grey
		public static int HueRed   = 0x21;  // light red

		/// <summary>Longest message allowed.</summary>
		public static int MaxLength = 200;

		/// <summary>Time a player must wait between messages (staff are exempt).</summary>
		public static TimeSpan Cooldown = TimeSpan.FromSeconds( 2.0 );

		private static Dictionary<Mobile, DateTime> m_LastSent = new Dictionary<Mobile, DateTime>();

		public static void Initialize()
		{
			CommandSystem.Register( "C", AccessLevel.Player, new CommandEventHandler( Chat_OnCommand ) );
			CommandSystem.Register( "Chat", AccessLevel.Player, new CommandEventHandler( Chat_OnCommand ) );
		}

		/// <summary>The hue for this player's name: red, grey or blue.</summary>
		public static int GetHue( Mobile m )
		{
			if ( m.Kills >= 5 || FameKarmaConfig.IsPlayerKarmaRed( m ) )
				return HueRed;

			if ( m.Criminal || FameKarmaConfig.IsPlayerKarmaGrey( m ) )
				return HueGrey;

			return HueBlue;
		}

		[Usage( "C <message>" )]
		[Aliases( "Chat" )]
		[Description( "Sends a message to everyone online. Your name shows in your colour: blue, grey or red." )]
		public static void Chat_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;
			string text = e.ArgString == null ? "" : e.ArgString.Trim();

			if ( text.Length == 0 )
			{
				from.SendMessage( 0x22, "Usage: {0}c <message>", CommandSystem.Prefix );
				return;
			}

			if ( from.Squelched && from.AccessLevel == AccessLevel.Player )
			{
				from.SendMessage( 0x22, "Thou canst not speak in chat." );
				return;
			}

			if ( from.AccessLevel == AccessLevel.Player )
			{
				DateTime last;

				if ( m_LastSent.TryGetValue( from, out last ) && DateTime.UtcNow - last < Cooldown )
				{
					from.SendMessage( 0x22, "Thou must wait a moment before chatting again." );
					return;
				}

				m_LastSent[from] = DateTime.UtcNow;
			}

			if ( text.Length > MaxLength )
				text = text.Substring( 0, MaxLength );

			string line = String.Format( "[{0}]: {1}", from.Name, text );
			int hue = GetHue( from );

			foreach ( NetState ns in NetState.Instances )
			{
				Mobile m = ns.Mobile;

				if ( m != null )
					m.SendMessage( hue, line );
			}
		}
	}
}
