using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Targeting;

namespace Server.Custom.LOS
{
	/// <summary>
	/// Staff commands for the sight blocker system.
	///
	///   [LOS          open the blocked graphics manager
	///   [LOSAdd       target a static/item -- every one of that graphic blocks sight
	///   [LOSMarkers   open the single tile marker list
	///   [LOSHere      drop a marker on the tile you are standing on
	///   [LOSRemove    target a spot to remove its marker
	///   [LOSShow      flash everything blocking sight nearby
	///   [LOSToggle    turn the whole system on or off
	/// </summary>
	public class LOSCommands
	{
		public static void Initialize()
		{
			CommandSystem.Register( "LOS", AccessLevel.GameMaster, new CommandEventHandler( LOS_OnCommand ) );
			CommandSystem.Register( "LOSAdd", AccessLevel.GameMaster, new CommandEventHandler( LOSAdd_OnCommand ) );
			CommandSystem.Register( "LOSMarkers", AccessLevel.GameMaster, new CommandEventHandler( LOSMarkers_OnCommand ) );
			CommandSystem.Register( "LOSHere", AccessLevel.GameMaster, new CommandEventHandler( LOSHere_OnCommand ) );
			CommandSystem.Register( "LOSRemove", AccessLevel.GameMaster, new CommandEventHandler( LOSRemove_OnCommand ) );
			CommandSystem.Register( "LOSShow", AccessLevel.GameMaster, new CommandEventHandler( LOSShow_OnCommand ) );
			CommandSystem.Register( "LOSBlocker", AccessLevel.GameMaster, new CommandEventHandler( LOSBlocker_OnCommand ) );
			CommandSystem.Register( "LOSToggle", AccessLevel.Administrator, new CommandEventHandler( LOSToggle_OnCommand ) );
			CommandSystem.Register( "LOSCliff", AccessLevel.Administrator, new CommandEventHandler( LOSCliff_OnCommand ) );
		}

		[Usage( "LOS" )]
		[Description( "Opens the line of sight manager -- the list of graphics that block sight world wide." )]
		public static void LOS_OnCommand( CommandEventArgs e )
		{
			LOSGump.Resend( e.Mobile, 0 );
		}

		[Usage( "LOSAdd" )]
		[Description( "Targets a static or item. Every static and item in the world with that graphic blocks sight, without any height being changed." )]
		public static void LOSAdd_OnCommand( CommandEventArgs e )
		{
			e.Mobile.SendMessage( "Target a static or an item. Every one of that graphic in the world will block sight." );
			e.Mobile.Target = new LOSGump.GraphicAddTarget( 0 );
		}

		[Usage( "LOSMarkers" )]
		[Description( "Opens the list of single tile sight markers." )]
		public static void LOSMarkers_OnCommand( CommandEventArgs e )
		{
			LOSMarkerGump.Resend( e.Mobile, 0 );
		}

		[Usage( "LOSHere" )]
		[Description( "Drops a single tile sight marker on the tile you are standing on." )]
		public static void LOSHere_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( SightBlocker.Find( from.Map, from.X, from.Y ) != null )
			{
				from.SendMessage( "There is already a marker covering that tile." );
				return;
			}

			SightBlocker blocker = new SightBlocker( LOSConfig.DefaultBlockHeight );

			blocker.MoveToWorld( from.Location, from.Map );
			blocker.Preview( from );

			from.SendMessage( "Marker added at {0}, sight height {1}.", blocker.Location, blocker.BlockHeight );
			from.CloseGump( typeof( LOSMarkerEditGump ) );
			from.SendGump( new LOSMarkerEditGump( blocker, 0 ) );
		}

		[Usage( "LOSRemove" )]
		[Description( "Targets a tile and removes the single tile sight marker covering it." )]
		public static void LOSRemove_OnCommand( CommandEventArgs e )
		{
			e.Mobile.SendMessage( "Target the marked tile to remove its marker." );
			e.Mobile.Target = new RemoveTarget();
		}

