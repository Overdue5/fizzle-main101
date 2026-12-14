using System;
using System.Collections.Generic;
using System.Text;
using Server;
using Server.Items;

namespace Server.Custom.LOS
{
	/// <summary>
	/// One registered graphic. Every static AND every item in the world using this
	/// ItemID blocks sight, on every facet, without its real tile height being
	/// touched -- add a counter once and all counters everywhere block.
	/// </summary>
	public class LOSTileEntry
	{
		private int m_ItemID;
		private int m_BlockHeight;
		private bool m_Active;
		private bool m_IncludeStatics;
		private bool m_IncludeItems;
		private string m_Note;

		public int ItemID { get { return m_ItemID; } }

		/// <summary>Sight height in Z units. A wall is about 20. Only sight uses this.</summary>
		public int BlockHeight
		{
			get { return m_BlockHeight; }
			set { m_BlockHeight = Math.Max( 1, Math.Min( 200, value ) ); }
		}

		public bool Active
		{
			get { return m_Active; }
			set { m_Active = value; }
		}

		/// <summary>Map statics with this graphic block sight.</summary>
		public bool IncludeStatics
		{
			get { return m_IncludeStatics; }
			set { m_IncludeStatics = value; LOSTiles.Refresh(); }
		}

		/// <summary>Placed items with this graphic block sight.</summary>
		public bool IncludeItems
		{
			get { return m_IncludeItems; }
			set { m_IncludeItems = value; LOSTiles.Refresh(); }
		}

		public string Note
		{
			get { return m_Note; }
			set { m_Note = value == null ? String.Empty : value; }
		}

		/// <summary>Name straight out of tiledata, e.g. "counter".</summary>
		public string TileName
		{
			get
			{
				if ( m_ItemID < 0 || m_ItemID > TileData.MaxItemValue )
					return "?";

				string name = TileData.ItemTable[m_ItemID].Name;

				return String.IsNullOrEmpty( name ) ? "(unnamed)" : name;
			}
		}

		/// <summary>The real tile height, shown for reference. This system never changes it.</summary>
		public int RealHeight
		{
			get
			{
				if ( m_ItemID < 0 || m_ItemID > TileData.MaxItemValue )
					return 0;

				return TileData.ItemTable[m_ItemID].CalcHeight;
			}
		}

		public LOSTileEntry( int itemID, int blockHeight )
		{
			m_ItemID = itemID;
			m_BlockHeight = Math.Max( 1, Math.Min( 200, blockHeight ) );
			m_Active = true;
			m_IncludeStatics = true;
			m_IncludeItems = true;
			m_Note = String.Empty;
		}

		public LOSTileEntry( GenericReader reader )
		{
			int version = reader.ReadInt();

			m_ItemID = reader.ReadInt();
			m_BlockHeight = reader.ReadInt();
			m_Active = reader.ReadBool();
			m_IncludeStatics = reader.ReadBool();
			m_IncludeItems = reader.ReadBool();
			m_Note = reader.ReadString();

			if ( m_BlockHeight < 1 )
				m_BlockHeight = LOSConfig.DefaultBlockHeight;

			if ( m_Note == null )
				m_Note = String.Empty;
		}

		public void Serialize( GenericWriter writer )
		{
			writer.Write( (int) 0 ); // version

			writer.Write( (int) m_ItemID );
			writer.Write( (int) m_BlockHeight );
			writer.Write( (bool) m_Active );
			writer.Write( (bool) m_IncludeStatics );
			writer.Write( (bool) m_IncludeItems );
			writer.Write( (string) m_Note );
		}
	}

	/// <summary>
	/// The registered graphics, keyed by ItemID. This is the list the gump shows and
	/// the list LOSCore tests every sight line against.
	/// </summary>
	public static class LOSTiles
	{
		private static readonly Dictionary<int, LOSTileEntry> m_Table = new Dictionary<int, LOSTileEntry>();
		private static readonly List<LOSTileEntry> m_List = new List<LOSTileEntry>();

		private static bool m_AnyStatics;
		private static bool m_AnyItems;

