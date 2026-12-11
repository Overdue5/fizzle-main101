using System;
using System.Collections.Generic;
using System.Reflection;
using Server;
using Server.Commands;
using Server.Network;

namespace Server.Gumps
{
	/// <summary>
	/// Fizzle: .help / .commands for players. A parchment scroll (the same art as the
	/// paperdoll profile window) listing the commands in black, each with a gem button.
	/// Clicking a gem opens a second scroll beside it saying what that command does.
	/// Long lists are split into pages with arrow buttons.
	/// </summary>
	public class CommandListGump : Gump
	{
		/// <summary>Height of one 0x821 / 0x822 scroll segment.</summary>
		private const int SegmentHeight = 70;

		/// <summary>The scroll never grows past this many segments; longer lists get pages.</summary>
		private const int MaxSegments = 5;

		/// <summary>Height of one command row.</summary>
		private const int RowHeight = 20;

		/// <summary>Room kept at the bottom of the list for the page arrows.</summary>
		private const int NavHeight = 22;

		private const int ButtonNormal = 2117, ButtonPressed = 2118;	// small gem
		private const int PrevNormal = 5603, PrevPressed = 5607;		// small left arrow
		private const int NextNormal = 5601, NextPressed = 5605;		// small right arrow

		private const int PrevButtonID = 1, NextButtonID = 2, CommandButtonBase = 100;

		/// <summary>Played when the list opens (.help / .commands / .cmd / command list scroll).</summary>
		public static int OpenSound = 0x249;

		/// <summary>Played when flipping to another page.</summary>
		public static int PageSound = 0x55;

		private List<CommandEntry> m_Commands;
		private int m_Page;

		/// <summary>
		/// Opens the list for this player with the open sound: every command they can use,
		/// minus staff-only ones and the .commands / .cmd aliases.
		/// </summary>
		public static void Open( Mobile m )
		{
			List<CommandEntry> list = new List<CommandEntry>();

			foreach ( CommandEntry entry in CommandSystem.Entries.Values )
			{
				if ( m.AccessLevel < entry.AccessLevel )
					continue;

				if ( m.AccessLevel == AccessLevel.Player && CommandHandlers.IsHiddenFromPlayers( entry.Command ) )
					continue;

				list.Add( entry );
			}

			list.Sort();

			m.CloseGump( typeof( CommandListGump ) );
			m.CloseGump( typeof( CommandInfoGump ) );
			m.PlaySound( OpenSound );
			m.SendGump( new CommandListGump( list ) );
		}

		/// <summary>"online" -> "Online"; the rest of the name is left as registered.</summary>
		public static string Capitalize( string name )
		{
			if ( String.IsNullOrEmpty( name ) )
				return name;

			return Char.ToUpper( name[0] ) + name.Substring( 1 );
		}

		private static int Segments( int rows )
		{
			int needed = rows * RowHeight + 10;
			return Math.Max( 1, Math.Min( MaxSegments, ( needed + SegmentHeight - 1 ) / SegmentHeight ) );
		}

		/// <summary>Rows that fit on one page of the tallest scroll, leaving room for the arrows.</summary>
		private static int RowsPerPage { get { return ( MaxSegments * SegmentHeight - 8 - NavHeight ) / RowHeight; } }

		public CommandListGump( List<CommandEntry> commands ) : this( commands, 0 )
		{
		}

