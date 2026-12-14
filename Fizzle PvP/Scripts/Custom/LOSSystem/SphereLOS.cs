using System;
using System.Collections.Generic;
using Server;
using Server.Items;

namespace Server.Custom.LOS
{
	/// <summary>
	/// Fizzle: Sphere 0.55i style line of sight (classic CChar::CanSeeLOS).
	///
	/// Instead of drawing a straight 3D line, Sphere WALKS from the caster's feet towards
	/// the target one tile at a time, the way a person would. At each step it finds the
	/// height you would end up standing at on the next tile (gravity), starting from the
	/// height you are at now. Sight is blocked when:
	///   - one step changes height by more than 16 (PLAYER_HEIGHT): a cliff or ledge,
	///     up or down. Slopes, hills and stairs go up in small steps, so they never block;
	///   - the next tile's floor is an impassable tile (CAN_I_BLOCK): walls, trees, rocks,
	///     tables, counters, chests, statues... anything tiledata marks impassable;
	///   - the next tile has a door (CAN_I_DOOR), open or shut;
	///   - a diagonal step has BOTH side tiles blocked (a wall corner);
	///   - the walk stops on the tile next to the target; if your height there and the
	///     target's differ by more than 16, it is blocked.
	/// Chairs and benches never block (Sphere's IsID_Chair list).
	///
	/// Ported from the Sphere source the 0.56 branch started from (built on 0.55):
	/// CChar::CanSeeLOS, CWorld::GetHeightPoint, CGrayMapBlockState::CheckTile / IsUsableZ,
	/// CItemBase::GetItemHeightFlags and IsID_Chair.
	/// </summary>
	public static class SphereLOS
	{
		/// <summary>Sphere's PLAYER_HEIGHT: the biggest height change one step may make.</summary>
		public const int PlayerHeight = 16;

		/// <summary>Final check: caster and target heights differing by MORE than this block.</summary>
		public const int EndHeightDifference = PlayerHeight;

		// Sphere's CAN_I_* blocking flags, as far as sight cares.
		[Flags]
		private enum Can
		{
			None = 0x00,
			Block = 0x01,
			Door = 0x02,
			Water = 0x04,
			Platform = 0x08,
			Climb = 0x10,
			Fire = 0x20
		}

		// What the walker can pass through: CAN_C_SWIM | CAN_C_WALK | CAN_C_FLY.
		private const Can Passable = Can.Water | Can.Platform | Can.Climb;

		private const int MinZ = -128, MaxZ = 127;

		private static readonly int[] m_OffsetX = { 0, 1, 1, 1, 0, -1, -1, -1 };	// N, NE, E, SE, S, SW, W, NW
		private static readonly int[] m_OffsetY = { -1, -1, 0, 1, 1, 1, 0, -1 };

		/// <summary>Sphere's IsID_Chair: chairs, benches, thrones and stools have no effect at all.</summary>
		private static readonly HashSet<int> m_Chairs = new HashSet<int>( new int[]
		{
			0x0459, 0x045A, 0x045B, 0x045C, 0x0B2C, 0x0B2D, 0x0B2E, 0x0B2F, 0x0B30, 0x0B31, 0x0B32, 0x0B33,
			0x0B4E, 0x0B4F, 0x0B50, 0x0B51, 0x0B52, 0x0B53, 0x0B54, 0x0B55, 0x0B56, 0x0B57, 0x0B58, 0x0B59,
			0x0B5A, 0x0B5B, 0x0B5C, 0x0B5D, 0x0B5E, 0x0B5F, 0x0B60, 0x0B61, 0x0B62, 0x0B63, 0x0B64, 0x0B65,
			0x0B66, 0x0B67, 0x0B68, 0x0B69, 0x0B6A, 0x0B91, 0x0B92, 0x0B93, 0x0B94, 0x0C17, 0x0C18, 0x1049,
			0x104A, 0x1207, 0x1208, 0x1209, 0x120A, 0x120B, 0x120C, 0x1218, 0x1219, 0x121A, 0x121B, 0x1526,
			0x1527, 0x19F1, 0x19F2, 0x19F3, 0x19F5, 0x19F6, 0x19F7, 0x19F9, 0x19FA, 0x19FB, 0x19FC, 0x1DC7,
			0x1DC8, 0x1DC9, 0x1DCA, 0x1DCB, 0x1DCC, 0x1DCD, 0x1DCE, 0x1DCF, 0x1DD0, 0x1DD1, 0x1DD2, 0x1E6F,
			0x1E78, 0x3DFF, 0x3E00
		} );

