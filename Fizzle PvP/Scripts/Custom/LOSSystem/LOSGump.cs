using System;
using System.Collections.Generic;
using Server;
using Server.Gumps;
using Server.Network;
using Server.Prompts;
using Server.Targeting;

namespace Server.Custom.LOS
{
	/// <summary>
	/// The main manager: the list of graphics that block sight.
	///
	/// An entry is a graphic, not a spot. Add a counter here and every counter in
	/// the world with that ItemID blocks sight -- statics baked into the map and
	/// items placed on top of it, on every facet -- while keeping its real tile
	/// height, so nothing about walking or placement changes.
	/// </summary>
	public class LOSGump : Gump
	{
		private const int EntriesPerPage = 12;
		private const int RowHeight = 30;
		private const int RowTop = 90;

		// Preview panel. Half of all item art is taller than 47 pixels and a quarter
		// is taller than 94, so art will never fit a list row -- it gets its own
		// panel instead, big enough for all but the largest graphics.
		private const int PanelX = 626;
		private const int PanelY = 82;
		private const int PanelWidth = 214;
		private const int PanelHeight = 330;

		private int m_Page;
		private int m_Selected;
		private List<LOSTileEntry> m_List;

		public LOSGump( Mobile from ) : this( from, 0, -1 )
		{
		}

		public LOSGump( Mobile from, int page ) : this( from, page, -1 )
		{
		}

