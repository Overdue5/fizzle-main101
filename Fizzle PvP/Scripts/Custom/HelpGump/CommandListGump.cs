using System;
using System.Collections.Generic;
using System.Text;
using Server;
using Server.Commands;

namespace Server.Gumps
{
	/// <summary>
	/// Fizzle: .help for players. A parchment scroll (the same art as the
	/// paperdoll profile window) listing the commands, in black, one per line.
	/// </summary>
	public class CommandListGump : Gump
	{
		/// <summary>Height of one 0x821 / 0x822 scroll segment.</summary>
		private const int SegmentHeight = 70;

		/// <summary>The scroll never grows past this many segments; longer lists scroll.</summary>
		private const int MaxSegments = 5;

		/// <summary>Rough height of one line of HTML text.</summary>
		private const int LineHeight = 18;

		/// <summary>"online" -> "Online"; the rest of the name is left as registered.</summary>
		private static string Capitalize( string name )
		{
			if ( String.IsNullOrEmpty( name ) )
				return name;

			return Char.ToUpper( name[0] ) + name.Substring( 1 );
		}

		public CommandListGump( List<string> commands ) : base( 100, 100 )
		{
			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			int needed = commands.Count * LineHeight + 10;
			int segments = Math.Max( 1, Math.Min( MaxSegments, ( needed + SegmentHeight - 1 ) / SegmentHeight ) );

			AddPage( 0 );

			// Scroll top, middle segments and bottom.
			AddImageTiled( 3, 5, 300, 37, 0x820 );
			AddImageTiled( 19, 41, 263, SegmentHeight, 0x821 );

			for ( int i = 1; i < segments; ++i )
				AddImageTiled( 19, 41 + SegmentHeight * i, 263, SegmentHeight, 0x822 );

			AddImageTiled( 20, 41 + SegmentHeight * segments, 273, 34, 0x823 );

			// Title on the scroll's rod, lined up with the command list.
			AddHtml( 40, 12, 200, 20, "<BASEFONT COLOR=#000000>Commands</BASEFONT>", false, false );

			// Command list, black, one per line.
			StringBuilder sb = new StringBuilder();
			sb.Append( "<BASEFONT COLOR=#000000>" );

			for ( int i = 0; i < commands.Count; ++i )
			{
				if ( i > 0 )
					sb.Append( "<BR>" );

				sb.Append( CommandSystem.Prefix );
				sb.Append( Capitalize( commands[i] ) );
			}

			sb.Append( "</BASEFONT>" );

			// Scrollbar always on, so the list keeps working as commands are added.
			AddHtml( 40, 45, 225, segments * SegmentHeight - 8, sb.ToString(), false, true );
		}
	}
}