		/// <summary>
		/// True when Sphere's walk from org to dest is blocked. org / dest may be eye
		/// points (+14); the standing height under each is worked out first.
		/// </summary>
		public static bool Blocks( Map map, Point3D org, Point3D dest )
		{
			if ( map == null || map == Map.Internal )
				return false;

			int x = org.X, y = org.Y;
			int z = StandZ( map, org.X, org.Y, org.Z );
			int destZ = StandZ( map, dest.X, dest.Y, dest.Z );

			int dist = Math.Max( Math.Abs( dest.X - x ), Math.Abs( dest.Y - y ) );

			while ( --dist >= 0 )
			{
				int dir = GetDir( x, y, dest.X, dest.Y );

				// Diagonal: blocked only when both side tiles are blocked (wall corners).
				if ( ( dir & 1 ) != 0 )
				{
					if ( StepBlocked( map, x, y, z, dir - 1 ) && StepBlocked( map, x, y, z, ( dir + 1 ) & 7 ) )
						return true;
				}

				// The walk stops on the tile next to the target.
				if ( dist > 0 )
				{
					x += m_OffsetX[dir];
					y += m_OffsetY[dir];

					Can flags;
					int newZ = Gravity( map, x, y, z, out flags );

					if ( Math.Abs( newZ - z ) > PlayerHeight || Blocking( flags ) )
						return true;

					z = newZ;
				}
			}

			return Math.Abs( z - destZ ) > EndHeightDifference;
		}

		/// <summary>One step from x,y at height z in a direction: would it block?</summary>
		private static bool StepBlocked( Map map, int x, int y, int z, int dir )
		{
			Can flags;
			int newZ = Gravity( map, x + m_OffsetX[dir], y + m_OffsetY[dir], z, out flags );

			return Math.Abs( newZ - z ) > PlayerHeight || Blocking( flags );
		}

		private static bool Blocking( Can flags )
		{
			if ( ( flags & Can.Block ) != 0 && LOSConfig.SphereWallsBlock )
				return true;

			if ( ( flags & Can.Door ) != 0 && LOSConfig.SphereDoorsBlock )
				return true;

			return false;
		}

		/// <summary>
		/// Sphere's CPointBase::GetDir: straight when one axis is more than twice the
		/// other (integer maths), otherwise diagonal. 0 = north, clockwise.
		/// </summary>
		private static int GetDir( int x, int y, int tx, int ty )
		{
			int dx = x - tx, dy = y - ty;
			int ax = Math.Abs( dx ), ay = Math.Abs( dy );

			if ( ay > ax )
			{
				if ( ax == 0 || ay / ax > 2 )
					return dy > 0 ? 0 : 4;					// N : S

				if ( dx > 0 )
					return dy > 0 ? 7 : 5;					// NW : SW

				return dy > 0 ? 1 : 3;						// NE : SE
			}

			if ( ay == 0 )
				return dx > 0 ? 6 : dx < 0 ? 2 : 0;			// W : E : (same tile)

			if ( ax / ay > 2 )
				return dx > 0 ? 6 : 2;						// W : E

			if ( dy > 0 )
				return dx > 0 ? 7 : 1;						// NW : NE

			return dx > 0 ? 5 : 3;							// SW : SE
		}

		#region Gravity (CWorld::GetHeightPoint)

		// Working state of one height lookup (Sphere's CGrayMapBlockState).
		private static int m_Z;
		private static Can m_BottomFlags, m_LowestFlags;
		private static int m_BottomZ, m_TopZ, m_LowestZ;
		private static bool m_HasTop;