		public LOSGump( Mobile from, int page, int selected ) : base( 20, 20 )
		{
			m_List = new List<LOSTileEntry>( LOSTiles.Entries );

			int pages = Pages;

			if ( page >= pages )
				page = pages - 1;

			if ( page < 0 )
				page = 0;

			m_Page = page;

			int start = m_Page * EntriesPerPage;

			// Preview whatever was clicked; failing that, the top of the page, so
			// there is always something in the panel.
			if ( selected < start || selected >= start + EntriesPerPage || selected >= m_List.Count )
				selected = ( start < m_List.Count ) ? start : -1;

			m_Selected = selected;

			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			AddPage( 0 );

			AddBackground( 0, 0, 860, 520, 9270 );
			AddAlphaRegion( 10, 10, 840, 500 );

			AddLabel( 20, 16, 1153, "Line of Sight -- Blocked Graphics" );
			AddLabel( 630, 16, LOSConfig.Enabled ? 68 : 33, LOSConfig.Enabled ? "SYSTEM: ON" : "SYSTEM: OFF" );
			AddButton( 745, 16, LOSConfig.Enabled ? 4017 : 4023, LOSConfig.Enabled ? 4019 : 4025, 5, GumpButtonType.Reply, 0 );
			AddLabel( 780, 16, 1153, "Toggle" );

			AddLabel( 20, 36, 1152, String.Format( "{0} graphic{1} listed. Every static and item using a listed graphic blocks sight, world wide.",
				m_List.Count, m_List.Count == 1 ? "" : "s" ) );

			// Column headers
			AddLabel( 22, 62, 1152, "#" );
			AddLabel( 52, 62, 1152, "ItemID" );
			AddLabel( 130, 62, 1152, "Tile name" );
			AddLabel( 290, 62, 1152, "Real" );
			AddLabel( 335, 62, 1152, "Sight" );
			AddLabel( 385, 62, 1152, "Stat" );
			AddLabel( 430, 62, 1152, "Item" );
			AddLabel( 470, 62, 1152, "On" );
			AddLabel( 505, 62, 1152, "Show" );
			AddLabel( 555, 62, 1152, "Edit" );
			AddLabel( 595, 62, 1152, "Del" );

			AddImageTiled( 20, 82, 596, 1, 2624 );

			int y = RowTop;

			for ( int i = start; i < m_List.Count && i < start + EntriesPerPage; ++i )
			{
				LOSTileEntry e = m_List[i];

				if ( e == null )
					continue;

				bool sel = ( i == m_Selected );
				int hue = e.Active ? ( sel ? 1153 : 1152 ) : 33;

				if ( sel )
					AddImageTiled( 20, y - 3, 596, RowHeight - 2, 2624 );

				AddLabel( 22, y, hue, i.ToString() );

				// The ID doubles as the preview button for that graphic.
				AddButton( 50, y + 2, 2103, 2104, 700000 + i, GumpButtonType.Reply, 0 );
				AddLabel( 64, y, hue, String.Format( "0x{0:X4}", e.ItemID ) );

				AddLabelCropped( 130, y, 155, 20, hue, e.TileName );
				AddLabel( 290, y, hue, e.RealHeight.ToString() );
				AddLabel( 340, y, hue, e.BlockHeight.ToString() );

				// Statics / items / active toggles
				AddButton( 385, y, e.IncludeStatics ? 4006 : 4002, e.IncludeStatics ? 4008 : 4004, 200000 + i, GumpButtonType.Reply, 0 );
				AddButton( 428, y, e.IncludeItems ? 4006 : 4002, e.IncludeItems ? 4008 : 4004, 300000 + i, GumpButtonType.Reply, 0 );
				AddButton( 468, y, e.Active ? 4006 : 4002, e.Active ? 4008 : 4004, 100000 + i, GumpButtonType.Reply, 0 );

				AddButton( 510, y, 4029, 4031, 400000 + i, GumpButtonType.Reply, 0 );
				AddButton( 556, y, 4005, 4007, 500000 + i, GumpButtonType.Reply, 0 );
				AddButton( 597, y, 4017, 4019, 600000 + i, GumpButtonType.Reply, 0 );

				y += RowHeight;
			}

			AddPreviewPanel();

			const int FooterY = 458;

			AddImageTiled( 20, FooterY - 12, 820, 1, 2624 );

			AddButton( 22, FooterY, 4005, 4007, 1, GumpButtonType.Reply, 0 );
			AddLabel( 56, FooterY, 1153, "Add by target" );

			AddButton( 165, FooterY, 4005, 4007, 2, GumpButtonType.Reply, 0 );
			AddLabel( 199, FooterY, 1153, "Add by ID" );

			AddButton( 290, FooterY, 4005, 4007, 3, GumpButtonType.Reply, 0 );
			AddLabel( 324, FooterY, 1153, "Add by name" );

			AddButton( 430, FooterY, 4011, 4013, 4, GumpButtonType.Reply, 0 );
			AddLabel( 464, FooterY, 1153, "Refresh" );

			// Fizzle: put the list back to the Sphere 0.55i default set.
			AddButton( 560, FooterY, 4020, 4022, 9, GumpButtonType.Reply, 0 );
			AddLabel( 594, FooterY, 1153, "Default" );

			AddButton( 22, FooterY + 26, 4011, 4013, 8, GumpButtonType.Reply, 0 );
			AddLabel( 56, FooterY + 26, 1153, "Tile markers (single spots)" );

			AddLabel( 430, FooterY + 26, 1152, String.Format( "Page {0} of {1}", m_Page + 1, Math.Max( 1, Pages ) ) );

			if ( m_Page > 0 )
			{
				AddButton( 560, FooterY + 26, 4014, 4016, 6, GumpButtonType.Reply, 0 );
				AddLabel( 594, FooterY + 26, 1153, "Prev" );
			}

			if ( m_Page < Pages - 1 )
			{
				AddButton( 660, FooterY + 26, 4005, 4007, 7, GumpButtonType.Reply, 0 );
				AddLabel( 694, FooterY + 26, 1153, "Next" );
			}
		}

		/// <summary>
		/// The art of the highlighted entry, drawn at full size in its own panel
		/// where nothing can collide with it.
		/// </summary>
		private void AddPreviewPanel()
		{
			AddBackground( PanelX, PanelY, PanelWidth, PanelHeight, 3500 );

			LOSTileEntry entry = ( m_Selected >= 0 && m_Selected < m_List.Count ) ? m_List[m_Selected] : null;

			if ( entry == null )
			{
				AddLabel( PanelX + 20, PanelY + 20, 1152, "Nothing listed yet." );
				return;
			}

			AddTileArt( this, PanelX + 12, PanelY + 12, PanelWidth - 24, PanelHeight - 70, entry.ItemID, 1152 );

			AddLabel( PanelX + 14, PanelY + PanelHeight - 48, 1153, String.Format( "0x{0:X4}", entry.ItemID ) );
			AddLabelCropped( PanelX + 14, PanelY + PanelHeight - 28, PanelWidth - 28, 20, 1152, entry.TileName );
		}

