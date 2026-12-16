using System;
using Server;
using Server.Commands;
using Server.Targeting;

namespace Server.Custom
{
	/// <summary>
	/// [MoveUp N / [MoveDown N - target an item in the world to nudge it up or
	/// down by N Z units. [MoveLeft N / [MoveRight N nudge it west or east by
	/// N tiles (X axis). N defaults to 1. Items inside containers are left alone.
	/// </summary>
	public static class MoveZCommand
	{
		public static void Initialize()
		{
			CommandSystem.Register( "MoveUp", AccessLevel.GameMaster, new CommandEventHandler( MoveUp_OnCommand ) );
			CommandSystem.Register( "MoveDown", AccessLevel.GameMaster, new CommandEventHandler( MoveDown_OnCommand ) );
			CommandSystem.Register( "MoveLeft", AccessLevel.GameMaster, new CommandEventHandler( MoveLeft_OnCommand ) );
			CommandSystem.Register( "MoveRight", AccessLevel.GameMaster, new CommandEventHandler( MoveRight_OnCommand ) );
		}

		[Usage( "MoveUp [amount]" )]
		[Description( "Target an item in the world to move it up by the given Z amount (default 1)." )]
		private static void MoveUp_OnCommand( CommandEventArgs e )
		{
			Begin( e, "MoveUp", "up", 0, 0, 1 );
		}

		[Usage( "MoveDown [amount]" )]
		[Description( "Target an item in the world to move it down by the given Z amount (default 1)." )]
		private static void MoveDown_OnCommand( CommandEventArgs e )
		{
			Begin( e, "MoveDown", "down", 0, 0, -1 );
		}

		[Usage( "MoveLeft [amount]" )]
		[Description( "Target an item in the world to move it west (X - amount) by the given number of tiles (default 1)." )]
		private static void MoveLeft_OnCommand( CommandEventArgs e )
		{
			Begin( e, "MoveLeft", "left", -1, 0, 0 );
		}

		[Usage( "MoveRight [amount]" )]
		[Description( "Target an item in the world to move it east (X + amount) by the given number of tiles (default 1)." )]
		private static void MoveRight_OnCommand( CommandEventArgs e )
		{
			Begin( e, "MoveRight", "right", 1, 0, 0 );
		}

		private static void Begin( CommandEventArgs e, string name, string dir, int dx, int dy, int dz )
		{
			int amount = 1;

			if ( e.Length > 1 || ( e.Length == 1 && ( !Int32.TryParse( e.GetString( 0 ), out amount ) || amount <= 0 ) ) )
			{
				e.Mobile.SendMessage( "Usage: {0}{1} [amount]  (amount is a whole number above 0, default 1)", CommandSystem.Prefix, name );
				return;
			}

			e.Mobile.SendMessage( "Target the item to move {0} {1}.", dir, amount );
			e.Mobile.Target = new InternalTarget( dx * amount, dy * amount, dz * amount );
		}

		private class InternalTarget : Target
		{
			private int m_DX, m_DY, m_DZ;

			public InternalTarget( int dx, int dy, int dz ) : base( -1, false, TargetFlags.None )
			{
				m_DX = dx;
				m_DY = dy;
				m_DZ = dz;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				Item item = targeted as Item;

				if ( item == null )
				{
					from.SendMessage( "That is not an item." );
					return;
				}

				if ( item.Parent != null )
				{
					from.SendMessage( "That item is inside a container or worn. Place it in the world first." );
					return;
				}

				Map map = item.Map;

				if ( map == null || map == Map.Internal )
				{
					from.SendMessage( "That item is not in the world." );
					return;
				}

				Point3D old = item.Location;
				Point3D loc = new Point3D( old.X + m_DX, old.Y + m_DY, old.Z + m_DZ );

				if ( loc.Z < -128 || loc.Z > 127 )
				{
					from.SendMessage( "That would put the item outside the Z range (-128 to 127)." );
					return;
				}

				if ( loc.X < 0 || loc.Y < 0 || loc.X >= map.Width || loc.Y >= map.Height )
				{
					from.SendMessage( "That would put the item off the edge of the map." );
					return;
				}

				CommandLogging.WriteLine( from, "{0} {1} moving {2} from {3} to {4}", from.AccessLevel, CommandLogging.Format( from ), CommandLogging.Format( item ), old, loc );

				item.Location = loc;
				from.SendMessage( "Item moved to {0}, {1}, {2}.", loc.X, loc.Y, loc.Z );
			}
		}
	}
}
