using System;
using System.Collections.Generic;
using Server;
using Server.Gumps;
using Server.Network;
using Server.Targeting;

namespace Server.Custom.LOS
{
	/// <summary>
	/// Staff listing of every sight blocker in the world: add, jump to, edit,
	/// preview and remove.
	/// </summary>
	public class LOSMarkerGump : Gump
	{
		private const int EntriesPerPage = 8;
		private const int RowHeight = 44;
		private const int RowTop = 90;

		private int m_Page;
		private List<SightBlocker> m_List;

		public LOSMarkerGump( Mobile from ) : this( from, 0 )
		{
		}

		public LOSMarkerGump( Mobile from, int page ) : base( 30, 30 )
		{
			m_List = new List<SightBlocker>( SightBlocker.AllBlockers );

			int pages = Pages;

			if ( page < 0 )
				page = 0;

			if ( page >= pages )
				page = pages - 1;

			if ( page < 0 )
				page = 0;

			m_Page = page;

			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			AddPage( 0 );

			// Room for a whole piece of item art per row, and a footer clear of it.
			AddBackground( 0, 0, 640, 556, 9270 );
			AddAlphaRegion( 10, 10, 620, 536 );

			AddLabel( 20, 16, 1153, "Line of Sight -- Tile Markers" );
			AddLabel( 430, 16, LOSConfig.Enabled ? 68 : 33, LOSConfig.Enabled ? "SYSTEM: ON" : "SYSTEM: OFF" );
			AddButton( 530, 16, LOSConfig.Enabled ? 4017 : 4023, LOSConfig.Enabled ? 4019 : 4025, 4, GumpButtonType.Reply, 0 );
			AddLabel( 565, 16, 1153, "Toggle" );

			AddLabel( 20, 36, 1152, String.Format( "{0} marker{1} placed. These cover one spot each -- for a whole graphic, use the blocked graphics list.",
				m_List.Count, m_List.Count == 1 ? "" : "s" ) );

			// Column headers
			AddLabel( 22, 62, 1152, "#" );
			AddLabel( 52, 62, 1152, "Gfx" );
			AddLabel( 115, 62, 1152, "Location" );
			AddLabel( 235, 62, 1152, "Facet" );
			AddLabel( 305, 62, 1152, "Size" );
			AddLabel( 355, 62, 1152, "Hgt" );
			AddLabel( 400, 62, 1152, "On" );
			AddLabel( 440, 62, 1152, "Go" );
			AddLabel( 480, 62, 1152, "Show" );
			AddLabel( 530, 62, 1152, "Edit" );
			AddLabel( 575, 62, 1152, "Del" );

			AddImageTiled( 20, 82, 600, 1, 2624 );

			int start = m_Page * EntriesPerPage;
			int y = RowTop;

			for ( int i = start; i < m_List.Count && i < start + EntriesPerPage; ++i )
			{
				SightBlocker b = m_List[i];

				if ( b == null || b.Deleted )
					continue;

				int hue = b.Active ? 1152 : 33;
				int ty = y + ( RowHeight / 2 ) - 10; // text and buttons, centred in the row

				AddLabel( 22, ty, hue, i.ToString() );

				// The graphic this marker was made from, as an ID -- item art is far
				// too tall to sit in a list row without covering the rows below it.
				AddLabel( 52, ty, hue, b.SourceItemID > 0 ? String.Format( "0x{0:X4}", b.SourceItemID ) : "--" );

				AddLabel( 115, ty, hue, String.Format( "{0}, {1}, {2}", b.X, b.Y, b.Z ) );
				AddLabel( 235, ty, hue, b.Map == null ? "(none)" : b.Map.Name );
				AddLabel( 305, ty, hue, b.SizeString );
				AddLabel( 355, ty, hue, b.BlockHeight.ToString() );

				// Active toggle
				AddButton( 400, ty, b.Active ? 4006 : 4002, b.Active ? 4008 : 4004, 10000 + i, GumpButtonType.Reply, 0 );
				// Go to
				AddButton( 442, ty, 4011, 4013, 20000 + i, GumpButtonType.Reply, 0 );
				// Preview
				AddButton( 486, ty, 4029, 4031, 30000 + i, GumpButtonType.Reply, 0 );
				// Edit
				AddButton( 532, ty, 4005, 4007, 40000 + i, GumpButtonType.Reply, 0 );
				// Delete
				AddButton( 577, ty, 4017, 4019, 50000 + i, GumpButtonType.Reply, 0 );

				AddImageTiled( 20, y + RowHeight - 1, 600, 1, 2624 );

				y += RowHeight;
			}

			const int FooterY = 460;

			AddImageTiled( 20, FooterY - 12, 600, 1, 2624 );

			// Footer buttons
			AddButton( 22, FooterY, 4005, 4007, 1, GumpButtonType.Reply, 0 );
			AddLabel( 56, FooterY, 1153, "Add (target)" );

			AddButton( 160, FooterY, 4005, 4007, 2, GumpButtonType.Reply, 0 );
			AddLabel( 194, FooterY, 1153, "Add here" );

			AddButton( 280, FooterY, 4005, 4007, 3, GumpButtonType.Reply, 0 );
			AddLabel( 314, FooterY, 1153, "Refresh" );

			AddButton( 390, FooterY, 4029, 4031, 5, GumpButtonType.Reply, 0 );
			AddLabel( 424, FooterY, 1153, "Show nearby" );

			AddButton( 22, FooterY + 32, 4011, 4013, 8, GumpButtonType.Reply, 0 );
			AddLabel( 56, FooterY + 32, 1153, "Blocked graphics list" );

			AddLabel( 330, FooterY + 32, 1152, String.Format( "Page {0} of {1}", m_Page + 1, Math.Max( 1, Pages ) ) );

			if ( m_Page > 0 )
			{
				AddButton( 500, FooterY + 32, 4014, 4016, 6, GumpButtonType.Reply, 0 );
				AddLabel( 534, FooterY + 32, 1153, "Prev" );
			}

			if ( m_Page < Pages - 1 )
			{
				AddButton( 570, FooterY + 32, 4005, 4007, 7, GumpButtonType.Reply, 0 );
				AddLabel( 604, FooterY + 32, 1153, "Next" );
			}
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
					from.SendMessage( "Target a static, an item or the ground to make it block line of sight." );
					from.Target = new LOSAddTarget( m_Page );
					return;
				}
				case 2:
				{
					SightBlocker existing = SightBlocker.Find( from.Map, from.X, from.Y );

					if ( existing != null )
					{
						from.SendMessage( "There is already a blocker covering that tile." );
					}
					else
					{
						SightBlocker blocker = new SightBlocker( LOSConfig.DefaultBlockHeight );

						blocker.MoveToWorld( from.Location, from.Map );
						from.SendMessage( "Blocker added at your feet." );
					}

					Resend( from, m_Page );
					return;
				}
				case 3:
				{
					Resend( from, m_Page );
					return;
				}
				case 4:
				{
					LOSConfig.Enabled = !LOSConfig.Enabled;
					from.SendMessage( "Line of sight blockers are now {0}.", LOSConfig.Enabled ? "enabled" : "disabled" );
					Resend( from, m_Page );
					return;
				}
				case 5:
				{
					int shown = 0;
					List<SightBlocker> all = SightBlocker.AllBlockers;

					for ( int i = 0; i < all.Count; ++i )
					{
						SightBlocker b = all[i];

						if ( b != null && !b.Deleted && b.Map == from.Map && from.InRange( b.Location, 30 ) )
						{
							b.Preview( from );
							++shown;
						}
					}

					from.SendMessage( "Showing {0} blocker{1} within 30 tiles.", shown, shown == 1 ? "" : "s" );
					Resend( from, m_Page );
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
					LOSGump.Resend( from, 0 );
					return;
				}
			}

