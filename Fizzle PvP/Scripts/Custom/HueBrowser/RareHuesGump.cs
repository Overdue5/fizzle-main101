using System;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Network;

namespace Server.Custom.HueBrowser
{
	/// <summary>
	/// A browsable chart of every hue in the shard, a hundred at a time, each one
	/// painted onto a robe so you can see what it actually looks like on cloth
	/// rather than as a swatch.
	///
	/// Clicking a robe reports its number in the journal, tinted with the hue
	/// itself.
	/// </summary>
	public class RareHuesGump : Gump
	{
		public static int MinHue = 1;
		public static int MaxHue = 3000;

		public const int PerPage = 100;
		public const int Columns = 12;

		public const int DefaultItemID = 0x1F03; // robe

		private const int CellWidth = 48;
		private const int CellHeight = 56;
		private const int GridX = 16;
		private const int GridY = 60;

		/* buttontileart draws the graphic at (x + offset), and that offset has to
		 * absorb the transparent margin baked into the art. The robe's pixels start
		 * 7 across in its own bitmap, so it is pulled back by that much to sit in
		 * the middle of its button.
		 */
		private const int ArtOffsetX = -6;
		private const int ArtOffsetY = -2;

		private const int ButtonHueBase = 10000;

		private int m_Page;
		private int m_ItemID;

		public static void Initialize()
		{
			CommandSystem.Register( "RareHues", AccessLevel.GameMaster, new CommandEventHandler( RareHues_OnCommand ) );
			CommandSystem.Register( "HueChart", AccessLevel.GameMaster, new CommandEventHandler( RareHues_OnCommand ) );
		}

		[Usage( "RareHues" )]
		[Description( "Opens a chart of every hue, shown on a robe, a hundred per page." )]
		public static void RareHues_OnCommand( CommandEventArgs e )
		{
			int page = 0;

			if ( e.Length == 1 )
				page = PageOfHue( e.GetInt32( 0 ) ); // [rarehues 1150 opens the page holding that hue

			Resend( e.Mobile, page, DefaultItemID );
		}

		public static int TotalHues
		{
			get { return ( MaxHue - MinHue ) + 1; }
		}

		public static int PageCount
		{
			get { return ( TotalHues + PerPage - 1 ) / PerPage; }
		}

		public static int PageOfHue( int hue )
		{
			if ( hue < MinHue )
				return 0;

			return ( hue - MinHue ) / PerPage;
		}

		public static void Resend( Mobile from, int page, int itemID )
		{
			from.CloseGump( typeof( RareHuesGump ) );
			from.SendGump( new RareHuesGump( page, itemID ) );
		}

		public RareHuesGump( int page, int itemID ) : base( 20, 20 )
		{
			if ( page >= PageCount )
				page = PageCount - 1;

			if ( page < 0 )
				page = 0;

			if ( itemID <= 0 || itemID > TileData.MaxItemValue )
				itemID = DefaultItemID;

			m_Page = page;
			m_ItemID = itemID;

			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			AddPage( 0 );

			AddBackground( 0, 0, 620, 632, 9270 );
			AddAlphaRegion( 10, 10, 600, 612 );

			int first = MinHue + ( m_Page * PerPage );
			int last = Math.Min( MaxHue, first + PerPage - 1 );

			AddLabel( 20, 16, 1153, "Hue Chart" );
			AddLabel( 120, 16, 1152, String.Format( "{0} - {1}   of {2}", first, last, MaxHue ) );
			AddLabel( 400, 16, 1152, String.Format( "Page {0} of {1}", m_Page + 1, PageCount ) );

			AddLabel( 20, 36, 1152, "Click a robe to read its hue number out in that colour." );

			AddImageTiled( 16, 54, 588, 1, 2624 );

			for ( int i = 0; first + i <= last; ++i )
			{
				int hue = first + i;

				int x = GridX + ( ( i % Columns ) * CellWidth );
				int y = GridY + ( ( i / Columns ) * CellHeight );

				AddImageTiledButton( x, y, 0x918, 0x919, ButtonHueBase + hue, GumpButtonType.Reply, 0,
					m_ItemID, hue, ArtOffsetX, ArtOffsetY );

				AddLabelCropped( x, y + 40, CellWidth - 2, 16, 1152, hue.ToString() );
			}

			AddImageTiled( 16, 568, 588, 1, 2624 );

			// Footer
			AddButton( 20, 580, 4014, 4016, 1, GumpButtonType.Reply, 0 );
			AddLabel( 54, 580, 1153, "Prev" );

			AddButton( 110, 580, 4005, 4007, 2, GumpButtonType.Reply, 0 );
			AddLabel( 144, 580, 1153, "Next" );

			AddButton( 200, 580, 4011, 4013, 3, GumpButtonType.Reply, 0 );
			AddLabel( 234, 580, 1153, "First" );

			AddButton( 285, 580, 4011, 4013, 4, GumpButtonType.Reply, 0 );
			AddLabel( 319, 580, 1153, "Last" );

			AddLabel( 372, 580, 1152, "Hue" );
			AddBackground( 402, 578, 60, 24, 9350 );
			AddTextEntry( 406, 580, 52, 20, 1152, 0, "" );

			AddLabel( 470, 580, 1152, "Item" );
			AddBackground( 504, 578, 60, 24, 9350 );
			AddTextEntry( 508, 580, 52, 20, 1152, 1, String.Format( "0x{0:X}", m_ItemID ) );

			AddButton( 574, 580, 4005, 4007, 5, GumpButtonType.Reply, 0 );
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
			Mobile from = state.Mobile;

			if ( from == null || from.AccessLevel < AccessLevel.GameMaster )
				return;

			int id = info.ButtonID;

			if ( id == 0 )
				return;

			if ( id >= ButtonHueBase )
			{
				int hue = id - ButtonHueBase;

				// Said in the hue itself, so the journal shows the colour as well as the number.
				from.SendMessage( hue, "Hue {0}  (0x{0:X})", hue );

				Resend( from, m_Page, m_ItemID );
				return;
			}

			switch ( id )
			{
				case 1: Resend( from, m_Page - 1, m_ItemID ); return;
				case 2: Resend( from, m_Page + 1, m_ItemID ); return;
				case 3: Resend( from, 0, m_ItemID ); return;
				case 4: Resend( from, PageCount - 1, m_ItemID ); return;
				case 5:
				{
					int page = m_Page;
					int itemID = m_ItemID;

					TextRelay itemEntry = info.GetTextEntry( 1 );

					if ( itemEntry != null && itemEntry.Text != null && itemEntry.Text.Trim().Length > 0 )
					{
						try
						{
							int parsed = Utility.ToInt32( itemEntry.Text.Trim() );

							if ( parsed > 0 && parsed <= TileData.MaxItemValue )
								itemID = parsed;
							else
								from.SendMessage( "That is not an item graphic." );
						}
						catch
						{
							from.SendMessage( "Could not read that item graphic." );
						}
					}

					TextRelay hueEntry = info.GetTextEntry( 0 );

					if ( hueEntry != null && hueEntry.Text != null && hueEntry.Text.Trim().Length > 0 )
					{
						try
						{
							int hue = Utility.ToInt32( hueEntry.Text.Trim() );

							if ( hue >= MinHue && hue <= MaxHue )
								page = PageOfHue( hue );
							else
								from.SendMessage( "Hues run from {0} to {1}.", MinHue, MaxHue );
						}
						catch
						{
							from.SendMessage( "Could not read that hue." );
						}
					}

					Resend( from, page, itemID );
					return;
				}
			}

			Resend( from, m_Page, m_ItemID );
		}
	}
}
