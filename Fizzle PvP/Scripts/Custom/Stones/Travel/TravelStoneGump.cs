using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Gumps
{
	/// <summary>
	/// Destination picker for the travel stone, in the style of the classic
	/// shard list gumps: a light grey ornate page,
	/// a globe in its own small framed square on top, then three framed boxes
	/// -- the regions, the places (two columns of ten), and the purse with the
	/// page arrows.
	///
	/// Prices are drawn from the stone rather than baked in, so retuning
	/// DungeonCost on the item is reflected the next time the gump is opened.
	/// </summary>
	public class TravelStoneGump : Gump
	{
		// Art -- kept together so a piece can be swapped if it looks wrong in your client.
		private const int PageArt		= 3500;		// light grey page with ornate corners (also the inner boxes)
		private const int GemOff		= 1209;		// small blue gem button
		private const int GemOn			= 1210;
		private const int NextArt		= 4005;		// arrow button, next page
		private const int NextArtOn		= 4007;
		private const int PrevArt		= 4014;		// arrow button, previous page
		private const int PrevArtOn		= 4016;
		private const int GlobeArt		= 5608;		// the globe on top
		private const int GlobeSize		= 60;		// roughly, for centring
		private const int PinArt		= 9009;		// pin marking the open region

		/* Label hues. The client shows a label one hue higher than the number
		 * given, so these are one less than the hue you see: 55 shows as 56.
		 */
		private const int HueText	= 1152;		// shows as 1153, white
		private const int HueActive	= 55;		// shows as 56, the open region

		// Rough width of one character in the label font, for centring.
		private const int CharWidth	= 7;

		private const int Width = 420;
		private const int Height = 560;

		private const int PerColumn = 10;
		private const int PerPage = PerColumn * 2;

		// Layout
		private const int PageTop		= 44;	// main page starts below the globe's square
		private const int CrestSize		= 84;	// the square behind the globe

		private const int BoxX			= 24;	// inner boxes
		private const int BoxWidth		= Width - 48;

		private const int RegionsY		= 150;
		private const int RegionsH		= 70;

		private const int PlacesY		= 226;
		private const int PlacesH		= 268;

		private const int FooterY		= 500;
		private const int FooterH		= 42;

		private const int ColumnLeft	= BoxX + 20;
		private const int ColumnRight	= BoxX + ( BoxWidth / 2 ) + 6;
		private const int ColumnWidth	= ( BoxWidth / 2 ) - 30;
		private const int EntryRow		= 24;

		private const int ButtonClose		= 0;
		private const int ButtonSectionBase	= 10;	// 10 .. 13
		private const int ButtonPrevPage	= 20;
		private const int ButtonNextPage	= 21;
		private const int ButtonEntryBase	= 100;	// 100 + index into m_Entries

		private readonly TravelStone m_Stone;
		private readonly Mobile m_From;
		private readonly TravelSection m_Section;
		private readonly int m_Page;
		private readonly List<TravelDestination> m_Entries;

		public TravelStoneGump( TravelStone stone, Mobile from, TravelSection section, int page ) : base( 80, 30 )
		{
			m_Stone = stone;
			m_From = from;
			m_Section = section;
			m_Entries = GetEntries( section );

			int pages = PageCount;

			if ( page < 0 )
				page = 0;
			else if ( page >= pages )
				page = pages - 1;

			m_Page = page;

			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			AddPage( 0 );

			// The page.
			AddBackground( 0, PageTop, Width, Height - PageTop, PageArt );

			// The globe in its own small framed square, sitting on the top edge.
			AddBackground( ( Width - CrestSize ) / 2, 0, CrestSize, CrestSize, PageArt );
			AddImage( ( Width - GlobeSize ) / 2, ( CrestSize - GlobeSize ) / 2, GlobeArt );

			// Heading.
			// Title and the line under it: same label font and colour as the destinations.
			AddCentered( CrestSize + 10, "The Travel Stone", HueText );
			AddCentered( CrestSize + 30, "Whither shall thou journey?", HueText );

			AddSections();
			AddEntries();
			AddFooter();
		}

		private int PageCount
		{
			get
			{
				int pages = ( m_Entries.Count + PerPage - 1 ) / PerPage;

				return ( pages < 1 ? 1 : pages );
			}
		}

		private static List<TravelDestination> GetEntries( TravelSection section )
		{
			List<TravelDestination> list = new List<TravelDestination>();

			TravelDestination[] all = TravelStone.Destinations;

			for ( int i = 0; i < all.Length; ++i )
			{
				if ( all[i].Section == section )
					list.Add( all[i] );
			}

			return list;
		}

		// The four regions in their own box, two to a row. The open one is hue 56.
		private void AddSections()
		{
			AddBackground( BoxX, RegionsY, BoxWidth, RegionsH, PageArt );

			Array sections = Enum.GetValues( typeof( TravelSection ) );

			for ( int i = 0; i < sections.Length; ++i )
			{
				TravelSection section = (TravelSection)sections.GetValue( i );

				int x = ( i % 2 == 0 ) ? ColumnLeft : ColumnRight;
				int y = RegionsY + 14 + ( ( i / 2 ) * 22 );

				bool active = ( section == m_Section );

				// The open region gets the pin instead of a gem (still a button, so a click just refreshes).
				if ( active )
					AddButton( x, y, PinArt, PinArt, ButtonSectionBase + i, GumpButtonType.Reply, 0 );
				else
					AddButton( x, y + 2, GemOff, GemOn, ButtonSectionBase + i, GumpButtonType.Reply, 0 );

				AddLabel( x + 22, y, active ? HueActive : HueText, TravelStone.SectionName( section ) );
			}
		}

		// The places in their own box: two columns, ten down each, fare after the name.
		private void AddEntries()
		{
			AddBackground( BoxX, PlacesY, BoxWidth, PlacesH, PageArt );

			int top = PlacesY + 16;

			if ( m_Entries.Count == 0 )
			{
				AddCentered( top, "No roads lead from here.", HueText );
				return;
			}

			int start = m_Page * PerPage;
			int end = Math.Min( start + PerPage, m_Entries.Count );

			for ( int i = start; i < end; ++i )
			{
				TravelDestination destination = m_Entries[i];

				int slot = i - start;
				int x = ( slot < PerColumn ) ? ColumnLeft : ColumnRight;
				int y = top + ( ( slot % PerColumn ) * EntryRow );

				int cost = m_Stone.GetCost( destination );
				string fare = ( cost > 0 ? cost.ToString( "N0" ) : "free" );

				AddButton( x, y + 2, GemOff, GemOn, ButtonEntryBase + i, GumpButtonType.Reply, 0 );
				AddLabelCropped( x + 22, y, ColumnWidth - 60, 20, HueText, destination.Name );
				AddLabel( x + ColumnWidth - ( fare.Length * CharWidth ), y, HueText, fare );
			}
		}

		// The purse in its own box, with the page arrows at its ends.
		private void AddFooter()
		{
			AddBackground( BoxX, FooterY, BoxWidth, FooterH, PageArt );

			int pages = PageCount;

			if ( m_Page > 0 )
				AddButton( BoxX + 12, FooterY + 10, PrevArt, PrevArtOn, ButtonPrevPage, GumpButtonType.Reply, 0 );

			if ( m_Page < pages - 1 )
				AddButton( BoxX + BoxWidth - 46, FooterY + 10, NextArt, NextArtOn, ButtonNextPage, GumpButtonType.Reply, 0 );

			AddCentered( FooterY + 11, String.Concat( "Thy purse: ", TravelStone.GetAvailableGold( m_From ).ToString( "N0" ), " gp" ), HueText );
		}

		/* ---------------------------------------------------------------
		 * Hue -> HTML colour, read from the client's hues.mul so gump text
		 * can match an item's in-game hue. Each hue holds 32 shades; Shade
		 * picks the one used for text (higher = brighter).
		 * --------------------------------------------------------------- */
		private const int Shade = 20;

		private static Dictionary<int, string> m_HueCache = new Dictionary<int, string>();

		private static string HueToHtml( int hue, string fallback )
		{
			hue &= 0x3FFF;

			if ( hue <= 0 )
				return fallback;

			string html;

			if ( m_HueCache.TryGetValue( hue, out html ) )
				return ( html != null ? html : fallback );

			html = null;

			try
			{
				string path = Core.FindDataFile( "hues.mul" );

				if ( path != null && File.Exists( path ) )
				{
					// 8 hues per block: 4-byte header, then 8 x 88-byte entries (32 shades first).
					int index = hue - 1;
					long offset = ( (long)( index / 8 ) * 708 ) + 4 + ( ( index % 8 ) * 88 ) + ( Shade * 2 );

					using ( FileStream fs = new FileStream( path, FileMode.Open, FileAccess.Read, FileShare.Read ) )
					{
						if ( offset + 2 <= fs.Length )
						{
							BinaryReader reader = new BinaryReader( fs );
							fs.Seek( offset, SeekOrigin.Begin );

							int c = reader.ReadUInt16();

							int r = ( ( c >> 10 ) & 0x1F ) * 255 / 31;
							int g = ( ( c >> 5 ) & 0x1F ) * 255 / 31;
							int b = ( c & 0x1F ) * 255 / 31;

							html = String.Format( "#{0:X2}{1:X2}{2:X2}", r, g, b );
						}
					}
				}
			}
			catch
			{
				html = null;
			}

			m_HueCache[hue] = html;

			return ( html != null ? html : fallback );
		}

		// Labels can't centre themselves, so measure the text roughly by letter.
		private void AddCentered( int y, string text, int hue )
		{
			AddLabel( ( Width - MeasureLabel( text ) ) / 2, y, hue, text );
		}

		/// <summary>Approximate pixel width of a line in the label font.</summary>
		private static int MeasureLabel( string text )
		{
			int width = 0;

			for ( int i = 0; i < text.Length; ++i )
			{
				char c = text[i];

				if ( c == ' ' || c == 'i' || c == 'l' || c == '\'' || c == '.' || c == ',' || c == ':' || c == '!' )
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

		public override void OnResponse( NetState state, RelayInfo info )
		{
			if ( state == null || m_Stone == null || m_Stone.Deleted )
				return;

			Mobile from = state.Mobile;

			if ( from == null || from.Deleted || from != m_From )
				return;

			int button = info.ButtonID;

			if ( button == ButtonClose )
			{
				from.PlaySound( TravelStone.CloseSound ); // Fizzle: book closing
				return;
			}

			// Everything below needs the traveller still standing at the stone.
			if ( !from.InRange( m_Stone.GetWorldLocation(), m_Stone.UseRange ) || !from.InLOS( m_Stone ) )
			{
				from.LocalOverheadMessage( Server.Network.MessageType.Regular, 0x3B2, 1019045 ); // I can't reach that.
				return;
			}

			if ( button >= ButtonSectionBase && button < ButtonSectionBase + 4 )
			{
				from.PlaySound( TravelStone.ClickSound );

				Resend( from, (TravelSection)( button - ButtonSectionBase ), 0 );
				return;
			}

			if ( button == ButtonPrevPage )
			{
				from.PlaySound( TravelStone.PageSound );
				Resend( from, m_Section, m_Page - 1 );
				return;
			}

			if ( button == ButtonNextPage )
			{
				from.PlaySound( TravelStone.PageSound );
				Resend( from, m_Section, m_Page + 1 );
				return;
			}

			int index = button - ButtonEntryBase;

			if ( index >= 0 && index < m_Entries.Count )
				m_Stone.BeginTravel( from, m_Entries[index] );
		}

		private void Resend( Mobile from, TravelSection section, int page )
		{
			from.CloseGump( typeof( TravelStoneGump ) );
			from.SendGump( new TravelStoneGump( m_Stone, from, section, page ) );
		}
	}
}
