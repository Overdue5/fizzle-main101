using System;
using Server;
using Server.Commands;
using Server.Targeting;

namespace Server.Custom
{
	/// <summary>
	/// [LandID - target the ground to see its land tile ID, name and whether
	/// house placement treats it as road. Handy for checking dirt spots.
	/// </summary>
	public static class LandIDCommand
	{
		public static void Initialize()
		{
			CommandSystem.Register( "LandID", AccessLevel.GameMaster, new CommandEventHandler( OnCommand ) );
		}

		[Usage( "LandID" )]
		[Description( "Target the ground to see its land tile ID." )]
		private static void OnCommand( CommandEventArgs e )
		{
			e.Mobile.SendMessage( "Target the ground." );
			e.Mobile.Target = new InternalTarget();
		}

		private class InternalTarget : Target
		{
			public InternalTarget() : base( -1, true, TargetFlags.None )
			{
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				IPoint3D p = targeted as IPoint3D;
				Map map = from.Map;

				if ( p == null || map == null || map == Map.Internal )
					return;

				LandTile land = map.Tiles.GetLandTile( p.X, p.Y );
				int id = land.ID & TileData.MaxLandValue;

				from.SendMessage( "Land tile at {0}, {1}: 0x{2:X4} ({3}) \"{4}\"", p.X, p.Y, id, id, TileData.LandTable[id].Name );
			}
		}
	}
}