		/// <summary>
		/// The height a walker at height z ends up at on tile x,y (Sphere's
		/// GetHeightPoint with CAN_C_SWIM | CAN_C_WALK | CAN_C_FLY). flags are the
		/// blocking flags of what it would stand on.
		/// </summary>
		private static int Gravity( Map map, int x, int y, int z, out Can flags )
		{
			m_Z = z;
			m_HasTop = false; m_TopZ = MaxZ;
			m_BottomFlags = Can.Block; m_BottomZ = MinZ;
			m_LowestFlags = Can.Block; m_LowestZ = MaxZ;

			// Statics, then house and boat pieces.
			StaticTile[] statics = map.Tiles.GetStaticTiles( x, y, true );

			for ( int i = 0; i < statics.Length; ++i )
			{
				if ( !IsUsableZ( statics[i].Z, PlayerHeight ) )
					continue;

				Can can;
				int height = ItemHeightFlags( statics[i].ID & TileData.MaxItemValue, true, out can );
				CheckTile( can, statics[i].Z, height );
			}

			// Items lying on the tile.
			IPooledEnumerable eable = map.GetItemsInRange( new Point3D( x, y, 0 ), 0 );

			foreach ( Item item in eable )
			{
				if ( item.X != x || item.Y != y )
					continue;

				if ( !item.Visible && LOSConfig.IgnoreHiddenItems )
					continue;

				if ( !IsUsableZ( item.Z, PlayerHeight ) )
					continue;

				Can can;
				int height = ItemHeightFlags( item.ItemID & TileData.MaxItemValue, false, out can );
				CheckTile( can, item.Z, height );
			}

			eable.Free();

			// The land.
			LandTile land = map.Tiles.GetLandTile( x, y );

			if ( IsUsableZ( land.Z, 0 ) )
			{
				Can can;

				if ( land.Ignored )
				{
					can = Can.None;		// hole under houses and caves: no effect
				}
				else
				{
					TileFlag lf = TileData.LandTable[land.ID & TileData.MaxLandValue].Flags;

					if ( ( lf & TileFlag.Surface ) != 0 )
						can = Can.Platform;
					else if ( ( lf & TileFlag.Wet ) != 0 )
						can = Can.Water;
					else if ( ( lf & TileFlag.Damaging ) != 0 )
						can = Can.Fire;
					else if ( ( lf & TileFlag.Impassable ) != 0 )
						can = Can.Block;
					else
						can = Can.Platform;

					// Fizzle: a steep cliff face that is not rock land blocks like rock.
					if ( can == Can.Platform && IsSteepLand( map, x, y ) )
						can = Can.Block;
				}

				CheckTile( can, land.Z, 0 );
			}

			if ( m_BottomZ == MinZ )
			{
				m_BottomFlags = m_LowestFlags;
				m_BottomZ = m_LowestZ;
			}

			flags = m_BottomFlags;

			// Walkers step onto platforms and climbables; anything else and Sphere's
			// "fly" flag keeps the height unchanged.
			if ( ( flags & ( Can.Climb | Can.Platform ) ) != 0 )
				return m_BottomZ;

			return z;
		}

		/// <summary>Sphere's IsUsableZ: skip tiles above what is already over our head, or far below our feet.</summary>
		private static bool IsUsableZ( int zBottom, int heightEstimate )
		{
			if ( m_HasTop && zBottom > m_TopZ )
				return false;

			if ( zBottom + heightEstimate < m_BottomZ )
				return false;

			return true;
		}