		public CommandListGump( List<CommandEntry> commands, int page ) : base( 100, 100 )
		{
			m_Commands = commands;

			int perPage = RowsPerPage;
			bool paged = commands.Count > ( MaxSegments * SegmentHeight - 8 ) / RowHeight;

			if ( !paged )
				perPage = commands.Count;

			int pageCount = paged ? ( commands.Count + perPage - 1 ) / perPage : 1;
			m_Page = Math.Max( 0, Math.Min( page, pageCount - 1 ) );

			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			int segments = paged ? MaxSegments : Segments( commands.Count );

			AddPage( 0 );

			// Scroll top, middle segments and bottom.
			AddImageTiled( 3, 5, 300, 37, 0x820 );
			AddImageTiled( 19, 41, 263, SegmentHeight, 0x821 );

			for ( int i = 1; i < segments; ++i )
				AddImageTiled( 19, 41 + SegmentHeight * i, 263, SegmentHeight, 0x822 );

			AddImageTiled( 20, 41 + SegmentHeight * segments, 273, 34, 0x823 );

			// Title on the scroll's rod, lined up with the command names.
			AddHtml( 40, 12, 200, 20, "<BASEFONT COLOR=#000000>Commands</BASEFONT>", false, false );

			int start = m_Page * perPage;
			int end = Math.Min( commands.Count, start + perPage );

			for ( int i = start; i < end; ++i )
			{
				int y = 47 + ( i - start ) * RowHeight;

				AddButton( 40, y + 2, ButtonNormal, ButtonPressed, CommandButtonBase + i, GumpButtonType.Reply, 0 );
				AddHtml( 60, y, 200, 20, String.Format( "<BASEFONT COLOR=#000000>{0}{1}</BASEFONT>", CommandSystem.Prefix, Capitalize( commands[i].Command ) ), false, false );
			}

			if ( paged )
			{
				int navY = 41 + segments * SegmentHeight - NavHeight;

				if ( m_Page > 0 )
					AddButton( 40, navY + 3, PrevNormal, PrevPressed, PrevButtonID, GumpButtonType.Reply, 0 );

				AddHtml( 110, navY, 100, 20, String.Format( "<BASEFONT COLOR=#000000>Page {0} / {1}</BASEFONT>", m_Page + 1, pageCount ), false, false );

				if ( m_Page < pageCount - 1 )
					AddButton( 245, navY + 3, NextNormal, NextPressed, NextButtonID, GumpButtonType.Reply, 0 );
			}
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile m = sender.Mobile;

			if ( m == null || info.ButtonID == 0 )
				return;

			if ( info.ButtonID == PrevButtonID )
			{
				m.PlaySound( PageSound );
				m.SendGump( new CommandListGump( m_Commands, m_Page - 1 ) );
				return;
			}

			if ( info.ButtonID == NextButtonID )
			{
				m.PlaySound( PageSound );
				m.SendGump( new CommandListGump( m_Commands, m_Page + 1 ) );
				return;
			}

			int index = info.ButtonID - CommandButtonBase;

			// Keep the list open on the same page and show the info scroll beside it.
			m.SendGump( new CommandListGump( m_Commands, m_Page ) );

			if ( index >= 0 && index < m_Commands.Count )
			{
				m.CloseGump( typeof( CommandInfoGump ) );
				m.SendGump( new CommandInfoGump( m_Commands[index] ) );
			}
		}
	}

	/// <summary>
	/// Fizzle: the small parchment scroll that opens beside the command list,
	/// showing a command's usage and what it does (from its [Usage] / [Description]).
	/// </summary>
	public class CommandInfoGump : Gump
	{
		private const int SegmentHeight = 70;
		private const int Segments = 2;

		/// <summary>Text for commands whose handler has no [Description].</summary>
		private static readonly Dictionary<string, string> m_Fallback = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase )
		{
			{ "WhatIsIt", "Target an item to see its name and what it is." },
		};

		public CommandInfoGump( CommandEntry entry ) : base( 410, 100 )
		{
			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			string name = CommandSystem.Prefix + CommandListGump.Capitalize( entry.Command );
			string usage = null, description = null;

			MethodInfo method = entry.Handler.Method;

			object[] attrs = method.GetCustomAttributes( typeof( UsageAttribute ), false );

			if ( attrs.Length > 0 )
				usage = ( (UsageAttribute)attrs[0] ).Usage;

			attrs = method.GetCustomAttributes( typeof( DescriptionAttribute ), false );

			if ( attrs.Length > 0 )
				description = ( (DescriptionAttribute)attrs[0] ).Description;

			if ( String.IsNullOrEmpty( description ) && !m_Fallback.TryGetValue( entry.Command, out description ) )
				description = "No description yet.";

			string text = String.Empty;

			if ( !String.IsNullOrEmpty( usage ) )
				text += String.Format( "Usage: {0}{1}<BR><BR>", CommandSystem.Prefix, Utility.FixHtml( CommandListGump.Capitalize( usage ) ) );

			text += Utility.FixHtml( description );

			AddPage( 0 );

			AddImageTiled( 3, 5, 300, 37, 0x820 );
			AddImageTiled( 19, 41, 263, SegmentHeight, 0x821 );

			for ( int i = 1; i < Segments; ++i )
				AddImageTiled( 19, 41 + SegmentHeight * i, 263, SegmentHeight, 0x822 );

			AddImageTiled( 20, 41 + SegmentHeight * Segments, 273, 34, 0x823 );

			AddHtml( 40, 12, 220, 20, String.Format( "<BASEFONT COLOR=#000000>{0}</BASEFONT>", name ), false, false );
			AddHtml( 40, 45, 225, Segments * SegmentHeight - 8, String.Format( "<BASEFONT COLOR=#000000>{0}</BASEFONT>", text ), false, true );
		}
	}
}
