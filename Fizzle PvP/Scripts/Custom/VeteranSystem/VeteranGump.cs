using System;
using Server;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.VeteranSystem
{
	/// <summary>
	/// Shows the player's playtime rank, a progress bar to the next rank and the
	/// whole ladder. Opened with [veteran, [rank or [playtime.
	/// </summary>
	public class VeteranGump : Gump
	{
		private const int Width = 360;
		private const int RowHeight = 22;

		private const int BarWidth = 300;
		private const int BarHeight = 14;

		public VeteranGump( PlayerMobile pm ) : base( 120, 80 )
		{
			VeteranRankInfo cur = VeteranSystem.GetRank( pm );
			VeteranRankInfo next = VeteranSystem.GetNextRank( pm );
			TimeSpan played = VeteranSystem.GetPlayTime( pm );
			double progress = VeteranSystem.GetProgress( pm );

			int ranks = VeteranSystem.Ranks.Length;
			int height = 225 + ranks * RowHeight;

			AddPage( 0 );

			AddBackground( 0, 0, Width, height, 9270 );
			AddAlphaRegion( 12, 12, Width - 24, height - 24 );

			AddHtml( 0, 20, Width, 20, Center( Color( "Veteran System", "#FFD700" ) ), false, false );

			AddLabel( 30, 50, 0x481, "Character:" );
			AddLabel( 130, 50, 0x3B2, pm.Name ?? "" );

			AddLabel( 30, 72, 0x481, "Rank:" );
			AddLabel( 130, 72, cur.Hue, String.Format( "[{0}]", cur.Title ) );

			AddLabel( 30, 94, 0x481, "Playtime:" );
			AddLabel( 130, 94, 0x3B2, VeteranSystem.FormatTime( played ) );

			// Progress bar
			int barX = ( Width - BarWidth ) / 2;
			int barY = 126;

			AddImageTiled( barX - 1, barY - 1, BarWidth + 2, BarHeight + 2, 2624 ); // dark frame
			AddImageTiled( barX, barY, BarWidth, BarHeight, 3004 );                 // empty

			int fill = (int)( BarWidth * progress );

			if ( fill > 0 )
				AddImageTiled( barX, barY, fill, BarHeight, 9354 );                 // filled

			string status;

			if ( next == null )
				status = "You have reached the highest rank!";
			else
				status = String.Format( "{0:0}% to {1} - {2} left", progress * 100.0, next.Title, VeteranSystem.FormatTime( next.Required - played ) );

			AddHtml( 0, barY + BarHeight + 6, Width, 20, Center( Color( status, "#FFFFFF" ) ), false, false );

			// The ladder
			int y = 180;

			AddLabel( 40, y, 0x481, "Rank" );
			AddLabel( 240, y, 0x481, "Playtime" );
			y += RowHeight + 2;

			for ( int i = 0; i < ranks; ++i )
			{
				VeteranRankInfo info = VeteranSystem.Ranks[i];
				bool reached = played >= info.Required;
				bool current = info.Rank == cur.Rank;

				if ( current )
					AddImageTiled( 26, y - 2, Width - 52, RowHeight, 2624 );

				AddImage( 30, y + 3, reached ? 0x939 : 0x938 ); // small gem: lit when reached
				AddLabel( 50, y, reached ? info.Hue : 0x3E9, info.Title );
				AddLabel( 240, y, reached ? 0x3B2 : 0x3E9, info.Required == TimeSpan.Zero ? "Start" : String.Format( "{0} hours", (int)info.Required.TotalHours ) );

				y += RowHeight;
			}

		}

		private static string Center( string text )
		{
			return String.Format( "<CENTER>{0}</CENTER>", text );
		}

		private static string Color( string text, string color )
		{
			return String.Format( "<BASEFONT COLOR={0}>{1}</BASEFONT>", color, text );
		}
	}
}
