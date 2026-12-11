using System;
using Server;
using Server.Commands;
using Server.Items;

namespace Server.Commands
{
	/// <summary>
	/// Fizzle: .opendoor -- opens (or closes) a door next to you.
	/// Tries the tile you are facing first, like the client's Open Door macro,
	/// then the nearest door within Range tiles (3, one more than double-clicking allows).
	/// </summary>
	public class OpenDoorCommand
	{
		/// <summary>How far away a door can be when you are not facing it.</summary>
		public static int Range = 3;

		public static void Initialize()
		{
			CommandSystem.Register( "OpenDoor", AccessLevel.Player, new CommandEventHandler( OpenDoor_OnCommand ) );
		}

		[Usage( "OpenDoor" )]
		[Description( "Opens or closes the door you are facing, or the nearest door next to you." )]
		public static void OpenDoor_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( m.Map == null || m.Map == Map.Internal )
				return;

			if ( !m.CheckAlive() )
				return;

			BaseDoor door = FindFacingDoor( m );

			if ( door == null )
				door = FindNearestDoor( m );

			if ( door == null )
			{
				m.SendMessage( "There is no door nearby." );
				return;
			}

			// Use() directly: the door's double-click stops players past 2 tiles.
			// Locks, keys and house access are all checked inside Use().
			door.Use( m );
		}

		private static bool CanReach( Mobile m, Item item )
		{
			return ( item.Z + item.ItemData.Height ) > m.Z && ( m.Z + 16 ) > item.Z && m.CanSee( item ) && m.InLOS( item );
		}

		/// <summary>The door on the tile in front of you (same check as the Open Door macro).</summary>
		private static BaseDoor FindFacingDoor( Mobile m )
		{
			int x = m.X, y = m.Y;

			switch ( m.Direction & Direction.Mask )
			{
				case Direction.North:      --y; break;
				case Direction.Right: ++x; --y; break;
				case Direction.East:  ++x;      break;
				case Direction.Down:  ++x; ++y; break;
				case Direction.South:      ++y; break;
				case Direction.Left:  --x; ++y; break;
				case Direction.West:  --x;      break;
				case Direction.Up:    --x; --y; break;
			}

			BaseDoor found = null;
			IPooledEnumerable eable = m.Map.GetItemsInRange( new Point3D( x, y, m.Z ), 0 );

			foreach ( Item item in eable )
			{
				BaseDoor door = item as BaseDoor;

				if ( door != null && door.X == x && door.Y == y && CanReach( m, door ) )
				{
					found = door;
					break;
				}
			}

			eable.Free();
			return found;
		}

		/// <summary>The closest reachable door within Range tiles.</summary>
		private static BaseDoor FindNearestDoor( Mobile m )
		{
			BaseDoor best = null;
			double bestDist = Double.MaxValue;
			IPooledEnumerable eable = m.GetItemsInRange( Range );

			foreach ( Item item in eable )
			{
				BaseDoor door = item as BaseDoor;

				if ( door == null || !CanReach( m, door ) )
					continue;

				double dist = m.GetDistanceToSqrt( door );

				if ( dist < bestDist )
				{
					best = door;
					bestDist = dist;
				}
			}

			eable.Free();
			return best;
		}
	}
}