		/// <summary>
		/// Draws a graphic centred in a box, or says so when the art is bigger than
		/// the space it was given -- a tree or a castle wall drawn at full size would
		/// otherwise cover half the screen.
		/// </summary>
		public static void AddTileArt( Gump gump, int x, int y, int cellWidth, int cellHeight, int itemID, int labelHue )
		{
			if ( itemID > 0 && itemID < ItemBounds.Table.Length )
			{
				Rectangle2D bounds = ItemBounds.Table[itemID];

				if ( bounds.Width > 0 && bounds.Height > 0 )
				{
					if ( bounds.Width <= cellWidth && bounds.Height <= cellHeight )
					{
						/* AddItem positions the art's bitmap origin, not the visible
						 * pixels, so the tight bounds have to be backed out of the
						 * position for the graphic to actually sit where it looks
						 * like it should.
						 */
						gump.AddItem( x - bounds.X + ( ( cellWidth - bounds.Width ) / 2 ),
							y - bounds.Y + ( ( cellHeight - bounds.Height ) / 2 ), itemID );

						return;
					}

					gump.AddLabel( x + 6, y + ( cellHeight / 2 ) - 20, labelHue, "Graphic too large" );
					gump.AddLabel( x + 6, y + ( cellHeight / 2 ), labelHue, String.Format( "to show ({0}x{1})", bounds.Width, bounds.Height ) );

					return;
				}
			}

			gump.AddLabel( x + 6, y + ( cellHeight / 2 ) - 10, labelHue, "No art" );
		}

		private int Pages
		{
			get
			{
				int count = m_List.Count;

				if ( count <= 0 )
					return 1;

				return ( count + EntriesPerPage - 1 ) / EntriesPerPage;
			}
		}

		public static void Resend( Mobile from, int page )
		{
			Resend( from, page, -1 );
		}

		/// <summary>Fizzle: the Default button's confirmation.</summary>
		private static void DefaultConfirm_Callback( Mobile from, bool okay, object state )
		{
			int page = state is int ? (int)state : 0;

			if ( from == null || from.AccessLevel < AccessLevel.GameMaster )
				return;

			if ( !okay )
			{
				Resend( from, page );
				return;
			}

			int count = LOSTiles.ResetToDefault();
			from.SendMessage( "Blocked graphics list reset to the Sphere 0.55i default: {0} graphics.", count );
			Resend( from, 0 );
		}

		public static void Resend( Mobile from, int page, int selected )
		{
			from.CloseGump( typeof( LOSGump ) );
			from.SendGump( new LOSGump( from, page, selected ) );
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
			Mobile from = state.Mobile;

			if ( from == null || from.AccessLevel < AccessLevel.GameMaster )
				return;

			int id = info.ButtonID;

			switch ( id )
			{
				case 0: return; // closed

				case 1:
				{
					from.SendMessage( "Target a static or an item. Every one of that graphic in the world will block sight." );
					from.Target = new GraphicAddTarget( m_Page );
					return;
				}
				case 2:
				{
					from.SendMessage( "Enter one or more item IDs, e.g. 0x0B4A, or a range like 0x0B4A-0x0B4F." );
					from.Prompt = new AddByIDPrompt( m_Page );
					return;
				}
				case 3:
				{
					from.SendMessage( "Enter a tiledata name, e.g. counter. Every graphic with that name is added." );
					from.Prompt = new AddByNamePrompt( m_Page );
					return;
				}
				case 4:
				{
					Resend( from, m_Page, m_Selected );
					return;
				}
				case 5:
				{
					LOSConfig.Enabled = !LOSConfig.Enabled;
					from.SendMessage( "Line of sight blocking is now {0}.", LOSConfig.Enabled ? "enabled" : "disabled" );
					Resend( from, m_Page, m_Selected );
					return;
				}
				case 6:
				{
					Resend( from, m_Page - 1 );
					return;
				}
				case 7:
				{
					Resend( from, m_Page + 1 );
					return;
				}
				case 8:
				{
					LOSMarkerGump.Resend( from, 0 );
					return;
				}
				case 9:
				{
					from.CloseGump( typeof( WarningGump ) );
					from.SendGump( new WarningGump( 1060635, 30720,
						String.Format( "Reset the blocked graphics list to the Sphere 0.55i default? Every entry now on the list ({0}) is removed, including anything you added or changed, and replaced with the default set: doors and every impassable object (walls, trees, rocks, tables, counters, chests...), chairs and benches left out.", LOSTiles.Count ),
						0xFFC000, 420, 260, new WarningGumpCallback( DefaultConfirm_Callback ), m_Page ) );
					return;
				}
			}

			int index = id % 100000;
			int action = id / 100000;

			if ( index < 0 || index >= m_List.Count )
			{
				Resend( from, m_Page, m_Selected );
				return;
			}

			LOSTileEntry entry = m_List[index];

			if ( entry == null )
			{
				Resend( from, m_Page, m_Selected );
				return;
			}

			switch ( action )
			{
				case 1:
				{
					entry.Active = !entry.Active;
					LOSTiles.Refresh();
					from.SendMessage( "0x{0:X4} ({1}) is now {2}.", entry.ItemID, entry.TileName, entry.Active ? "blocking sight" : "ignored" );
					break;
				}
				case 2:
				{
					entry.IncludeStatics = !entry.IncludeStatics;
					from.SendMessage( "Map statics with this graphic {0}.", entry.IncludeStatics ? "block sight" : "are ignored" );
					break;
				}
				case 3:
				{
					entry.IncludeItems = !entry.IncludeItems;
					from.SendMessage( "Placed items with this graphic {0}.", entry.IncludeItems ? "block sight" : "are ignored" );
					break;
				}
				case 4:
				{
					int shown = LOSTiles.Preview( from, entry, 24 );
					from.SendMessage( "Showing {0} match{1} within 24 tiles.", shown, shown == 1 ? "" : "es" );
					break;
				}
				case 5:
				{
					from.CloseGump( typeof( LOSGraphicEditGump ) );
					from.SendGump( new LOSGraphicEditGump( entry, m_Page ) );
					return;
				}
				case 6:
				{
					LOSTiles.Remove( entry );
					from.SendMessage( "0x{0:X4} removed from the list.", entry.ItemID );
					Resend( from, m_Page, -1 );
					return;
				}
				case 7: // clicked the ItemID -- show it in the preview panel
				{
					Resend( from, m_Page, index );
					return;
				}
			}

			Resend( from, m_Page, m_Selected );
		}

