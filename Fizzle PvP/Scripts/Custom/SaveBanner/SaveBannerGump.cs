using System;
using System.Collections.Generic;
using Server;
using Server.Gumps;
using Server.Network;

namespace Server.Custom.SaveBanner
{
	/// <summary>
	/// A small banner in the top left corner announcing a world save, which takes
	/// itself away again after a few seconds.
	///
	/// It is sent once the save has finished rather than when it starts, so the
	/// elapsed time it shows is the real one -- and so the packet is not sitting
	/// behind the save in the send queue.
	/// </summary>
	public class SaveBannerGump : Gump
	{
		/// <summary>How long the banner stays up.</summary>
		public static TimeSpan Duration = TimeSpan.FromSeconds( 6.0 );

		/// <summary>Where the banner sits, measured from the top left of the screen.</summary>
		public static int OffsetX = 10;
		public static int OffsetY = 10;

		private const int Width = 300;
		private const int Height = 58;

		private const int GlobeID = 0x1047; // the deco globe -- 21x39 of art

		/* Art is drawn from the top left of its bitmap, not the top left of the
		 * pixels you can see, so the empty margin baked into the graphic has to be
		 * backed out for the globes to sit where they look like they should.
		 */
		private const int GlobeArtOffsetX = 13;
		private const int GlobeArtOffsetY = 1;
		private const int GlobeWidth = 21;

		public static void Initialize()
		{
			EventSink.WorldSave += new WorldSaveEventHandler( OnWorldSave );
		}

		private static int m_Token;

		private static void OnWorldSave( WorldSaveEventArgs e )
		{
			DateTime started = DateTime.Now;

			/* Zero delay, but still a timer: this runs on the next slice, which is
			 * after World.Save has returned. Sending from inside the event would
			 * put the banner ahead of the freeze rather than after it, and there
			 * would be no elapsed time to report yet.
			 */
			Timer.DelayCall( TimeSpan.Zero, delegate { Show( DateTime.Now - started ); } );
		}

		public static void Show( TimeSpan elapsed )
		{
			int token = ++m_Token;

			List<NetState> states = NetState.Instances;

			for ( int i = 0; i < states.Count; ++i )
			{
				Mobile m = states[i].Mobile;

				if ( m == null || m.Deleted )
					continue;

				m.CloseGump( typeof( SaveBannerGump ) );
				m.SendGump( new SaveBannerGump( elapsed ) );
			}

			Timer.DelayCall( Duration, delegate { CloseAll( token ); } );
		}

		/// <summary>
		/// Takes the banner back down. The token means a save that lands while an
		/// older banner is still up does not have its own banner closed early.
		/// </summary>
		private static void CloseAll( int token )
		{
			if ( token != m_Token )
				return;

			List<NetState> states = NetState.Instances;

			for ( int i = 0; i < states.Count; ++i )
			{
				Mobile m = states[i].Mobile;

				if ( m != null && !m.Deleted )
					m.CloseGump( typeof( SaveBannerGump ) );
			}
		}

		public SaveBannerGump( TimeSpan elapsed ) : base( OffsetX, OffsetY )
		{
			// A notice, not a window: nothing to click, drag or close.
			Closable = false;
			Disposable = false;
			Dragable = false;
			Resizable = false;

			AddPage( 0 );

			AddBackground( 0, 0, Width, Height, 9270 );
			AddAlphaRegion( 6, 6, Width - 12, Height - 12 );

			// A globe at each end, vertically centred.
			int globeY = ( Height - 39 ) / 2;

			AddItem( 16 - GlobeArtOffsetX, globeY - GlobeArtOffsetY, GlobeID );
			AddItem( ( Width - 16 - GlobeWidth ) - GlobeArtOffsetX, globeY - GlobeArtOffsetY, GlobeID );

			int textX = 16 + GlobeWidth + 12;
			int textWidth = Width - textX - ( 16 + GlobeWidth + 12 ); // stop short of the right globe

			AddLabelCropped( textX, 10, textWidth, 20, 1153, "World Saved" );
			AddLabelCropped( textX, 30, textWidth, 20, 1152, String.Format( "{0:F2}s  -  {1:N0} items", elapsed.TotalSeconds, World.Items.Count ) );
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
		}
	}
}
