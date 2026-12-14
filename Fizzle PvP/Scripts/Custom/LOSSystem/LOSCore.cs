using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.LOS
{
	/// <summary>
	/// Tunables for the custom line of sight system.
	///
	/// The point of this system: a static or item can be made to block sight
	/// WITHOUT its tile height being altered. The world data is untouched -- the
	/// wall, hedge or fence still has whatever height it always had, so walking,
	/// jumping and item placement all behave exactly as before. Only sight is
	/// changed, and only through the hook in Map.LineOfSight.
	/// </summary>
	public static class LOSConfig
	{
		/// <summary>Master switch. False disables every blocker at once.</summary>
		public static bool Enabled = true;

		/// <summary>Default sight height given to a newly added blocker, in Z units (a wall is roughly 20).</summary>
		public static int DefaultBlockHeight = 20;

		/// <summary>
		/// Somebody standing on the blocker's own tile can still see out.
		/// Without this, anyone who steps onto a flagged tile goes blind.
		/// </summary>
		public static bool IgnoreWhenInside = true;

		/// <summary>Items the player cannot see (staff markers and the like) never block sight.</summary>
		public static bool IgnoreHiddenItems = true;

		/// <summary>Melee and archery swings are refused when sight is blocked.</summary>
		public static bool BlockAttacks = true;

		/// <summary>
		/// Kill a cast the instant sight to its target is lost, rather than letting
		/// it run its course.
		///
		/// Off by default, and that is almost certainly what you want. Left off, the
		/// spell keeps casting while you duck behind a blocker and is only judged
		/// when the cast timer ends: still hidden, it fizzles; back in the open, it
		/// lands. Turning this on makes a spell die the moment the caster or the
		/// target steps out of view, which reads as a spell fizzling for no visible
		/// reason a fraction of a second after it was cast.
		/// </summary>
		public static bool FizzleDuringCast = false;

		/// <summary>
		/// Only applies when FizzleDuringCast is on: restricts the early fizzle to
		/// this system's blockers, leaving ordinary walls and terrain alone.
		/// </summary>
		public static bool FizzleOnlyOnCustomBlockers = true;

		/// <summary>Mana is refunded on an LOS fizzle -- the cast costs nothing.</summary>
		public static bool FizzleConsumesMana = false;

		/// <summary>Casting recovery is applied on an LOS fizzle.</summary>
		public static bool FizzleAppliesRecovery = false;

		/// <summary>How often a cast in progress re-checks sight to its target.</summary>
		public static TimeSpan CastCheckInterval = TimeSpan.FromSeconds( 0.20 );

		/// <summary>Creatures and pets obey blockers too. False lets NPCs see through them.</summary>
		public static bool AffectsCreatures = true;

		/// <summary>
		/// Cliffs and ledges block sight. When two people stand at different
		/// ground heights and the line between them crosses a cliff edge (a steep
		/// land tile, or a sudden drop from one tile to the next), neither can
		/// target, cast on or swing at the other. Stops people on a high ledge
		/// hitting someone at the foot of it, and the other way round.
		/// </summary>
		public static bool CliffBlocking = true;

		/// <summary>
		/// How steep terrain must be to count as a cliff, in Z units. A land tile
		/// whose corners differ by this much, or two tiles side by side whose
		/// heights differ by this much, is a cliff edge. Ordinary hills stay
		/// under it; lower it if a cliff is not caught, raise it if hills block.
		/// </summary>
		public static int CliffStepHeight = 8;

		/// <summary>
		/// The two people's ground heights must differ by at least this much
		/// before a cliff blocks. People on the same level (both on top, or both
		/// at the bottom) are never blocked by a ledge they are standing beside.
		/// </summary>
		public static int CliffMinHeightDifference = 10;

		/// <summary>
		/// How many tiles a drop may be spread over and still count as a cliff.
		/// UO ledges are often a two tile slope rather than one sheer step, so a
		/// drop of CliffStepHeight within this many tiles along the sight line
		/// blocks. 1 means only sheer, single tile drops count.
		/// </summary>
		public static int CliffWindow = 3;

		/// <summary>
		/// Stairs never count: a stair tile is skipped, and if either person is on
		/// stairs the cliff check is off. (Floors, roads and bridges are always
		/// judged by their own surface height, not the land under them.)
		/// </summary>
		public static bool CliffIgnoreStairs = true;

		/// <summary>
		/// Cliffs only block between two people standing on natural ground. If
		/// either stands on a built floor (inside a building, on a platform, on a
		/// paved square) the cliff check is off and normal sight rules apply.
		/// </summary>
		public static bool CliffOnlyOnLand = true;

		/// <summary>
		/// Fizzle: true = cliffs work like Sphere 0.55i (SphereLOS.cs): sight walks tile by tile and
		/// any single step of more than 16 Z, up or down, blocks. The Cliff* settings above are then
		/// not used. false = the older Fizzle cliff rules above.
		/// </summary>
		public static bool CliffSphereMode = true;

		/// <summary>Sphere mode: walls, trees and other impassable tiles on the walk block sight.</summary>
		public static bool SphereWallsBlock = true;

		/// <summary>Sphere mode: doors (open or shut) on the walk block sight.</summary>
		public static bool SphereDoorsBlock = true;

		/// <summary>
		/// Fizzle addition to Sphere mode: bare land whose corners are at least this far
		/// apart (a steep cliff face that is not rock land) blocks sight like rock.
		/// Ordinary hills are 8 or less. 0 = off (pure Sphere 0.55i).
		/// </summary>
		public static int SphereSteepLand = 10;

		/// <summary>Shortest gap between two "Target can not be seen" messages to the same player.</summary>
		public static TimeSpan MessageDelay = TimeSpan.FromSeconds( 1.0 );

		public const int CannotBeSeen = 500237; // Target can not be seen.
	}

	/// <summary>
	/// Sight testing against the registered blockers, plus the hook that feeds
	/// Map.LineOfSight.
	/// </summary>
	public static class LOSCore
	{
		/// <summary>
		/// Called by ScriptCompiler before Initialize. Installs the delegate that
		/// Server/Map.cs consults inside LineOfSight.
		/// </summary>
		public static void Configure()
		{
			Map.CustomLOSBlocker = new Map.CustomLOSHandler( OnLineOfSight );
			LoadCliffSettings();
		}

		private static bool OnLineOfSight( Map map, Point3D org, Point3D dest )
		{
			return Blocks( map, org, dest );
		}

		/// <summary>
		/// True when anything registered with this system stands between the two
		/// points: a blocked graphic, or a hand placed tile marker.
		/// </summary>
		public static bool Blocks( Map map, Point3D org, Point3D dest )
		{
			if ( !LOSConfig.Enabled || map == null || map == Map.Internal )
				return false;

			// Fizzle: in Sphere mode the listed graphics are judged by the Sphere walk
			// (BlocksByCliff -> SphereLOS), not by the straight line with sight heights.
			if ( !( LOSConfig.CliffBlocking && LOSConfig.CliffSphereMode ) && BlocksByGraphic( map, org, dest ) )
				return true;

			if ( BlocksByMarker( map, org, dest ) )
				return true;

			return BlocksByCliff( map, org, dest );
		}

		/// <summary>
		/// Hand placed markers -- one specific spot rather than a graphic.
		/// </summary>
		private static bool BlocksByMarker( Map map, Point3D org, Point3D dest )
		{
			List<SightBlocker> list = SightBlocker.GetBlockers( map );

			if ( list == null || list.Count == 0 )
				return false;

			// Tile centres, so a blocker occupying tile (x,y) spans x..x+1.
			double x0 = org.X + 0.5, y0 = org.Y + 0.5, z0 = org.Z;
			double x1 = dest.X + 0.5, y1 = dest.Y + 0.5, z1 = dest.Z;

			int loX = Math.Min( org.X, dest.X ), hiX = Math.Max( org.X, dest.X );
			int loY = Math.Min( org.Y, dest.Y ), hiY = Math.Max( org.Y, dest.Y );
			int loZ = Math.Min( org.Z, dest.Z ), hiZ = Math.Max( org.Z, dest.Z );

			for ( int i = 0; i < list.Count; ++i )
			{
				SightBlocker b = list[i];

				if ( b == null || b.Deleted || !b.Active )
					continue;

				// Cheap rejection before any real maths.
				if ( b.EndX < loX || b.StartX > hiX || b.EndY < loY || b.StartY > hiY )
					continue;

				if ( b.Z > hiZ || b.Z + b.BlockHeight < loZ )
					continue;

				// Standing on it does not blind you.
				if ( LOSConfig.IgnoreWhenInside && ( b.ContainsXY( org.X, org.Y ) || b.ContainsXY( dest.X, dest.Y ) ) )
					continue;

				if ( Intersects( b, x0, y0, z0, x1, y1, z1 ) )
					return true;
			}

			return false;
		}

		/// <summary>
		/// Segment versus box, by the slab method. Exact, and constant time per
		/// blocker -- no stepping along the line.
		/// </summary>
		private static bool Intersects( SightBlocker b, double x0, double y0, double z0, double x1, double y1, double z1 )
		{
			double tMin = 0.0, tMax = 1.0;

			if ( !Slab( x0, x1 - x0, b.StartX, b.EndX + 1, ref tMin, ref tMax ) )
				return false;

			if ( !Slab( y0, y1 - y0, b.StartY, b.EndY + 1, ref tMin, ref tMax ) )
				return false;

			if ( !Slab( z0, z1 - z0, b.Z, b.Z + b.BlockHeight, ref tMin, ref tMax ) )
				return false;

			return true;
		}

		private static bool Slab( double start, double delta, double min, double max, ref double tMin, ref double tMax )
		{
			if ( delta > -0.000001 && delta < 0.000001 )
				return ( start >= min && start <= max ); // Parallel to this pair of faces.

			double t1 = ( min - start ) / delta;
			double t2 = ( max - start ) / delta;

			if ( t1 > t2 )
			{
				double swap = t1;
				t1 = t2;
				t2 = swap;
			}

			if ( t1 > tMin )
				tMin = t1;

			if ( t2 < tMax )
				tMax = t2;

			return ( tMin <= tMax );
		}

		#region Registered graphics

		/* The path the sight line passes through, reused between calls. Map.cs keeps
		 * its own path list the same way -- sight tests run on the game thread, one
		 * at a time, so a single buffer is safe and saves a list allocation on every
		 * swing, cast and target.
		 */
		private static readonly List<Point3D> m_Path = new List<Point3D>();

		/// <summary>
		/// Walks the sight line tile by tile and blocks it if any static or item
		/// along the way uses a registered graphic.
		///
		/// The march is the same one Map.LineOfSight uses, so a blocked graphic
		/// behaves exactly like a wall would -- except the height compared against
		/// is the one on the registry entry, not the one in tiledata. The world data
		/// is never touched.
		/// </summary>
		private static bool BlocksByGraphic( Map map, Point3D org, Point3D dest )
		{
			if ( LOSTiles.IsEmpty || org == dest )
				return false;

			// Kept before the swap below: these are the two ends as the caller meant them.
			Point3D start = org;
			Point3D end = dest;

			if ( org.X > dest.X || ( org.X == dest.X && org.Y > dest.Y ) || ( org.X == dest.X && org.Y == dest.Y && org.Z > dest.Z ) )
			{
				Point3D swap = org;
				org = dest;
				dest = swap;
			}

			List<Point3D> path = m_Path;
			path.Clear();

			int xd = dest.X - org.X;
			int yd = dest.Y - org.Y;
			int zd = dest.Z - org.Z;

			double zslp = Math.Sqrt( xd * xd + yd * yd );
			double sq3d = ( zd != 0 ) ? Math.Sqrt( zslp * zslp + zd * zd ) : zslp;

			if ( sq3d == 0.0 )
				return false;

			double rise = yd / sq3d;
			double run = xd / sq3d;

			zslp = zd / sq3d;

			double x = org.X, y = org.Y, z = org.Z;

			while ( Utility.NumberBetween( x, dest.X, org.X, 0.5 )
				&& Utility.NumberBetween( y, dest.Y, org.Y, 0.5 )
				&& Utility.NumberBetween( z, dest.Z, org.Z, 0.5 ) )
			{
				int ix = (int)Math.Round( x );
				int iy = (int)Math.Round( y );
				int iz = (int)Math.Round( z );

				if ( path.Count == 0 )
				{
					path.Add( new Point3D( ix, iy, iz ) );
				}
				else
				{
					Point3D last = path[path.Count - 1];

					if ( last.X != ix || last.Y != iy || last.Z != iz )
						path.Add( new Point3D( ix, iy, iz ) );
				}

				x += run;
				y += rise;
				z += zslp;
			}

			if ( path.Count == 0 )
				return false;

			if ( path[path.Count - 1] != dest )
				path.Add( dest );

			if ( LOSTiles.AnyStatics && BlockedByStatics( map, path, start, end ) )
				return true;

			if ( LOSTiles.AnyItems && BlockedByItems( map, path, org, dest, start, end ) )
				return true;

			return false;
		}

		private static bool BlockedByStatics( Map map, List<Point3D> path, Point3D start, Point3D end )
		{
			for ( int i = 0; i < path.Count; ++i )
			{
				Point3D point = path[i];

				if ( Exempt( point, start, end ) )
					continue;

				StaticTile[] tiles = map.Tiles.GetStaticTiles( point.X, point.Y, true );

				for ( int j = 0; j < tiles.Length; ++j )
				{
					StaticTile t = tiles[j];

					LOSTileEntry entry = LOSTiles.Lookup( t.ID );

					if ( entry == null || !entry.Active || !entry.IncludeStatics )
						continue;

					if ( t.Z <= point.Z + 1 && t.Z + entry.BlockHeight >= point.Z )
						return true;
				}
			}

			return false;
		}

		private static bool BlockedByItems( Map map, List<Point3D> path, Point3D org, Point3D dest, Point3D start, Point3D end )
		{
			Point3D pTop = org, pBottom = dest;
			Utility.FixPoints( ref pTop, ref pBottom );

			Rectangle2D rect = new Rectangle2D( pTop.X, pTop.Y, ( pBottom.X - pTop.X ) + 1, ( pBottom.Y - pTop.Y ) + 1 );

			IPooledEnumerable area = map.GetItemsInBounds( rect );
			bool blocked = false;

			foreach ( Item item in area )
			{
				if ( item == null || item.Deleted || item.Parent != null || item is BaseMulti )
					continue;

				if ( !item.Visible && LOSConfig.IgnoreHiddenItems )
					continue;

				LOSTileEntry entry = LOSTiles.Lookup( item.ItemID );

				if ( entry == null || !entry.Active || !entry.IncludeItems )
					continue;

				Point3D loc = item.Location;

				for ( int i = 0; i < path.Count; ++i )
				{
					Point3D point = path[i];

					if ( loc.X != point.X || loc.Y != point.Y )
						continue;

					if ( Exempt( point, start, end ) )
						continue;

					if ( loc.Z <= point.Z + 1 && loc.Z + entry.BlockHeight >= point.Z )
					{
						blocked = true;
						break;
					}
				}

				if ( blocked )
					break;
			}

			area.Free();

			return blocked;
		}

		/// <summary>
		/// The two tiles the sight line starts and ends on never block it. Without
		/// the end exemption you could not target the counter you are looking at,
		/// and without the start one, standing on a blocked graphic would blind you.
		/// </summary>
		private static bool Exempt( Point3D point, Point3D start, Point3D end )
		{
			if ( point.X == end.X && point.Y == end.Y )
				return true;

			if ( LOSConfig.IgnoreWhenInside && point.X == start.X && point.Y == start.Y )
				return true;

			return false;
		}

		#endregion

		#region Cliffs and ledges

		/* Tiles the sight line passes over, flat (X/Y only). Reused like m_Path. */
		private static readonly List<Point2D> m_FlatPath = new List<Point2D>();
		private static readonly List<int> m_Heights = new List<int>();

		/// <summary>
		/// Blocks sight across a cliff edge between two people standing at
		/// different ground heights.
		///
		/// Stock UO sight only stops a line that runs INTO the ground. Looking
		/// down off a ledge the line passes over the drop, so it is never
		/// stopped -- you can hit someone at the foot of a cliff from the top.
		/// Here the land under the line is walked tile by tile, and a steep tile
		/// or a sudden drop between two tiles counts as a wall.
		///
		/// Ground heights come from the land, not from the two points passed in,
		/// so eye height (+14) and someone standing on an upper floor of a house
		/// make no difference. Only terrain is judged.
		/// </summary>
		public static bool BlocksByCliff( Map map, Point3D org, Point3D dest )
		{
			if ( !LOSConfig.CliffBlocking || map == null || map == Map.Internal )
				return false;

			// Fizzle: Sphere 0.55i style walk (see SphereLOS.cs).
			if ( LOSConfig.CliffSphereMode )
				return SphereLOS.Blocks( map, org, dest );

			int dx = dest.X - org.X;
			int dy = dest.Y - org.Y;

			// Same or touching tiles: nothing in between to block.
			if ( Math.Abs( dx ) <= 1 && Math.Abs( dy ) <= 1 )
				return false;

			// Standing on stairs: heights there never count. Standing on a built
			// floor (inside a building, on a platform or paved square): cliffs are
			// terrain, so the normal wall/floor sight rules handle it instead.
			bool skip, floored;
			int orgGround = GroundHeight( map, org.X, org.Y, out skip, out floored );

			if ( skip || ( floored && LOSConfig.CliffOnlyOnLand ) )
				return false;

			int destGround = GroundHeight( map, dest.X, dest.Y, out skip, out floored );

			if ( skip || ( floored && LOSConfig.CliffOnlyOnLand ) )
				return false;

			// Same level: a ledge beside them does not come between them.
			if ( Math.Abs( orgGround - destGround ) < LOSConfig.CliffMinHeightDifference )
				return false;

			List<Point2D> path = m_FlatPath;
			path.Clear();

			// Half tile steps, so no tile the line crosses is skipped.
			int steps = Math.Max( Math.Abs( dx ), Math.Abs( dy ) ) * 2;

			for ( int i = 0; i <= steps; ++i )
			{
				double t = (double)i / steps;

				int x = (int)Math.Floor( org.X + dx * t + 0.5 );
				int y = (int)Math.Floor( org.Y + dy * t + 0.5 );

				if ( path.Count == 0 || path[path.Count - 1].X != x || path[path.Count - 1].Y != y )
					path.Add( new Point2D( x, y ) );
			}

			int step = LOSConfig.CliffStepHeight;
			int window = Math.Max( 1, LOSConfig.CliffWindow );
			int last = path.Count - 1;

			// Ground heights of the tiles judged so far, start tile first.
			List<int> heights = m_Heights;
			heights.Clear();
			heights.Add( orgGround );

			for ( int i = 1; i <= last; ++i )
			{
				Point2D p = path[i];

				int avg = GroundHeight( map, p.X, p.Y, out skip, out floored );

				// Cave void and stairs: no height worth judging.
				if ( skip )
					continue;

				// A steep land tile between the two (the tile the target stands on is not judged).
				if ( i < last && !floored && LandSteepness( map, p.X, p.Y ) >= step )
					return true;

				// A drop of a cliff's height within the last few tiles.
				for ( int k = heights.Count - 1; k >= 0 && k >= heights.Count - window; --k )
				{
					if ( Math.Abs( avg - heights[k] ) >= step )
						return true;
				}

				heights.Add( avg );
			}

			return false;
		}

		private const TileFlag StairFlags = TileFlag.StairBack | TileFlag.StairRight;
		private const TileFlag FloorFlags = TileFlag.Surface | TileFlag.Bridge;

		/// <summary>True when a stair static (or house stair) is on the tile.</summary>
		public static bool IsStairs( Map map, int x, int y )
		{
			StaticTile[] statics = map.Tiles.GetStaticTiles( x, y, true );

			for ( int i = 0; i < statics.Length; ++i )
			{
				if ( ( TileData.ItemTable[statics[i].ID & TileData.MaxItemValue].Flags & StairFlags ) != 0 )
					return true;
			}

			return false;
		}

		/// <summary>Old name kept for the info readout: stairs, floor, road or bridge on the tile.</summary>
		public static bool IsCovered( Map map, int x, int y )
		{
			bool skip, floored;
			GroundHeight( map, x, y, out skip, out floored );
			return skip || floored;
		}

		private static int LandSteepness( Map map, int x, int y )
		{
			int low = 0, avg = 0, top = 0;
			map.GetAverageZ( x, y, ref low, ref avg, ref top );
			return top - low;
		}

		public static int GroundHeight( Map map, int x, int y, out bool skip )
		{
			bool floored;
			return GroundHeight( map, x, y, out skip, out floored );
		}

		/// <summary>
		/// The height people actually stand at on this tile. A floor, road or
		/// bridge static on the tile wins over the land under it (town paving often
		/// sits on land that is much lower or higher); otherwise it is the land.
		/// skip: cave void, or stairs when CliffIgnoreStairs is on -- not judged.
		/// floored: the height came from a floor static, not the land.
		/// </summary>
		public static int GroundHeight( Map map, int x, int y, out bool skip, out bool floored )
		{
			skip = false;
			floored = false;

			LandTile land = map.Tiles.GetLandTile( x, y );

			int low = 0, avg = 0, top = 0;
			map.GetAverageZ( x, y, ref low, ref avg, ref top );

			StaticTile[] statics = map.Tiles.GetStaticTiles( x, y, true );

			int best = int.MaxValue;

			for ( int i = 0; i < statics.Length; ++i )
			{
				ItemData id = TileData.ItemTable[statics[i].ID & TileData.MaxItemValue];

				if ( ( id.Flags & StairFlags ) != 0 && LOSConfig.CliffIgnoreStairs )
				{
					skip = true;
					return avg;
				}

				if ( ( id.Flags & FloorFlags ) == 0 )
					continue;

				int surface = statics[i].Z + id.CalcHeight;

				// The lowest floor on the tile -- not a roof or an upper storey.
				if ( surface >= low - 5 && surface < best )
					best = surface;
			}

			if ( best != int.MaxValue )
			{
				floored = true;
				return best;
			}

			if ( land.Ignored )
				skip = true;

			return avg;
		}

		/// <summary>True when the tile counts as a cliff edge -- used by [LOSCliff show.</summary>
		public static bool IsCliffTile( Map map, int x, int y )
		{
			Point2D culprit;
			return IsCliffTile( map, x, y, out culprit );
		}

		/// <summary>
		/// As above; culprit is the lower tile that made it a cliff (or the tile
		/// itself when it is a steep slope), for [LOSCliff info.
		/// </summary>
		public static bool IsCliffTile( Map map, int x, int y, out Point2D culprit )
		{
			culprit = new Point2D( x, y );

			if ( map == null || map == Map.Internal )
				return false;

			bool skip, floored;
			int height = GroundHeight( map, x, y, out skip, out floored );

			if ( skip )
				return false;

			if ( !floored && LandSteepness( map, x, y ) >= LOSConfig.CliffStepHeight )
				return true;

			int[] ox = { 1, -1, 0, 0 };
			int[] oy = { 0, 0, 1, -1 };

			int window = Math.Max( 1, LOSConfig.CliffWindow );

			for ( int d = 1; d <= window; ++d )
			{
				for ( int i = 0; i < 4; ++i )
				{
					int nx = x + ox[i] * d, ny = y + oy[i] * d;

					int other = GroundHeight( map, nx, ny, out skip );

					if ( skip )
						continue;

					if ( height - other >= LOSConfig.CliffStepHeight )
					{
						culprit = new Point2D( nx, ny );
						return true;
					}
				}
			}

			return false;
		}

		#endregion

		#region Cliff settings file

		/// <summary>Where [LOSCliff changes are kept, so they survive restarts and rebuilds.</summary>
		public static string CliffSettingsPath
		{
			get { return System.IO.Path.Combine( Core.BaseDirectory, "Data/LOSCliffConfig.xml" ); }
		}

		/// <summary>Reads Data/LOSCliffConfig.xml over the code defaults. Missing file: defaults stay.</summary>
		public static void LoadCliffSettings()
		{
			try
			{
				if ( !System.IO.File.Exists( CliffSettingsPath ) )
					return;

				System.Xml.XmlDocument doc = new System.Xml.XmlDocument();
				doc.Load( CliffSettingsPath );

				System.Xml.XmlElement root = doc.DocumentElement;

				if ( root == null )
					return;

				LOSConfig.CliffBlocking = ReadBool( root, "Enabled", LOSConfig.CliffBlocking );
				LOSConfig.CliffStepHeight = ReadInt( root, "StepHeight", LOSConfig.CliffStepHeight );
				LOSConfig.CliffWindow = ReadInt( root, "Window", LOSConfig.CliffWindow );
				LOSConfig.CliffMinHeightDifference = ReadInt( root, "MinHeightDifference", LOSConfig.CliffMinHeightDifference );
				LOSConfig.CliffIgnoreStairs = ReadBool( root, "IgnoreStairs", LOSConfig.CliffIgnoreStairs );
				LOSConfig.CliffOnlyOnLand = ReadBool( root, "OnlyOnLand", LOSConfig.CliffOnlyOnLand );
				LOSConfig.CliffSphereMode = ReadBool( root, "SphereMode", LOSConfig.CliffSphereMode );
				LOSConfig.SphereWallsBlock = ReadBool( root, "SphereWalls", LOSConfig.SphereWallsBlock );
				LOSConfig.SphereDoorsBlock = ReadBool( root, "SphereDoors", LOSConfig.SphereDoorsBlock );
				LOSConfig.SphereSteepLand = ReadInt( root, "SphereSteep", LOSConfig.SphereSteepLand );
			}
			catch ( Exception e )
			{
				Console.WriteLine( "LOS: could not read {0}: {1}", CliffSettingsPath, e.Message );
			}
		}

		/// <summary>Writes the current cliff settings. Called after every [LOSCliff change.</summary>
		public static void SaveCliffSettings()
		{
			try
			{
				string dir = System.IO.Path.GetDirectoryName( CliffSettingsPath );

				if ( !System.IO.Directory.Exists( dir ) )
					System.IO.Directory.CreateDirectory( dir );

				System.Xml.XmlDocument doc = new System.Xml.XmlDocument();
				System.Xml.XmlElement root = doc.CreateElement( "LOSCliff" );
				doc.AppendChild( root );

				Write( doc, root, "Enabled", LOSConfig.CliffBlocking.ToString() );
				Write( doc, root, "StepHeight", LOSConfig.CliffStepHeight.ToString() );
				Write( doc, root, "Window", LOSConfig.CliffWindow.ToString() );
				Write( doc, root, "MinHeightDifference", LOSConfig.CliffMinHeightDifference.ToString() );
				Write( doc, root, "IgnoreStairs", LOSConfig.CliffIgnoreStairs.ToString() );
				Write( doc, root, "OnlyOnLand", LOSConfig.CliffOnlyOnLand.ToString() );
				Write( doc, root, "SphereMode", LOSConfig.CliffSphereMode.ToString() );
				Write( doc, root, "SphereWalls", LOSConfig.SphereWallsBlock.ToString() );
				Write( doc, root, "SphereDoors", LOSConfig.SphereDoorsBlock.ToString() );
				Write( doc, root, "SphereSteep", LOSConfig.SphereSteepLand.ToString() );

				doc.Save( CliffSettingsPath );
			}
			catch ( Exception e )
			{
				Console.WriteLine( "LOS: could not write {0}: {1}", CliffSettingsPath, e.Message );
			}
		}

		private static void Write( System.Xml.XmlDocument doc, System.Xml.XmlElement root, string name, string value )
		{
			System.Xml.XmlElement el = doc.CreateElement( name );
			el.InnerText = value;
			root.AppendChild( el );
		}

		private static int ReadInt( System.Xml.XmlElement root, string name, int def )
		{
			System.Xml.XmlNode node = root[name];
			int v;
			return ( node != null && int.TryParse( node.InnerText, out v ) ) ? v : def;
		}

		private static bool ReadBool( System.Xml.XmlElement root, string name, bool def )
		{
			System.Xml.XmlNode node = root[name];
			bool v;
			return ( node != null && bool.TryParse( node.InnerText, out v ) ) ? v : def;
		}

		#endregion

		#region Convenience wrappers

		/// <summary>
		/// Blocker-only sight test between a mobile and whatever it is aiming at,
		/// using the same eye heights Map.LineOfSight uses.
		/// </summary>
		public static bool BlocksBetween( Mobile from, object target )
		{
			if ( from == null || target == null || from.Map == null || from.Map == Map.Internal )
				return false;

			Point3D eye = from.Location;
			eye.Z += 14;

			Point3D loc;

			if ( target is Mobile )
			{
				Mobile m = (Mobile)target;

				if ( m.Deleted || m.Map != from.Map )
					return false;

				loc = m.Location;
				loc.Z += 14;
			}
			else if ( target is Item )
			{
				Item item = (Item)target;

				if ( item.Deleted || item.Map != from.Map )
					return false;

				loc = item.GetWorldLocation();
			}
			else if ( target is IPoint3D )
			{
				loc = new Point3D( (IPoint3D)target );
			}
			else
			{
				return false;
			}

			return Blocks( from.Map, eye, loc );
		}

		/// <summary>
		/// Full sight test used by the combat and casting hooks. Staff, and
		/// optionally creatures, are exempt.
		/// </summary>
		public static bool CanSeeTarget( Mobile from, object target )
		{
			if ( !LOSConfig.Enabled || from == null || target == null )
				return true;

			if ( from.AccessLevel > AccessLevel.Player )
				return true;

			if ( !LOSConfig.AffectsCreatures && !from.Player )
				return true;

			return !BlocksBetween( from, target );
		}

		/// <summary>
		/// Swing gate for BaseWeapon / BaseRanged. False means the blow never lands.
		/// </summary>
		public static bool CheckAttack( Mobile attacker, Mobile defender )
		{
			if ( !LOSConfig.Enabled || !LOSConfig.BlockAttacks )
				return true;

			if ( attacker == null || defender == null || attacker == defender )
				return true;

			if ( CanSeeTarget( attacker, defender ) )
				return true;

			SendCannotSee( attacker );
			return false;
		}

		private static readonly Dictionary<Mobile, DateTime> m_NextMessage = new Dictionary<Mobile, DateTime>();

		/// <summary>
		/// "Target can not be seen." -- throttled, since a swing timer would
		/// otherwise spam it several times a second.
		/// </summary>
		public static void SendCannotSee( Mobile m )
		{
			if ( m == null || m.NetState == null )
				return;

			DateTime next;

			if ( m_NextMessage.TryGetValue( m, out next ) && DateTime.Now < next )
				return;

			m_NextMessage[m] = DateTime.Now + LOSConfig.MessageDelay;

			m.SendLocalizedMessage( LOSConfig.CannotBeSeen ); // Target can not be seen.
		}

		#endregion
	}
}