		[Usage( "LOSBlocker show" )]
		[Description( "Same as [LOSShow: flashes every listed sight blocker nearby." )]
		public static void LOSBlocker_OnCommand( CommandEventArgs e )
		{
			if ( e.Length > 0 && !Insensitive.Equals( e.GetString( 0 ), "show" ) )
			{
				e.Mobile.SendMessage( "Usage: [LOSBlocker show" );
				return;
			}

			LOSShow_OnCommand( e );
		}

		[Usage( "LOSShow" )]
		[Description( "Flashes every sight blocker nearby -- markers and anything using a listed graphic." )]
		public static void LOSShow_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			// Fizzle: [LOSShow cliff = [LOSCliff show.
			if ( e.Length > 0 && Insensitive.Equals( e.GetString( 0 ), "cliff" ) )
			{
				if ( from.AccessLevel < AccessLevel.Administrator )
				{
					from.SendMessage( "Cliff show needs Administrator access." );
					return;
				}

				LOSCliff_OnCommand( new CommandEventArgs( from, "LOSCliff", "show", new string[] { "show" } ) );
				return;
			}
			List<SightBlocker> all = SightBlocker.AllBlockers;
			int markers = 0;

			for ( int i = 0; i < all.Count; ++i )
			{
				SightBlocker b = all[i];

				if ( b != null && !b.Deleted && b.Map == from.Map && from.InRange( b.Location, 24 ) )
				{
					b.Preview( from );
					++markers;
				}
			}

			// Fizzle: one pass over the area looking each graphic up, rather than one
			// pass per listed graphic (the Sphere default list has ~9,700 of them).
			int tiles = LOSTiles.PreviewAll( from, 18 );