			int index = id % 10000;
			int action = id / 10000;

			if ( index < 0 || index >= m_List.Count )
			{
				Resend( from, m_Page );
				return;
			}

			SightBlocker target = m_List[index];

			if ( target == null || target.Deleted )
			{
				Resend( from, m_Page );
				return;
			}

			switch ( action )
			{
				case 1: // toggle
				{
					target.Active = !target.Active;
					SightBlocker.Invalidate();
					from.SendMessage( "Blocker {0}.", target.Active ? "enabled" : "disabled" );
					break;
				}
				case 2: // go
				{
					if ( target.Map != null && target.Map != Map.Internal )
					{
						from.MoveToWorld( target.Location, target.Map );
						target.Preview( from );
					}
					break;
				}
				case 3: // preview
				{
					target.Preview( from );
					break;
				}
				case 4: // edit
				{
					from.CloseGump( typeof( LOSMarkerEditGump ) );
					from.SendGump( new LOSMarkerEditGump( target, m_Page ) );
					return;
				}
				case 5: // delete
				{
					from.SendMessage( "Blocker at {0} removed.", target.Location );
					target.Delete();
					break;
				}
			}

			Resend( from, m_Page );
		}

		public static void Resend( Mobile from, int page )
		{
			from.CloseGump( typeof( LOSMarkerGump ) );
			from.SendGump( new LOSMarkerGump( from, page ) );
		}

		/// <summary>Cursor used by "Add (target)" and the [LOSAdd command.</summary>
		public class LOSAddTarget : Target
		{
			private int m_Page;

			public LOSAddTarget( int page ) : base( 18, true, TargetFlags.None )
			{
				m_Page = page;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				SightBlocker blocker = SightBlocker.Create( from, targeted );

				if ( blocker != null )
				{
					from.SendMessage( "Blocker added at {0}. Sight height {1}, footprint {2}.",
						blocker.Location, blocker.BlockHeight, blocker.SizeString );

					blocker.Preview( from );

					from.CloseGump( typeof( LOSMarkerEditGump ) );
					from.SendGump( new LOSMarkerEditGump( blocker, m_Page ) );
					return;
				}

				Resend( from, m_Page );
			}

			protected override void OnTargetCancel( Mobile from, TargetCancelType cancelType )
			{
				Resend( from, m_Page );
			}
		}
	}

	/// <summary>
	/// Single blocker editor: sight height, footprint, note, and the usual
	/// go/show/delete.
	/// </summary>
	public class LOSMarkerEditGump : Gump
	{
		private SightBlocker m_Blocker;
		private int m_Page;

		public LOSMarkerEditGump( SightBlocker blocker, int page ) : base( 80, 80 )
		{
			m_Blocker = blocker;
			m_Page = page;

			Closable = true;
			Disposable = true;
			Dragable = true;

			AddPage( 0 );

			AddBackground( 0, 0, 600, 400, 9270 );
			AddAlphaRegion( 10, 10, 580, 380 );

			AddLabel( 20, 16, 1153, "Edit LOS Blocker" );

			if ( blocker == null || blocker.Deleted )
			{
				AddLabel( 20, 50, 33, "This blocker no longer exists." );
				AddButton( 20, 80, 4014, 4016, 1, GumpButtonType.Reply, 0 );
				AddLabel( 54, 80, 1153, "Back to list" );
				return;
			}

			if ( blocker.SourceItemID > 0 )
			{
				// The graphic this marker was made from, in a panel of its own.
				AddBackground( 404, 26, 180, 348, 3500 );
				LOSGump.AddTileArt( this, 416, 38, 156, 324, blocker.SourceItemID, 1152 );
			}

			AddLabel( 20, 46, 1152, String.Format( "Location: {0}  {1}", blocker.Location, blocker.Map == null ? "(none)" : blocker.Map.Name ) );
			AddLabel( 20, 66, 1152, String.Format( "Covers: {0},{1} to {2},{3}", blocker.StartX, blocker.StartY, blocker.EndX, blocker.EndY ) );

			// Active
			AddLabel( 20, 96, 1153, "Active" );
			AddButton( 110, 96, blocker.Active ? 4006 : 4002, blocker.Active ? 4008 : 4004, 2, GumpButtonType.Reply, 0 );
			AddLabel( 150, 96, blocker.Active ? 68 : 33, blocker.Active ? "blocking sight" : "ignored" );

			// Height
			AddLabel( 20, 130, 1153, "Sight height" );
			AddButton( 110, 130, 4014, 4016, 3, GumpButtonType.Reply, 0 ); // -5
			AddButton( 145, 130, 4017, 4019, 4, GumpButtonType.Reply, 0 ); // -1
			AddLabel( 185, 130, 1152, blocker.BlockHeight.ToString() );
			AddButton( 225, 130, 4005, 4007, 5, GumpButtonType.Reply, 0 ); // +1
			AddButton( 260, 130, 4011, 4013, 6, GumpButtonType.Reply, 0 ); // +5
			AddLabel( 300, 130, 1152, "(wall ~20)" );

			// Width
			AddLabel( 20, 164, 1153, "Width (X)" );
			AddButton( 110, 164, 4017, 4019, 7, GumpButtonType.Reply, 0 );
			AddLabel( 185, 164, 1152, blocker.BlockWidth.ToString() );
			AddButton( 225, 164, 4005, 4007, 8, GumpButtonType.Reply, 0 );

			// Depth
			AddLabel( 20, 198, 1153, "Depth (Y)" );
			AddButton( 110, 198, 4017, 4019, 9, GumpButtonType.Reply, 0 );
			AddLabel( 185, 198, 1152, blocker.BlockDepth.ToString() );
			AddButton( 225, 198, 4005, 4007, 10, GumpButtonType.Reply, 0 );

			// Note
			AddLabel( 20, 232, 1153, "Note" );
			AddBackground( 110, 230, 260, 24, 9350 );
			AddTextEntry( 114, 232, 252, 20, 1152, 0, blocker.Description == null ? "" : blocker.Description );

			AddImageTiled( 20, 268, 380, 1, 2624 );

			AddButton( 20, 282, 4005, 4007, 11, GumpButtonType.Reply, 0 );
			AddLabel( 54, 282, 1153, "Save note" );

			AddButton( 150, 282, 4011, 4013, 12, GumpButtonType.Reply, 0 );
			AddLabel( 184, 282, 1153, "Go to" );

			AddButton( 260, 282, 4029, 4031, 13, GumpButtonType.Reply, 0 );
			AddLabel( 294, 282, 1153, "Show" );

			AddButton( 20, 316, 4005, 4007, 14, GumpButtonType.Reply, 0 );
			AddLabel( 54, 316, 1153, "Move to me" );

			AddButton( 150, 316, 4017, 4019, 15, GumpButtonType.Reply, 0 );
			AddLabel( 184, 316, 33, "Delete" );

			AddButton( 20, 352, 4014, 4016, 1, GumpButtonType.Reply, 0 );
			AddLabel( 54, 352, 1153, "Back to list" );
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
			Mobile from = state.Mobile;

			if ( from == null || from.AccessLevel < AccessLevel.GameMaster )
				return;

			if ( info.ButtonID == 0 )
				return;

			if ( m_Blocker == null || m_Blocker.Deleted )
			{
				LOSMarkerGump.Resend( from, m_Page );
				return;
			}

			bool back = false;

			switch ( info.ButtonID )
			{
				case 1: back = true; break;
				case 2: m_Blocker.Active = !m_Blocker.Active; SightBlocker.Invalidate(); break;
				case 3: m_Blocker.BlockHeight -= 5; break;
				case 4: m_Blocker.BlockHeight -= 1; break;
				case 5: m_Blocker.BlockHeight += 1; break;
				case 6: m_Blocker.BlockHeight += 5; break;
				case 7: m_Blocker.BlockWidth -= 1; break;
				case 8: m_Blocker.BlockWidth += 1; break;
				case 9: m_Blocker.BlockDepth -= 1; break;
				case 10: m_Blocker.BlockDepth += 1; break;
				case 11:
				{
					TextRelay entry = info.GetTextEntry( 0 );

					if ( entry != null )
						m_Blocker.Description = entry.Text == null ? "" : entry.Text.Trim();

					from.SendMessage( "Note saved." );
					break;
				}
				case 12:
				{
					if ( m_Blocker.Map != null && m_Blocker.Map != Map.Internal )
					{
						from.MoveToWorld( m_Blocker.Location, m_Blocker.Map );
						m_Blocker.Preview( from );
					}
					break;
				}
				case 13: m_Blocker.Preview( from ); break;
				case 14:
				{
					m_Blocker.MoveToWorld( from.Location, from.Map );
					SightBlocker.Invalidate();
					from.SendMessage( "Blocker moved to your location." );
					break;
				}
				case 15:
				{
					m_Blocker.Delete();
					from.SendMessage( "Blocker deleted." );
					LOSMarkerGump.Resend( from, m_Page );
					return;
				}
			}

			SightBlocker.Invalidate();

			if ( back )
			{
				LOSMarkerGump.Resend( from, m_Page );
				return;
			}

			from.CloseGump( typeof( LOSMarkerEditGump ) );
			from.SendGump( new LOSMarkerEditGump( m_Blocker, m_Page ) );
		}
	}
}