		/// <summary>Ordered list for the gump.</summary>
		public static List<LOSTileEntry> Entries { get { return m_List; } }

		public static int Count { get { return m_List.Count; } }

		/// <summary>Nothing registered -- sight tests can bail out immediately.</summary>
		public static bool IsEmpty { get { return m_List.Count == 0; } }

		/// <summary>At least one active entry covers map statics.</summary>
		public static bool AnyStatics { get { return m_AnyStatics; } }

		/// <summary>At least one active entry covers placed items.</summary>
		public static bool AnyItems { get { return m_AnyItems; } }

		/// <summary>Recomputes the two "is it even worth looking" flags.</summary>
		public static void Refresh()
		{
			m_AnyStatics = false;
			m_AnyItems = false;

			for ( int i = 0; i < m_List.Count; ++i )
			{
				LOSTileEntry e = m_List[i];

				if ( e == null || !e.Active )
					continue;

				if ( e.IncludeStatics )
					m_AnyStatics = true;

				if ( e.IncludeItems )
					m_AnyItems = true;
			}
		}

		/// <summary>The entry for a graphic, or null. Hot path -- keep it cheap.</summary>
		public static LOSTileEntry Lookup( int itemID )
		{
			if ( m_List.Count == 0 )
				return null;

			LOSTileEntry entry;

			if ( m_Table.TryGetValue( itemID & TileData.MaxItemValue, out entry ) )
				return entry;

			return null;
		}

		public static bool Contains( int itemID )
		{
			return ( Lookup( itemID ) != null );
		}

		/// <summary>Registers a graphic. Returns null when it was already listed.</summary>
		public static LOSTileEntry Add( int itemID, int blockHeight )
		{
			itemID &= TileData.MaxItemValue;

			if ( m_Table.ContainsKey( itemID ) )
				return null;

			LOSTileEntry entry = new LOSTileEntry( itemID, blockHeight );

			m_Table[itemID] = entry;
			m_List.Add( entry );

			Refresh();

			return entry;
		}

		public static void Add( LOSTileEntry entry )
		{
			if ( entry == null || m_Table.ContainsKey( entry.ItemID ) )
				return;

			m_Table[entry.ItemID] = entry;
			m_List.Add( entry );

			Refresh();
		}

		public static bool Remove( int itemID )
		{
			itemID &= TileData.MaxItemValue;

			LOSTileEntry entry;

			if ( !m_Table.TryGetValue( itemID, out entry ) )
				return false;

			m_Table.Remove( itemID );
			m_List.Remove( entry );

			Refresh();

			return true;
		}

		public static void Remove( LOSTileEntry entry )
		{
			if ( entry != null )
				Remove( entry.ItemID );
		}

		public static void Clear()
		{
			m_Table.Clear();
			m_List.Clear();

			Refresh();
		}

		/// <summary>Note put on every entry the Default button adds.</summary>
		public const string DefaultNote = "Sphere 0.55i default";

		/// <summary>
		/// Fizzle: is this graphic in the Sphere 0.55i default set? Doors, and anything
		/// tiledata marks impassable that is taller than 0 and not water -- walls, trees,
		/// rocks, tables, counters, chests, statues... Chairs and benches are left out,
		/// as in Sphere.
		/// </summary>
		public static bool IsSphereDefault( int itemID )
		{
			if ( itemID <= 0 || itemID > TileData.MaxItemValue || SphereLOS.IsChair( itemID ) )
				return false;

			ItemData id = TileData.ItemTable[itemID];

			if ( ( id.Flags & TileFlag.Door ) != 0 )
				return true;

			return ( id.Flags & TileFlag.Impassable ) != 0 && ( id.Flags & TileFlag.Wet ) == 0 && id.Height > 0;
		}

		/// <summary>
		/// Fizzle: empties the list and fills it with the Sphere 0.55i default set.
		/// Returns how many graphics were listed.
		/// </summary>
		public static int ResetToDefault()
		{
			m_Table.Clear();
			m_List.Clear();

			for ( int itemID = 1; itemID <= TileData.MaxItemValue; ++itemID )
			{
				if ( !IsSphereDefault( itemID ) )
					continue;

				LOSTileEntry entry = new LOSTileEntry( itemID, LOSConfig.DefaultBlockHeight );
				entry.Note = DefaultNote;

				m_Table[itemID] = entry;
				m_List.Add( entry );
			}

			Refresh();

			return m_List.Count;
		}