			from.SendMessage( "Within 18 tiles: {0} marker{1}, {2} blocked graphic{3}.",
				markers, markers == 1 ? "" : "s", tiles, tiles == 1 ? "" : "s" );
		}

		[Usage( "LOSToggle" )]
		[Description( "Turns the whole line of sight blocker system on or off." )]
		public static void LOSToggle_OnCommand( CommandEventArgs e )
		{
			LOSConfig.Enabled = !LOSConfig.Enabled;

			e.Mobile.SendMessage( "Line of sight blocking is now {0}.", LOSConfig.Enabled ? "enabled" : "disabled" );
		}

		[Usage( "LOSCliff [on | off | mode sphere|fizzle | walls | doors | step <z> | diff <z> | show | info]" )]
		[Description( "Cliff and ledge sight blocking. No argument shows the settings; show flashes every cliff edge within 18 tiles. Changes last until restart -- set them in LOSConfig to keep them." )]
		public static void LOSCliff_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;
			string arg = e.Length > 0 ? e.GetString( 0 ).ToLower() : "";

			switch ( arg )
			{
				case "on": LOSConfig.CliffBlocking = true; break;
				case "off": LOSConfig.CliffBlocking = false; break;
				case "mode":
					if ( e.Length > 1 )
						LOSConfig.CliffSphereMode = !Insensitive.Equals( e.GetString( 1 ), "fizzle" );
					else
						LOSConfig.CliffSphereMode = !LOSConfig.CliffSphereMode;
					break;
				case "walls":
					LOSConfig.SphereWallsBlock = !LOSConfig.SphereWallsBlock;
					from.SendMessage( "Sphere mode: walls, trees and impassable tiles {0} sight.", LOSConfig.SphereWallsBlock ? "block" : "do not block" );
					break;
				case "doors":
					LOSConfig.SphereDoorsBlock = !LOSConfig.SphereDoorsBlock;
					from.SendMessage( "Sphere mode: doors {0} sight.", LOSConfig.SphereDoorsBlock ? "block" : "do not block" );
					break;
				case "steep":
					if ( e.Length > 1 )
						LOSConfig.SphereSteepLand = Insensitive.Equals( e.GetString( 1 ), "off" ) ? 0 : Math.Max( 1, e.GetInt32( 1 ) );

					from.SendMessage( LOSConfig.SphereSteepLand > 0 ? String.Format( "Sphere mode: land with corners {0} or more apart blocks sight.", LOSConfig.SphereSteepLand ) : "Sphere mode: steep land does not block (pure Sphere)." );
					break;
				case "step":
					if ( e.Length > 1 )
						LOSConfig.CliffStepHeight = Math.Max( 1, e.GetInt32( 1 ) );
					break;
				case "window":
					if ( e.Length > 1 )
						LOSConfig.CliffWindow = Math.Max( 1, e.GetInt32( 1 ) );
					break;
				case "stairs":
					LOSConfig.CliffIgnoreStairs = !LOSConfig.CliffIgnoreStairs;
					from.SendMessage( "Stairs, floors and roads are {0}.", LOSConfig.CliffIgnoreStairs ? "ignored" : "judged like land" );
					break;
				case "floors":
					LOSConfig.CliffOnlyOnLand = !LOSConfig.CliffOnlyOnLand;
					from.SendMessage( "Cliffs {0} when someone stands on a built floor.", LOSConfig.CliffOnlyOnLand ? "are ignored" : "still block" );
					break;
				case "diff":
					if ( e.Length > 1 )
						LOSConfig.CliffMinHeightDifference = Math.Max( 0, e.GetInt32( 1 ) );
					break;
				case "info":
					from.SendMessage( "Target a tile to see its land heights." );
					from.Target = new CliffInfoTarget();
					return;
				case "show":
				{
					Map map = from.Map;
					int count = 0, rock = 0;

					for ( int x = from.X - 18; x <= from.X + 18; ++x )
					{
						for ( int y = from.Y - 18; y <= from.Y + 18; ++y )
						{
							if ( LOSConfig.CliffSphereMode )
							{
								// Red: a step of more than 16 up or down. Blue: rock / mountain edge.
								int z;
								SphereLOS.EdgeKind kind = SphereLOS.GetEdge( map, x, y, out z );

								if ( kind == SphereLOS.EdgeKind.None )
									continue;

								Effects.SendLocationEffect( new Point3D( x, y, z ), map, 0x376A, 40, 10, kind == SphereLOS.EdgeKind.Rock ? 0x59 : 0x21, 0 );

								if ( kind == SphereLOS.EdgeKind.Rock )
									++rock;
								else
									++count;

								continue;
							}

							if ( !LOSCore.IsCliffTile( map, x, y ) )
								continue;

							Effects.SendLocationEffect( new Point3D( x, y, map.GetAverageZ( x, y ) ), map, 0x376A, 40, 10, 33, 0 );
							++count;
						}
					}

					if ( LOSConfig.CliffSphereMode )
						from.SendMessage( "Sphere mode: {0} cliff tile{1} (red: a step of more than 16 up or down) and {2} rock edge tile{3} (blue: impassable rock or mountain) nearby.", count, count == 1 ? "" : "s", rock, rock == 1 ? "" : "s" );
					else
						from.SendMessage( "{0} cliff edge tile{1} nearby (step {2}).", count, count == 1 ? "" : "s", LOSConfig.CliffStepHeight );

					return;
				}
			}

			if ( arg.Length > 0 )
			{
				LOSCore.SaveCliffSettings();
				from.SendMessage( "Saved -- live now and kept after restarts." );
			}

			if ( LOSConfig.CliffSphereMode )
			{
				from.SendMessage( "Cliff blocking: {0}. Mode: Sphere 0.55i (any step of more than {1} Z blocks; more than {2} between you and the target at the end). Walls/trees: {3}. Doors: {4}. Steep land: {5}.",
					LOSConfig.CliffBlocking ? "ON" : "OFF", SphereLOS.PlayerHeight, SphereLOS.EndHeightDifference,
					LOSConfig.SphereWallsBlock ? "block" : "don't block", LOSConfig.SphereDoorsBlock ? "block" : "don't block",
					LOSConfig.SphereSteepLand > 0 ? "corners " + LOSConfig.SphereSteepLand + "+ apart block" : "off" );
			}
			else
			{
				from.SendMessage( "Cliff blocking: {0}. Mode: Fizzle. Step height {1} within {3} tile(s), minimum height difference {2}.",
					LOSConfig.CliffBlocking ? "ON" : "OFF", LOSConfig.CliffStepHeight, LOSConfig.CliffMinHeightDifference, LOSConfig.CliffWindow );
			}
		}

		private class CliffInfoTarget : Target
		{
			public CliffInfoTarget() : base( 18, true, TargetFlags.None )
			{
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				IPoint3D p = targeted as IPoint3D;
				Map map = from.Map;

				if ( p == null || map == null || map == Map.Internal )
					return;

				int x = p.X, y = p.Y;
				LandTile land = map.Tiles.GetLandTile( x, y );
				int low = 0, avg = 0, top = 0;
				map.GetAverageZ( x, y, ref low, ref avg, ref top );

				from.SendMessage( "Land 0x{0:X4} ({1}) at {2},{3}: corners N {4} E {5} S {6} W {7}, low {8} avg {9} top {10}.",
					land.ID, TileData.LandTable[land.ID & TileData.MaxLandValue].Name, x, y,
					land.Z, map.Tiles.GetLandTile( x + 1, y ).Z, map.Tiles.GetLandTile( x + 1, y + 1 ).Z, map.Tiles.GetLandTile( x, y + 1 ).Z,
					low, avg, top );

				bool skip;
				int ground = LOSCore.GroundHeight( map, x, y, out skip );
				Point2D culprit;
				bool cliff = LOSCore.IsCliffTile( map, x, y, out culprit );

				from.SendMessage( "Standing height {0}{1}. Cliff: {2}.", ground, skip ? " (skipped: stairs/void)" : "",
					!cliff ? "no" : ( culprit.X == x && culprit.Y == y ) ? "yes, steep tile" : String.Format( "yes, drops to {0} at {1},{2}", LOSCore.GroundHeight( map, culprit.X, culprit.Y, out skip ), culprit.X, culprit.Y ) );

				from.SendMessage( "Counted as stairs/floor: {0}.", LOSCore.IsCovered( map, x, y ) ? "yes" : "no" );

				foreach ( string line in SphereLOS.Explain( map, x, y ) )
					from.SendMessage( 0x3B2, line );

				StaticTile[] statics = map.Tiles.GetStaticTiles( x, y, true );

				for ( int i = 0; i < statics.Length; ++i )
				{
					ItemData id = TileData.ItemTable[statics[i].ID & TileData.MaxItemValue];
					from.SendMessage( "Static 0x{0:X4} ({1}) Z {2} height {3} flags {4}. Sphere: {5}.", statics[i].ID, id.Name, statics[i].Z, id.CalcHeight, id.Flags, SphereLOS.Describe( statics[i].ID ) );
				}
			}
		}

		private class RemoveTarget : Target
		{
			public RemoveTarget() : base( 18, true, TargetFlags.None )
			{
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				Point3D loc;

				if ( targeted is SightBlocker )
				{
					SightBlocker hit = (SightBlocker)targeted;

					from.SendMessage( "Marker at {0} removed.", hit.Location );
					hit.Delete();
					return;
				}
				else if ( targeted is StaticTarget )
				{
					StaticTarget st = (StaticTarget)targeted;
					loc = new Point3D( st.X, st.Y, st.Z );
				}
				else if ( targeted is LandTarget )
				{
					loc = ( (LandTarget)targeted ).Location;
				}
				else if ( targeted is Item )
				{
					loc = ( (Item)targeted ).GetWorldLocation();
				}
				else if ( targeted is IPoint3D )
				{
					loc = new Point3D( (IPoint3D)targeted );
				}
				else
				{
					from.SendMessage( "That is not a valid location." );
					return;
				}

				SightBlocker blocker = SightBlocker.Find( from.Map, loc.X, loc.Y );

				if ( blocker == null )
				{
					from.SendMessage( "There is no sight marker there. Graphics are removed from the [LOS list instead." );
					return;
				}

				from.SendMessage( "Marker at {0} removed.", blocker.Location );
				blocker.Delete();
			}
		}
	}
}