		#region Adding

		/// <summary>Click a static or item; its graphic joins the list.</summary>
		public class GraphicAddTarget : Target
		{
			private int m_Page;

			public GraphicAddTarget( int page ) : base( 18, true, TargetFlags.None )
			{
				m_Page = page;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				int itemID = -1;

				if ( targeted is StaticTarget )
				{
					itemID = ( (StaticTarget)targeted ).ItemID;
				}
				else if ( targeted is Item )
				{
					itemID = ( (Item)targeted ).ItemID;
				}
				else if ( targeted is LandTarget )
				{
					from.SendMessage( "That is ground, not a static. Land tiles cannot be listed -- use a tile marker instead." );
					Resend( from, m_Page );
					return;
				}
				else
				{
					from.SendMessage( "That has no graphic to add." );
					Resend( from, m_Page );
					return;
				}

				itemID &= TileData.MaxItemValue;

				LOSTileEntry entry = LOSTiles.Lookup( itemID );

				if ( entry != null )
				{
					from.SendMessage( "0x{0:X4} ({1}) is already listed.", entry.ItemID, entry.TileName );
				}
				else
				{
					entry = LOSTiles.Add( itemID, LOSConfig.DefaultBlockHeight );

					from.SendMessage( "0x{0:X4} ({1}) added. Every one in the world now blocks sight at height {2}.",
						entry.ItemID, entry.TileName, entry.BlockHeight );
				}

				from.CloseGump( typeof( LOSGraphicEditGump ) );
				from.SendGump( new LOSGraphicEditGump( entry, m_Page ) );
			}

			protected override void OnTargetCancel( Mobile from, TargetCancelType cancelType )
			{
				Resend( from, m_Page );
			}
		}

		private class AddByIDPrompt : Prompt
		{
			private int m_Page;

			public AddByIDPrompt( int page )
			{
				m_Page = page;
			}

			public override void OnResponse( Mobile from, string text )
			{
				int added = AddFromText( from, text );

				from.SendMessage( "{0} graphic{1} added.", added, added == 1 ? "" : "s" );
				Resend( from, m_Page );
			}

			public override void OnCancel( Mobile from )
			{
				Resend( from, m_Page );
			}
		}

		private class AddByNamePrompt : Prompt
		{
			private int m_Page;

			public AddByNamePrompt( int page )
			{
				m_Page = page;
			}