		/// <summary>
		/// Registers every graphic sharing a tiledata name -- "counter" catches all
		/// the counter pieces in one go, not just the one that was clicked.
		/// Returns how many were added.
		/// </summary>
		public static int AddByName( string name, int blockHeight )
		{
			if ( String.IsNullOrEmpty( name ) )
				return 0;

			name = name.Trim();

			int added = 0;
			int max = TileData.MaxItemValue;

			for ( int i = 0; i <= max; ++i )
			{
				string tileName = TileData.ItemTable[i].Name;

				if ( String.IsNullOrEmpty( tileName ) )
					continue;

				if ( Insensitive.Equals( tileName, name ) && Add( i, blockHeight ) != null )
					++added;
			}

			return added;
		}

		/// <summary>Registers a run of graphics, e.g. 0x0B4A to 0x0B4F. Returns how many were added.</summary>
		public static int AddRange( int fromID, int toID, int blockHeight )
		{
			if ( fromID > toID )
			{
				int swap = fromID;
				fromID = toID;
				toID = swap;
			}

			if ( fromID < 0 )
				fromID = 0;

			if ( toID > TileData.MaxItemValue )
				toID = TileData.MaxItemValue;

			int added = 0;

			for ( int i = fromID; i <= toID; ++i )
			{
				if ( Add( i, blockHeight ) != null )
					++added;
			}

			return added;
		}

		/// <summary>How many graphics share a tiledata name. Used to offer "add all of these".</summary>
		public static int CountByName( string name )
		{
			if ( String.IsNullOrEmpty( name ) )
				return 0;

			name = name.Trim();

			int count = 0;
			int max = TileData.MaxItemValue;

			for ( int i = 0; i <= max; ++i )
			{
				string tileName = TileData.ItemTable[i].Name;

				if ( !String.IsNullOrEmpty( tileName ) && Insensitive.Equals( tileName, name ) )
					++count;
			}

			return count;
		}

		#region Preview

		/// <summary>
		/// Flashes every static and item near the viewer that this entry covers, so
		/// staff can confirm at a glance what a graphic actually catches.
		/// Returns how many spots were shown.
		/// </summary>
		/// <summary>
		/// Fizzle: flashes every listed static and item around the mobile in one pass,
		/// one flash per tile (on the highest listed piece). Statics flash white,
		/// placed items gold. Returns how many tiles were marked.
		/// </summary>
		public static int PreviewAll( Mobile from, int radius )
		{
			if ( from == null || from.Map == null || from.Map == Map.Internal || m_List.Count == 0 )
				return 0;

			Map map = from.Map;
			int shown = 0;
			const int MaxEffects = 600;

			if ( m_AnyStatics )
			{
				for ( int x = from.X - radius; x <= from.X + radius && shown < MaxEffects; ++x )
				{
					for ( int y = from.Y - radius; y <= from.Y + radius && shown < MaxEffects; ++y )
					{
						StaticTile[] tiles = map.Tiles.GetStaticTiles( x, y, true );
						int topZ = int.MinValue;

						for ( int i = 0; i < tiles.Length; ++i )
						{
							LOSTileEntry e = Lookup( tiles[i].ID );

							if ( e == null || !e.Active || !e.IncludeStatics )
								continue;

							int z = tiles[i].Z + e.RealHeight;

							if ( z > topZ )
								topZ = z;
						}

						if ( topZ == int.MinValue )
							continue;

						Effects.SendLocationEffect( new Point3D( x, y, topZ ), map, 0x376A, 24, 10, 0, 0 );
						++shown;
					}
				}
			}

			if ( m_AnyItems && shown < MaxEffects )
			{
				IPooledEnumerable eable = map.GetItemsInRange( from.Location, radius );

				foreach ( Item item in eable )
				{
					if ( item == null || item.Deleted || item.Parent != null || !item.Visible )
						continue;

					LOSTileEntry e = Lookup( item.ItemID );

					if ( e == null || !e.Active || !e.IncludeItems )
						continue;

					Point3D p = item.GetWorldLocation();
					Effects.SendLocationEffect( new Point3D( p.X, p.Y, p.Z + e.RealHeight ), map, 0x376A, 24, 10, 0x35, 0 );

					if ( ++shown >= MaxEffects )
						break;
				}

				eable.Free();
			}

			return shown;
		}