		/// <summary>Sphere 0.55's CGrayMapBlockState::CheckTile.</summary>
		private static void CheckTile( Can can, int zBottom, int height )
		{
			int zTop = zBottom;

			// Standing position is half way up climbable items (unless they are also a platform).
			if ( ( can & Can.Climb ) != 0 && ( can & Can.Platform ) == 0 )
				zTop += height / 2;
			else
				zTop += height;

			if ( zTop < m_BottomZ )		// below something we can already stand on
				return;

			if ( can == Can.None )		// no effect
				return;

			// Doesn't block us: platforms are stood on top of, others walked under.
			if ( ( can & ~Passable ) == Can.None )
			{
				if ( ( can & Can.Platform ) != 0 )
					zBottom = zTop;
				else if ( ( can & Can.Climb ) == 0 )
					zTop = zBottom;
			}

			if ( zTop < m_LowestZ )
			{
				m_LowestFlags = can;
				m_LowestZ = zTop;
			}

			if ( zBottom < m_Z + PlayerHeight / 2 )
			{
				// Under us: the new floor, if it is the highest so far. Platforms win ties.
				if ( zTop >= m_BottomZ )
				{
					if ( zTop == m_BottomZ && ( m_BottomFlags & Can.Platform ) != 0 )
						return;

					m_BottomFlags = can;
					m_BottomZ = zTop;
				}
			}
			else if ( zBottom <= m_TopZ )
			{
				// Above us.
				m_HasTop = true;
				m_TopZ = zBottom;
			}
		}

		/// <summary>Is this graphic on the [LOS list (active, and covering statics or items as asked)?</summary>
		public static bool IsListed( int itemID, bool isStatic )
		{
			LOSTileEntry e = LOSTiles.Lookup( itemID );

			return e != null && e.Active && ( isStatic ? e.IncludeStatics : e.IncludeItems );
		}

		/// <summary>Sphere's chair list (IsID_Chair).</summary>
		public static bool IsChair( int itemID )
		{
			return m_Chairs.Contains( itemID & TileData.MaxItemValue );
		}

		/// <summary>
		/// Sphere 0.55's CItemBase::GetItemHeightFlags, except that WHAT blocks comes from
		/// the [LOS list (by default the Sphere 0.55i set: doors and impassable objects).
		/// A listed graphic blocks (a door counts as a door); anything else never blocks,
		/// but floors, roofs, stairs and water are still stood on or walked over as in Sphere.
		/// </summary>
		private static int ItemHeightFlags( int itemID, bool isStatic, out Can can )
		{
			ItemData id = TileData.ItemTable[itemID];
			TileFlag f = id.Flags;

			if ( IsListed( itemID, isStatic ) )
			{
				can = ( f & TileFlag.Door ) != 0 ? Can.Door : Can.Block;

				if ( ( f & ( TileFlag.Surface | TileFlag.Roof ) ) != 0 )
					can |= Can.Platform;

				if ( ( f & TileFlag.Bridge ) != 0 )
					can |= Can.Climb;

				return Math.Max( 1, (int)id.Height );	// 1 at least, or the land under it would win
			}

			if ( m_Chairs.Contains( itemID ) || ( f & TileFlag.Door ) != 0 )
			{
				can = Can.None;
				return 0;
			}

			if ( ( f & TileFlag.Impassable ) != 0 && ( f & TileFlag.Wet ) != 0 )
			{
				can = Can.Water;
				return id.Height;
			}

			{
				can = Can.None;

				if ( ( f & ( TileFlag.Surface | TileFlag.Roof ) ) == 0 )
					return 0;	// no height if it doesn't block
			}

			// Without EF_WalkCheck, roofs count as something to stand on.
			if ( ( f & ( TileFlag.Surface | TileFlag.Roof ) ) != 0 )
				can |= Can.Platform;

			if ( ( f & TileFlag.Bridge ) != 0 )		// Sphere's "climbable": stairs, ladders
				can |= Can.Climb;

			return id.Height;
		}

		#endregion