			public override void OnResponse( Mobile from, string text )
			{
				if ( text == null || text.Trim().Length == 0 )
				{
					Resend( from, m_Page );
					return;
				}

				int added = LOSTiles.AddByName( text, LOSConfig.DefaultBlockHeight );

				if ( added > 0 )
					from.SendMessage( "{0} graphic{1} named \"{2}\" added.", added, added == 1 ? "" : "s", text.Trim() );
				else
					from.SendMessage( "No new graphics named \"{0}\" were found.", text.Trim() );

				Resend( from, m_Page );
			}

			public override void OnCancel( Mobile from )
			{
				Resend( from, m_Page );
			}
		}

		/// <summary>
		/// Reads "0x0B4A", "2890", "0x0B4A-0x0B4F" or any comma separated mix of those.
		/// </summary>
		public static int AddFromText( Mobile from, string text )
		{
			if ( text == null )
				return 0;

			string[] parts = text.Split( new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries );
			int added = 0;

			for ( int i = 0; i < parts.Length; ++i )
			{
				string token = parts[i].Trim();

				if ( token.Length == 0 )
					continue;

				try
				{
					int dash = token.IndexOf( '-', 1 );

					if ( dash > 0 )
					{
						int lo = Utility.ToInt32( token.Substring( 0, dash ) );
						int hi = Utility.ToInt32( token.Substring( dash + 1 ) );

						added += LOSTiles.AddRange( lo, hi, LOSConfig.DefaultBlockHeight );
					}
					else
					{
						if ( LOSTiles.Add( Utility.ToInt32( token ), LOSConfig.DefaultBlockHeight ) != null )
							++added;
					}
				}
				catch
				{
					from.SendMessage( "Could not read \"{0}\".", token );
				}
			}

			return added;
		}

		#endregion
	}

	/// <summary>
	/// One graphic: sight height, what it applies to, and the shortcut for adding
	/// every other graphic sharing its name.
	/// </summary>
	public class LOSGraphicEditGump : Gump
	{
		private LOSTileEntry m_Entry;
		private int m_Page;