		public static int Preview( Mobile from, LOSTileEntry entry, int radius )
		{
			if ( from == null || entry == null || from.Map == null || from.Map == Map.Internal )
				return 0;

			Map map = from.Map;
			int shown = 0;

			// A common graphic can cover hundreds of tiles; flashing all of them
			// would flood the client for no extra information.
			const int MaxEffects = 200;

			if ( entry.IncludeStatics )
			{
				for ( int x = from.X - radius; x <= from.X + radius && shown < MaxEffects; ++x )
				{
					for ( int y = from.Y - radius; y <= from.Y + radius && shown < MaxEffects; ++y )
					{
						StaticTile[] tiles = map.Tiles.GetStaticTiles( x, y, true );

						for ( int i = 0; i < tiles.Length; ++i )
						{
							if ( ( tiles[i].ID & TileData.MaxItemValue ) != entry.ItemID )
								continue;

							Effects.SendLocationEffect( new Point3D( x, y, tiles[i].Z ), map, 0x376A, 24, 10, 0, 0 );

							if ( ++shown >= MaxEffects )
								break;
						}
					}
				}
			}

			if ( entry.IncludeItems && shown < MaxEffects )
			{
				IPooledEnumerable eable = map.GetItemsInRange( from.Location, radius );

				foreach ( Item item in eable )
				{
					if ( item == null || item.Deleted || item.Parent != null )
						continue;

					if ( ( item.ItemID & TileData.MaxItemValue ) != entry.ItemID )
						continue;

					Effects.SendLocationEffect( item.GetWorldLocation(), map, 0x376A, 24, 10, 0x35, 0 );

					if ( ++shown >= MaxEffects )
						break;
				}

				eable.Free();
			}

			return shown;
		}

		#endregion

		#region Persistence

		/* The whole list is saved as one string rather than as a run of fields.
		 *
		 * A string is length prefixed, so however badly its contents are mangled --
		 * a half written save, a format change, a hand edit -- reading it consumes
		 * exactly the bytes it should and the rest of the world save is unaffected.
		 * A malformed entry costs that one graphic, not the entire world load.
		 */
		private const char EntrySeparator = '|';
		private const char FieldSeparator = ':';

		public static string ToBlob()
		{
			StringBuilder sb = new StringBuilder( m_List.Count * 24 );

			for ( int i = 0; i < m_List.Count; ++i )
			{
				LOSTileEntry e = m_List[i];

				if ( e == null )
					continue;

				if ( sb.Length > 0 )
					sb.Append( EntrySeparator );

				sb.Append( e.ItemID );
				sb.Append( FieldSeparator );
				sb.Append( e.BlockHeight );
				sb.Append( FieldSeparator );
				sb.Append( e.Active ? 1 : 0 );
				sb.Append( FieldSeparator );
				sb.Append( e.IncludeStatics ? 1 : 0 );
				sb.Append( FieldSeparator );
				sb.Append( e.IncludeItems ? 1 : 0 );
				sb.Append( FieldSeparator );
				sb.Append( Clean( e.Note ) );
			}

			return sb.ToString();
		}

		private static string Clean( string note )
		{
			if ( String.IsNullOrEmpty( note ) )
				return String.Empty;

			return note.Replace( EntrySeparator, '/' ).Replace( '\n', ' ' ).Replace( '\r', ' ' );
		}