		/// <summary>
		/// Standing height under a point: the highest floor (land, or a surface or
		/// stair top) at or just below it. Turns an eye point (+14) back into feet.
		/// </summary>
		public static int StandZ( Map map, int x, int y, int z )
		{
			int best = int.MinValue;
			int limit = z + 2;

			LandTile land = map.Tiles.GetLandTile( x, y );

			if ( !land.Ignored && land.Z <= limit )
				best = land.Z;

			StaticTile[] statics = map.Tiles.GetStaticTiles( x, y, true );

			for ( int i = 0; i < statics.Length; ++i )
			{
				ItemData id = TileData.ItemTable[statics[i].ID & TileData.MaxItemValue];

				if ( ( id.Flags & ( TileFlag.Surface | TileFlag.Bridge ) ) == 0 )
					continue;

				int top = statics[i].Z + id.CalcHeight;

				if ( top <= limit && top > best )
					best = top;
			}

			IPooledEnumerable eable = map.GetItemsInRange( new Point3D( x, y, 0 ), 0 );

			foreach ( Item item in eable )
			{
				if ( item.X != x || item.Y != y )
					continue;

				ItemData id = item.ItemData;

				if ( ( id.Flags & ( TileFlag.Surface | TileFlag.Bridge ) ) == 0 )
					continue;

				int top = item.Z + id.CalcHeight;

				if ( top <= limit && top > best )
					best = top;
			}

			eable.Free();

			return best == int.MinValue ? z : best;
		}

		/// <summary>What [LOSCliff show marks on a tile.</summary>
		public enum EdgeKind
		{
			None,
			/// <summary>Walkable ground with a step of more than 16 up or down to a neighbour.</summary>
			Step,
			/// <summary>Impassable land (rock, mountain, cave wall) next to walkable ground.</summary>
			Rock
		}

		/// <summary>
		/// Fizzle: bare land (no floor, road or stairs on it) whose corners are at
		/// least LOSConfig.SphereSteepLand apart -- the steep part of a cliff face.
		/// </summary>
		public static bool IsSteepLand( Map map, int x, int y )
		{
			if ( LOSConfig.SphereSteepLand <= 0 )
				return false;

			int low = 0, avg = 0, top = 0;
			map.GetAverageZ( x, y, ref low, ref avg, ref top );

			if ( top - low < LOSConfig.SphereSteepLand )
				return false;

			return !LOSCore.IsCovered( map, x, y ) && !IsWaterCovered( map, x, y );
		}

		/// <summary>Rock / mountain land, or (Fizzle) a steep cliff face.</summary>
		private static bool IsRockLand( Map map, int x, int y )
		{
			LandTile land = map.Tiles.GetLandTile( x, y );

			if ( land.Ignored )
				return false;

			TileFlag lf = TileData.LandTable[land.ID & TileData.MaxLandValue].Flags;

			if ( ( lf & ( TileFlag.Surface | TileFlag.Wet | TileFlag.Damaging | TileFlag.Impassable ) ) == 0 && IsSteepLand( map, x, y ) )
				return true;

			return ( lf & ( TileFlag.Surface | TileFlag.Wet | TileFlag.Damaging ) ) == 0 && ( lf & TileFlag.Impassable ) != 0;
		}

		/// <summary>
		/// Fizzle: is this tile covered by water (a wet static or item at or above the
		/// land)? Creeks and ponds are often water pieces laid over a much lower
		/// riverbed; the riverbed is not somewhere a player stands.
		/// </summary>
		private static bool IsWaterCovered( Map map, int x, int y )
		{
			LandTile land = map.Tiles.GetLandTile( x, y );
			StaticTile[] statics = map.Tiles.GetStaticTiles( x, y, true );

			for ( int i = 0; i < statics.Length; ++i )
			{
				if ( ( TileData.ItemTable[statics[i].ID & TileData.MaxItemValue].Flags & TileFlag.Wet ) != 0 && statics[i].Z >= land.Z )
					return true;
			}

			return false;
		}

		/// <summary>Ground standing height of a tile: the highest floor at about land level.</summary>
		private static int GroundZ( Map map, int x, int y )
		{
			int low = 0, avg = 0, top = 0;
			map.GetAverageZ( x, y, ref low, ref avg, ref top );

			return StandZ( map, x, y, top + 4 );
		}

