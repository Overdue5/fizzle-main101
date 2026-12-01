using System;
using Server;

namespace Server.Misc
{
	public class MapDefinitions
	{
		public static void Configure()
		{
			/* Here we configure all maps. Some notes:
			 * 
			 * 1) The first 32 maps are reserved for core use.
			 * 2) Map 0x7F is reserved for core use.
			 * 3) Map 0xFF is reserved for core use.
			 * 4) Changing or removing any predefined maps may cause server instability.
			 */

			/* T2A era, Felucca only.
			 *
			 * Every facet is season 1 (Summer), permanently. Stock RunUO puts
			 * Felucca on season 4 (Desolation), which is the post-Magincia-invasion
			 * look and does not belong in T2A. There is no season-cycling engine in
			 * this codebase -- Map.Season is set here at registration and never
			 * changes -- so this is the only place that needs touching.
			 *
			 * The other five facets are deliberately still registered. They are
			 * unreachable in-game (starting cities, moongates, the stuck menu and
			 * world decoration are all pinned to Felucca), but over 500 references
			 * to Map.Trammel / Map.Ilshenar / Map.Malas / Map.Tokuno across the
			 * script set would become null dereferences if they were removed.
			 * Leaving them registered costs nothing and keeps the server stable.
			 */
			RegisterMap( 0, 0, 0, 7168, 4096, 1, "Felucca",		MapRules.FeluccaRules );
			RegisterMap( 1, 1, 1, 7168, 4096, 1, "Trammel",		MapRules.TrammelRules );
			RegisterMap( 2, 2, 2, 2304, 1600, 1, "Ilshenar",	MapRules.TrammelRules );
			RegisterMap( 3, 3, 3, 2560, 2048, 1, "Malas",		MapRules.TrammelRules );
			RegisterMap( 4, 4, 4, 1448, 1448, 1, "Tokuno",		MapRules.TrammelRules );
			RegisterMap( 5, 5, 5, 1280, 4096, 1, "TerMur",		MapRules.TrammelRules );

			RegisterMap( 0x7F, 0x7F, 0x7F, Map.SectorSize, Map.SectorSize, 1, "Internal", MapRules.Internal );

			/* Example of registering a custom map:
			 * RegisterMap( 32, 0, 0, 6144, 4096, 3, "Iceland", MapRules.FeluccaRules );
			 * 
			 * Defined:
			 * RegisterMap( <index>, <mapID>, <fileIndex>, <width>, <height>, <season>, <name>, <rules> );
			 *  - <index> : An unreserved unique index for this map
			 *  - <mapID> : An identification number used in client communications. For any visible maps, this value must be from 0-5
			 *  - <fileIndex> : A file identification number. For any visible maps, this value must be from 0-5
			 *  - <width>, <height> : Size of the map (in tiles)
			 *  - <season> : Season of the map. 0 = Spring, 1 = Summer, 2 = Fall, 3 = Winter, 4 = Desolation
			 *  - <name> : Reference name for the map, used in props gump, get/set commands, region loading, etc
			 *  - <rules> : Rules and restrictions associated with the map. See documentation for details
			*/

			TileMatrixPatch.Enabled = false; // OSI Client Patch 6.0.0.0

			/* Must match the multi.mul that ships with the client in the data path.
			 * The data folder holds a 7.0.20.0 client, which is post-High Seas
			 * (7.0.9.0), so multi entries are 16 bytes wide and this must be true.
			 * Set it to false only if you swap in genuine T2A-era muls -- getting
			 * this wrong garbles every house, boat and other multi on the shard.
			 */
			MultiComponentList.PostHSFormat = true;
		}

		public static void RegisterMap( int mapIndex, int mapID, int fileIndex, int width, int height, int season, string name, MapRules rules )
		{
			Map newMap = new Map( mapID, mapIndex, fileIndex, width, height, season, name, rules );

			Map.Maps[mapIndex] = newMap;
			Map.AllMaps.Add( newMap );
		}
	}
}