		public LOSGraphicEditGump( LOSTileEntry entry, int page ) : base( 80, 80 )
		{
			m_Entry = entry;
			m_Page = page;

			Closable = true;
			Disposable = true;
			Dragable = true;

			AddPage( 0 );

			AddBackground( 0, 0, 620, 400, 9270 );
			AddAlphaRegion( 10, 10, 600, 380 );

			AddLabel( 20, 16, 1153, "Edit Blocked Graphic" );

			if ( entry == null )
			{
				AddLabel( 20, 50, 33, "That entry is gone." );
				AddButton( 20, 80, 4014, 4016, 1, GumpButtonType.Reply, 0 );
				AddLabel( 54, 80, 1153, "Back to list" );
				return;
			}

			// Art gets its own panel: most graphics are far taller than a text line.
			AddBackground( 424, 26, 180, 348, 3500 );
			LOSGump.AddTileArt( this, 436, 38, 156, 324, entry.ItemID, 1152 );

			AddLabel( 20, 46, 1152, String.Format( "ItemID: 0x{0:X4}  ({0})", entry.ItemID ) );
			AddLabelCropped( 20, 66, 320, 20, 1152, String.Format( "Tile name: {0}", entry.TileName ) );
			AddLabel( 20, 86, 1152, String.Format( "Real tile height: {0}  (never changed by this system)", entry.RealHeight ) );

			// Sight height
			AddLabel( 20, 120, 1153, "Sight height" );
			AddButton( 130, 120, 4014, 4016, 3, GumpButtonType.Reply, 0 ); // -5
			AddButton( 165, 120, 4017, 4019, 4, GumpButtonType.Reply, 0 ); // -1
			AddLabel( 205, 120, 1152, entry.BlockHeight.ToString() );
			AddButton( 245, 120, 4005, 4007, 5, GumpButtonType.Reply, 0 ); // +1
			AddButton( 280, 120, 4011, 4013, 6, GumpButtonType.Reply, 0 ); // +5
			AddLabel( 320, 120, 1152, "(wall ~20)" );

			// Toggles
			AddLabel( 20, 154, 1153, "Active" );
			AddButton( 130, 154, entry.Active ? 4006 : 4002, entry.Active ? 4008 : 4004, 7, GumpButtonType.Reply, 0 );
			AddLabel( 170, 154, entry.Active ? 68 : 33, entry.Active ? "blocking sight" : "ignored" );

			AddLabel( 20, 184, 1153, "Map statics" );
			AddButton( 130, 184, entry.IncludeStatics ? 4006 : 4002, entry.IncludeStatics ? 4008 : 4004, 8, GumpButtonType.Reply, 0 );
			AddLabel( 170, 184, entry.IncludeStatics ? 68 : 33, entry.IncludeStatics ? "included" : "ignored" );

			AddLabel( 20, 214, 1153, "Placed items" );
			AddButton( 130, 214, entry.IncludeItems ? 4006 : 4002, entry.IncludeItems ? 4008 : 4004, 9, GumpButtonType.Reply, 0 );
			AddLabel( 170, 214, entry.IncludeItems ? 68 : 33, entry.IncludeItems ? "included" : "ignored" );

			// Note
			AddLabel( 20, 246, 1153, "Note" );
			AddBackground( 130, 244, 270, 24, 9350 );
			AddTextEntry( 134, 246, 262, 20, 1152, 0, entry.Note == null ? "" : entry.Note );

			AddImageTiled( 20, 282, 400, 1, 2624 );

			AddButton( 20, 294, 4005, 4007, 10, GumpButtonType.Reply, 0 );
			AddLabel( 54, 294, 1153, "Save note" );

			AddButton( 150, 294, 4029, 4031, 11, GumpButtonType.Reply, 0 );
			AddLabel( 184, 294, 1153, "Show nearby" );

			int sameName = LOSTiles.CountByName( entry.TileName );

			if ( sameName > 1 )
			{
				AddButton( 20, 326, 4005, 4007, 12, GumpButtonType.Reply, 0 );
				AddLabelCropped( 54, 326, 340, 20, 1153, String.Format( "Add all {0} graphics named \"{1}\"", sameName, entry.TileName ) );
			}

			AddButton( 20, 358, 4014, 4016, 1, GumpButtonType.Reply, 0 );
			AddLabel( 54, 358, 1153, "Back to list" );

			AddButton( 300, 358, 4017, 4019, 13, GumpButtonType.Reply, 0 );
			AddLabel( 334, 358, 33, "Delete" );
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
			Mobile from = state.Mobile;

			if ( from == null || from.AccessLevel < AccessLevel.GameMaster )
				return;

			if ( info.ButtonID == 0 )
				return;

			if ( m_Entry == null )
			{
				LOSGump.Resend( from, m_Page );
				return;
			}

			switch ( info.ButtonID )
			{
				case 1:
				{
					LOSGump.Resend( from, m_Page );
					return;
				}
				case 3: m_Entry.BlockHeight -= 5; break;
				case 4: m_Entry.BlockHeight -= 1; break;
				case 5: m_Entry.BlockHeight += 1; break;
				case 6: m_Entry.BlockHeight += 5; break;
				case 7: m_Entry.Active = !m_Entry.Active; LOSTiles.Refresh(); break;
				case 8: m_Entry.IncludeStatics = !m_Entry.IncludeStatics; break;
				case 9: m_Entry.IncludeItems = !m_Entry.IncludeItems; break;
				case 10:
				{
					TextRelay entry = info.GetTextEntry( 0 );

					if ( entry != null )
						m_Entry.Note = entry.Text == null ? "" : entry.Text.Trim();

					from.SendMessage( "Note saved." );
					break;
				}
				case 11:
				{
					int shown = LOSTiles.Preview( from, m_Entry, 24 );
					from.SendMessage( "Showing {0} match{1} within 24 tiles.", shown, shown == 1 ? "" : "es" );
					break;
				}
				case 12:
				{
					int added = LOSTiles.AddByName( m_Entry.TileName, m_Entry.BlockHeight );

					from.SendMessage( "{0} more graphic{1} named \"{2}\" added.", added, added == 1 ? "" : "s", m_Entry.TileName );
					LOSGump.Resend( from, m_Page );
					return;
				}
				case 13:
				{
					LOSTiles.Remove( m_Entry );
					from.SendMessage( "Removed from the list." );
					LOSGump.Resend( from, m_Page );
					return;
				}
			}

			from.CloseGump( typeof( LOSGraphicEditGump ) );
			from.SendGump( new LOSGraphicEditGump( m_Entry, m_Page ) );
		}
	}
}