		/// <summary>
		/// For [LOSCliff show: does Sphere mode treat this tile as a cliff? Checks all 8
		/// neighbours, both up and down. z is where to draw the marker.
		/// </summary>
		public static EdgeKind GetEdge( Map map, int x, int y, out int z )
		{
			z = 0;

			if ( map == null || map == Map.Internal )
				return EdgeKind.None;

			// Rock / mountain land: blocks because it is impassable, whatever its height.
			// Only its border with walkable ground is marked, not the whole mountain.
			if ( LOSConfig.SphereWallsBlock && IsRockLand( map, x, y ) && map.Tiles.GetStaticTiles( x, y, true ).Length == 0 )
			{
				z = map.Tiles.GetLandTile( x, y ).Z;

				for ( int dir = 0; dir < 8; ++dir )
				{
					int nx = x + m_OffsetX[dir], ny = y + m_OffsetY[dir];

					if ( IsRockLand( map, nx, ny ) )
						continue;

					Can nf;
					Gravity( map, nx, ny, GroundZ( map, nx, ny ), out nf );

					if ( ( nf & ( Can.Climb | Can.Platform ) ) != 0 && !Blocking( nf ) )
						return EdgeKind.Rock;
				}

				return EdgeKind.None;
			}

			if ( IsWaterCovered( map, x, y ) )
				return EdgeKind.None;	// on the water, not on the riverbed under it

			Can here;
			z = Gravity( map, x, y, GroundZ( map, x, y ), out here );

			if ( ( here & ( Can.Climb | Can.Platform ) ) == 0 || Blocking( here ) )
				return EdgeKind.None;	// nowhere to stand

			for ( int dir = 0; dir < 8; ++dir )
			{
				Can flags;
				int newZ = Gravity( map, x + m_OffsetX[dir], y + m_OffsetY[dir], z, out flags );

				if ( Math.Abs( newZ - z ) > PlayerHeight )
					return EdgeKind.Step;
			}

			return EdgeKind.None;
		}

		/// <summary>
		/// For [LOSCliff info: exactly what [LOSCliff show works out for this tile, and
		/// the height and flags it gets for each of the 8 neighbours.
		/// </summary>
		public static List<string> Explain( Map map, int x, int y )
		{
			List<string> lines = new List<string>();
			int z;
			EdgeKind kind = GetEdge( map, x, y, out z );

			lines.Add( String.Format( "Sphere show: {0} (marker Z {1}). Water covered: {2}. Rock land: {3}. Ground Z {4}.",
				kind, z, IsWaterCovered( map, x, y ) ? "yes" : "no", IsRockLand( map, x, y ) ? "yes" : "no", GroundZ( map, x, y ) ) );

			Can here;
			int hz = Gravity( map, x, y, GroundZ( map, x, y ), out here );
			lines.Add( String.Format( "Stands at Z {0} on {1}.", hz, here ) );

			string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
			System.Text.StringBuilder sb = new System.Text.StringBuilder();

			for ( int dir = 0; dir < 8; ++dir )
			{
				int nx = x + m_OffsetX[dir], ny = y + m_OffsetY[dir];
				Can nf;
				int nz = Gravity( map, nx, ny, hz, out nf );

				if ( sb.Length > 0 )
					sb.Append( ", " );

				sb.AppendFormat( "{0} {1}{2} ({3}, land {4})", names[dir], nz, Math.Abs( nz - hz ) > PlayerHeight ? "!" : "", nf, map.Tiles.GetLandTile( nx, ny ).Z );
			}

			lines.Add( "Neighbours: " + sb.ToString() + ". ! = more than 16 apart." );

			return lines;
		}

		/// <summary>For [LOSCliff info: what Sphere mode makes of a static graphic.</summary>
		public static string Describe( int itemID )
		{
			Can can;
			ItemHeightFlags( itemID & TileData.MaxItemValue, true, out can );

			if ( ( can & Can.Door ) != 0 )
				return "blocks sight (door, on the [LOS list)";

			if ( ( can & Can.Block ) != 0 )
				return "blocks sight (on the [LOS list)";

			if ( m_Chairs.Contains( itemID & TileData.MaxItemValue ) )
				return "no effect (chair)";

			if ( ( can & ( Can.Platform | Can.Climb ) ) != 0 )
				return "floor / stairs (stood on)";

			return "no effect";
		}
	}
}
