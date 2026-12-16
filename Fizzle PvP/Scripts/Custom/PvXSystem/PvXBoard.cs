// =====================================================================
//  PvX leaderboard
//  [add pvxboard -- a bulletin board. Double-click it to see the PvP
//  and PvM rankings (kills, deaths, K/D, kill streaks), 15 per page with
//  a name search,
//  and your own rank. Numbers come
//  from PvXStats.cs.
// =====================================================================

using System;
using System.Collections.Generic;
using Server;
using Server.Gumps;
using Server.Items;
using Server.Network;

namespace Server.Custom.PvX
{
	[Flipable( 0x1E5E, 0x1E5F )]
	public class PvXBoard : Item
	{
		public const int BoardHue = 1458;

		[Constructable]
		public PvXBoard() : base( 0x1E5E )
		{
			Name = "PvP & PvM Leaderboard";
			Hue = BoardHue;
			Movable = false;
		}

		public PvXBoard( Serial serial ) : base( serial )
		{
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from.AccessLevel == AccessLevel.Player && !from.InRange( GetWorldLocation(), 3 ) )
			{
				from.SendLocalizedMessage( 500446 ); // That is too far away.
				return;
			}

			from.CloseGump( typeof( PvXBoardGump ) );
			from.SendGump( new PvXBoardGump( from, PvXBoardGump.Board.PvP ) );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 1 ); // version 1: boards placed before it get the new hue
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			if ( version < 1 )
				Hue = BoardHue;
		}
	}

	public class PvXBoardGump : Gump
	{
		public enum Board { PvP, PvM }

		private const int Width = 500;
		private const int PerPage = 15;	// players per page
		private const int Row = 22;

		/* Layout, travel stone style: one themed page, then three framed boxes
		 * of the same art -- tabs and search, the list, and the page arrows with
		 * your own rank. */
		private const int BoxX = 20;
		private const int BoxW = Width - 40;
		private const int Margin = BoxX + 14;

		// Header picture in its own small framed square on the top edge, like
		// the travel stone's globe. The page itself starts below it.
		private const int PageTop = 44;
		private const int CrestSize = 84;
		private const int HeaderSize = 60;	// rough size of the header picture, for centring

		private const int TitleY = CrestSize + 8;

		private const int TopBoxY = TitleY + 26;
		private const int TopBoxH = 78;
		private const int TabY = TopBoxY + 12;
		private const int SearchY = TopBoxY + 42;

		private const int ListBoxY = TopBoxY + TopBoxH + 6;
		private const int HeadY = ListBoxY + 12;
		private const int ListY = HeadY + 28;
		private const int ListBoxH = ( ListY - ListBoxY ) + ( PerPage * Row ) + 8;

		private const int FootBoxY = ListBoxY + ListBoxH + 6;
		private const int FootBoxH = 66;
		private const int PagerY = FootBoxY + 10;
		private const int SelfY = FootBoxY + 38;

		private const int Height = FootBoxY + FootBoxH + 18;

		// Separators run across the inside of a box.
		private const int LineX = BoxX + 10;
		private const int LineW = BoxW - 20;

		// Columns.
		private const int ColRank = Margin;
		private const int ColName = Margin + 38;
		private const int ColKills = 245;
		private const int ColDeaths = 300;
		private const int ColStreak = 365;
		private const int ColRatio = 430;

		// Art.
		private const int BackArt = 3500;	// travel stone page: light grey with ornate corners (page and every box)
		private const int LineArt = 2624;	// dark tile, same separator as the [online list
		private const int LineH = 1;		// separator thickness in pixels
		private const int TabArt = 4005;	// arrow button
		private const int TabArtOn = 4007;
		private const int TabArtSel = 4006;
		private const int PvMArt = 0xFB0;	// the PvM tab button
		private const int PvPHeaderArt = 0x15BF;	// header picture on the PvP page
		private const int PvMHeaderArt = 0x15B0;	// header picture on the PvM page
		private const int BorderArt = 0x15DF;	// tiled round the edge of the page
		private const int BorderSize = 6;	// border thickness in pixels
		private const int PrevArt = 4014;
		private const int PrevArtOn = 4016;
		private const int CloseArt = 4017;
		private const int CloseArtOn = 4019;
		private const int ButtonW = 30;		// 4005 / 4014 / 4017 are about 30 px wide

		/* Label hues: the client shows a label one hue higher than the number. */
		private const int HueText = 1152;	// white
		private const int HueGrey = 0x3B1;	// grey
		private const int HueYellow = 52;	// top 3, title, selected tab
		private const int HueSelf = 67;		// your own row, green

		private const int ButtonPvP = 1;
		private const int ButtonPvM = 2;
		private const int ButtonPrev = 3;
		private const int ButtonNext = 4;
		private const int ButtonSearch = 5;
		private const int ButtonClear = 6;

		private const int SearchEntry = 0;
		private const int SearchMax = 16;

		private Board m_Board;
		private int m_Page;
		private string m_Search;

		public PvXBoardGump( Mobile viewer, Board board ) : this( viewer, board, 0, "" )
		{
		}

		public PvXBoardGump( Mobile viewer, Board board, int page, string search ) : base( 80, 60 )
		{
			m_Board = board;
			m_Search = ( search ?? "" ).Trim();

			// Everyone with numbers on this board, best first. A player's rank
			// is their place in this full list, searched or not.
			List<KeyValuePair<Mobile, PvXEntry>> ranked = PvXStats.GetAll();

			ranked.RemoveAll( delegate( KeyValuePair<Mobile, PvXEntry> kv )
			{
				int k, d;
				GetCounts( kv.Value, board, out k, out d );
				return k == 0 && d == 0;
			} );

			if ( board == Board.PvP )
				ranked.Sort( ComparePvP );
			else
				ranked.Sort( ComparePvM );

			// Rows shown: all of them, or just the names matching the search.
			List<int> shown = new List<int>();

			for ( int i = 0; i < ranked.Count; ++i )
			{
				string name = ranked[i].Key.Name ?? "";

				if ( m_Search.Length == 0 || name.IndexOf( m_Search, StringComparison.OrdinalIgnoreCase ) >= 0 )
					shown.Add( i );
			}

			int pages = Math.Max( 1, ( shown.Count + PerPage - 1 ) / PerPage );

			if ( page < 0 )
				page = 0;
			else if ( page >= pages )
				page = pages - 1;

			m_Page = page;

			AddPage( 0 );

			// The page with its border, the header square, then the three boxes.
			AddBackground( 0, PageTop, Width, Height - PageTop, BackArt );

			AddImageTiled( 0, PageTop, Width, BorderSize, BorderArt );				// top
			AddImageTiled( 0, Height - BorderSize, Width, BorderSize, BorderArt );		// bottom
			AddImageTiled( 0, PageTop, BorderSize, Height - PageTop, BorderArt );		// left
			AddImageTiled( Width - BorderSize, PageTop, BorderSize, Height - PageTop, BorderArt );	// right

			AddBackground( ( Width - CrestSize ) / 2, 0, CrestSize, CrestSize, BackArt );
			AddImage( ( Width - HeaderSize ) / 2, ( CrestSize - HeaderSize ) / 2, board == Board.PvP ? PvPHeaderArt : PvMHeaderArt );

			AddBackground( BoxX, TopBoxY, BoxW, TopBoxH, BackArt );
			AddBackground( BoxX, ListBoxY, BoxW, ListBoxH, BackArt );
			AddBackground( BoxX, FootBoxY, BoxW, FootBoxH, BackArt );

			// Title.
			Centered( TitleY, HueYellow, board == Board.PvP ? "Top PvP Players" : "Top PvM Players" );

			// Tabs: PvP on the left, PvM mirrored on the right (label, then button).
			AddButton( Margin, TabY, board == Board.PvP ? TabArtSel : TabArt, TabArtOn, ButtonPvP, GumpButtonType.Reply, 0 );
			AddLabel( Margin + ButtonW + 4, TabY + 2, board == Board.PvP ? HueYellow : HueText, "PvP" );

			int pvmButtonX = Width - Margin - ButtonW;
			AddButton( pvmButtonX, TabY, PvMArt, PvMArt, ButtonPvM, GumpButtonType.Reply, 0 );
			AddLabel( pvmButtonX - 4 - Measure( "PvM" ), TabY + 2, board == Board.PvM ? HueYellow : HueText, "PvM" );

			Line( TabY + 27 );

			// Search box.
			AddLabel( Margin, SearchY + 3, HueText, "Search:" );
			AddBackground( Margin + 60, SearchY, 186, 26, 3000 );
			AddTextEntry( Margin + 66, SearchY + 3, 174, 20, 0, SearchEntry, m_Search, SearchMax );

			AddButton( Margin + 254, SearchY + 2, TabArt, TabArtOn, ButtonSearch, GumpButtonType.Reply, 0 );
			AddLabel( Margin + 254 + ButtonW + 4, SearchY + 3, HueText, "Find" );

			if ( m_Search.Length > 0 )
			{
				AddButton( Width - Margin - ButtonW, SearchY + 2, CloseArt, CloseArtOn, ButtonClear, GumpButtonType.Reply, 0 );
				AddLabel( Width - Margin - ButtonW - 4 - Measure( "Clear" ), SearchY + 3, HueText, "Clear" );
			}

			// Column headings.
			AddLabel( ColRank, HeadY, HueGrey, "#" );
			AddLabel( ColName, HeadY, HueGrey, "Name" );
			AddLabel( ColKills, HeadY, HueGrey, "Kills" );
			AddLabel( ColDeaths, HeadY, HueGrey, "Deaths" );
			AddLabel( ColStreak, HeadY, HueGrey, "Streak" );
			AddLabel( ColRatio, HeadY, HueGrey, "K/D" );

			Line( HeadY + 22 );

			// The rows on this page.
			int start = m_Page * PerPage;
			int end = Math.Min( start + PerPage, shown.Count );

			if ( shown.Count == 0 )
			{
				if ( m_Search.Length > 0 )
					AddLabel( ColName, ListY, HueGrey, String.Format( "No players match \"{0}\".", m_Search ) );
				else
					AddLabel( ColName, ListY, HueGrey, "Nobody yet. Go get some kills!" );
			}

			for ( int i = start; i < end; ++i )
			{
				int rank = shown[i];
				Mobile m = ranked[rank].Key;

				int kills, deaths;
				GetCounts( ranked[rank].Value, board, out kills, out deaths );

				int hue = HueText;

				if ( rank < 3 )
					hue = HueYellow;
				else if ( m == viewer )
					hue = HueSelf;

				int y = ListY + ( ( i - start ) * Row );

				AddLabel( ColRank, y, hue, ( rank + 1 ).ToString() );
				AddLabelCropped( ColName, y, ColKills - ColName - 10, 20, hue, m.Name ?? "" );
				AddLabel( ColKills, y, hue, kills.ToString() );
				AddLabel( ColDeaths, y, hue, deaths.ToString() );
				int streak, best;
				GetStreaks( ranked[rank].Value, board, out streak, out best );

				AddLabel( ColStreak, y, hue, streak.ToString() );
				AddLabel( ColRatio, y, hue, Ratio( kills, deaths ) );

				// Separator under each row but the last on the page.
				if ( i < end - 1 )
					Line( y + Row - 2 );
			}

			// Pages.
			if ( m_Page > 0 )
				AddButton( Margin, PagerY, PrevArt, PrevArtOn, ButtonPrev, GumpButtonType.Reply, 0 );

			if ( m_Page < pages - 1 )
				AddButton( Width - Margin - ButtonW, PagerY, TabArt, TabArtOn, ButtonNext, GumpButtonType.Reply, 0 );

			Centered( PagerY + 2, HueGrey, String.Format( "Page {0} of {1}", m_Page + 1, pages ) );

			Line( SelfY - 5 );

			// The viewer's own line.
			int own = ranked.FindIndex( delegate( KeyValuePair<Mobile, PvXEntry> kv ) { return kv.Key == viewer; } );

			if ( own >= 0 )
			{
				int kills, deaths;
				GetCounts( ranked[own].Value, board, out kills, out deaths );

				int streak, best;
				GetStreaks( ranked[own].Value, board, out streak, out best );

				Centered( SelfY + 2, HueSelf, String.Format( "You: rank #{0} of {1}  -  {2} kills, {3} deaths, streak {4}, K/D {5}", own + 1, ranked.Count, kills, deaths, streak, Ratio( kills, deaths ) ) );
			}
			else
			{
				Centered( SelfY + 2, HueGrey, board == Board.PvP ? "You have no PvP kills or deaths yet." : "You have no PvM kills or deaths yet." );
			}
		}

		private void Line( int y )
		{
			AddImageTiled( LineX, y, LineW, LineH, LineArt );
		}

		private void Centered( int y, int hue, string text )
		{
			AddLabel( ( Width - Measure( text ) ) / 2, y, hue, text );
		}

		/// <summary>Approximate pixel width of a line in the label font.</summary>
		private static int Measure( string text )
		{
			int width = 0;

			for ( int i = 0; i < text.Length; ++i )
			{
				char c = text[i];

				if ( c == ' ' || c == 'i' || c == 'l' || c == '\'' || c == '.' || c == ',' || c == ':' || c == '!' || c == '#' || c == '/' )
					width += 4;
				else if ( c == 'm' || c == 'w' || c == 'M' || c == 'W' )
					width += 10;
				else if ( Char.IsUpper( c ) )
					width += 9;
				else
					width += 7;
			}

			return width;
		}

		private static void GetCounts( PvXEntry e, Board board, out int kills, out int deaths )
		{
			if ( board == Board.PvP )
			{
				kills = e.PvPKills;
				deaths = e.PvPDeaths;
			}
			else
			{
				kills = e.PvMKills;
				deaths = e.PvMDeaths;
			}
		}

		/// <summary>Current and best kill streak on this board.</summary>
		private static void GetStreaks( PvXEntry e, Board board, out int streak, out int best )
		{
			if ( board == Board.PvP )
			{
				streak = e.PvPStreak;
				best = e.PvPBestStreak;
			}
			else
			{
				streak = e.PvMStreak;
				best = e.PvMBestStreak;
			}
		}

		private static string Ratio( int kills, int deaths )
		{
			double ratio = ( deaths == 0 ) ? kills : (double)kills / deaths;
			return ratio.ToString( "0.00" );
		}

		/// <summary>Most kills first; ties go to fewer deaths, then name.</summary>
		private static int ComparePvP( KeyValuePair<Mobile, PvXEntry> a, KeyValuePair<Mobile, PvXEntry> b )
		{
			int c = b.Value.PvPKills.CompareTo( a.Value.PvPKills );

			if ( c == 0 )
				c = a.Value.PvPDeaths.CompareTo( b.Value.PvPDeaths );

			if ( c == 0 )
				c = String.Compare( a.Key.Name, b.Key.Name, StringComparison.OrdinalIgnoreCase );

			return c;
		}

		private static int ComparePvM( KeyValuePair<Mobile, PvXEntry> a, KeyValuePair<Mobile, PvXEntry> b )
		{
			int c = b.Value.PvMKills.CompareTo( a.Value.PvMKills );

			if ( c == 0 )
				c = a.Value.PvMDeaths.CompareTo( b.Value.PvMDeaths );

			if ( c == 0 )
				c = String.Compare( a.Key.Name, b.Key.Name, StringComparison.OrdinalIgnoreCase );

			return c;
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from == null )
				return;

			string typed = m_Search;
			TextRelay entry = info.GetTextEntry( SearchEntry );

			if ( entry != null )
				typed = entry.Text ?? "";

			switch ( info.ButtonID )
			{
				case ButtonPvP:		from.SendGump( new PvXBoardGump( from, Board.PvP, 0, m_Search ) ); break;
				case ButtonPvM:		from.SendGump( new PvXBoardGump( from, Board.PvM, 0, m_Search ) ); break;
				case ButtonPrev:	from.SendGump( new PvXBoardGump( from, m_Board, m_Page - 1, m_Search ) ); break;
				case ButtonNext:	from.SendGump( new PvXBoardGump( from, m_Board, m_Page + 1, m_Search ) ); break;
				case ButtonSearch:	from.SendGump( new PvXBoardGump( from, m_Board, 0, typed ) ); break;
				case ButtonClear:	from.SendGump( new PvXBoardGump( from, m_Board, 0, "" ) ); break;
			}
		}
	}
}