		/// <summary>Rebuilds the list from a blob. Bad entries are skipped, not fatal.</summary>
		public static int FromBlob( string blob )
		{
			Clear();

			if ( String.IsNullOrEmpty( blob ) )
				return 0;

			string[] parts = blob.Split( EntrySeparator );
			int loaded = 0;

			for ( int i = 0; i < parts.Length; ++i )
			{
				if ( parts[i] == null || parts[i].Length == 0 )
					continue;

				try
				{
					// Note is last and may itself contain a colon, so cap the split.
					string[] f = parts[i].Split( new char[] { FieldSeparator }, 6 );

					if ( f.Length < 5 )
						continue;

					LOSTileEntry entry = new LOSTileEntry( Utility.ToInt32( f[0] ), Utility.ToInt32( f[1] ) );

					entry.Active = ( f[2] == "1" );
					entry.IncludeStatics = ( f[3] == "1" );
					entry.IncludeItems = ( f[4] == "1" );

					if ( f.Length > 5 )
						entry.Note = f[5];

					Add( entry );
					++loaded;
				}
				catch
				{
					// One unreadable graphic is not worth failing the load over.
				}
			}

			Refresh();

			return loaded;
		}

		public static void Serialize( GenericWriter writer )
		{
			writer.Write( (string) ToBlob() );
		}

		public static void Deserialize( GenericReader reader )
		{
			FromBlob( reader.ReadString() );
		}

		/// <summary>Reads the original field-by-field format written before version 1.</summary>
		public static void DeserializeLegacy( GenericReader reader )
		{
			Clear();

			int count = reader.ReadInt();

			for ( int i = 0; i < count; ++i )
				Add( new LOSTileEntry( reader ) );

			Refresh();
		}

		#endregion
	}

	/// <summary>
	/// Invisible carrier item that keeps the registered graphics in the world save.
	/// Created automatically on first run; there is only ever one.
	/// </summary>
	public class LOSPersistence : Item
	{
		private static LOSPersistence m_Instance;

		public static LOSPersistence Instance { get { return m_Instance; } }

		/// <summary>Runs after the world has loaded. Makes sure exactly one carrier exists.</summary>
		public static void Initialize()
		{
			if ( m_Instance == null || m_Instance.Deleted )
				new LOSPersistence();

			// Fizzle: once, the old hand-made list is replaced by the Sphere 0.55i default
			// set. After that the list is left alone (the Default button resets it).
			if ( !m_Instance.m_DefaultsApplied )
			{
				int count = LOSTiles.ResetToDefault();
				m_Instance.m_DefaultsApplied = true;
				Console.WriteLine( "LOS system: blocked graphics list set to the Sphere 0.55i default ({0} graphics).", count );
			}
		}

		/// <summary>True once the Sphere default list has been put in place.</summary>
		private bool m_DefaultsApplied;

		public override string DefaultName { get { return "LOS system persistence -- do not delete"; } }

		private LOSPersistence() : base( 1 )
		{
			m_Instance = this;

			Movable = false;
			Visible = false;

			MoveToWorld( Point3D.Zero, Map.Internal );
		}

		public LOSPersistence( Serial serial ) : base( serial )
		{
			// A second copy can only come from a bad merge or a duplicated save.
			if ( m_Instance == null || m_Instance.Deleted )
				m_Instance = this;
			else
				Timer.DelayCall( TimeSpan.Zero, new TimerCallback( Delete ) );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 2 ); // version

			writer.Write( (bool) m_DefaultsApplied );

			LOSTiles.Serialize( writer );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			switch ( version )
			{
				case 2:
				case 1:
				{
					if ( version >= 2 )
						m_DefaultsApplied = reader.ReadBool();

					/* One length prefixed string. Even if its contents are nonsense,
					 * the right number of bytes is consumed and the rest of the world
					 * still loads -- the list simply comes back empty or short.
					 */
					try
					{
						LOSTiles.Deserialize( reader );
					}
					catch ( Exception e )
					{
						Console.WriteLine( "LOS system: could not read the blocked graphics list ({0}). Starting with an empty list.", e.Message );
						LOSTiles.Clear();
					}

					break;
				}
				default:
				{
					LOSTiles.DeserializeLegacy( reader );
					break;
				}
			}

			Movable = false;
			Visible = false;
		}
	}
}
