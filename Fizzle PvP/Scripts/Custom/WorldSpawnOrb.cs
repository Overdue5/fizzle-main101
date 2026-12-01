using System;
using System.Collections.Generic;
using System.Diagnostics;
using Server;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Items
{
	/// <summary>
	/// A blessed globe that loads WorldSpawns.xml and repopulates the world from it.
	///
	/// Double-clicking asks for confirmation first, because the file holds several
	/// thousand spawners and both the load and the respawn that follows it run on
	/// the main thread -- the server will visibly stall while it works.
	///
	/// Spawners are matched to existing ones by UniqueId, so using the orb a second
	/// time refreshes what is already down rather than laying a duplicate set on top.
	///
	/// Add one in game with:  [add worldspawnorb
	/// </summary>
	public class WorldSpawnOrb : Item
	{
		/// <summary>Who may use the orb. Loading spawn files reads from disk.</summary>
		public static AccessLevel RequiredAccess = AccessLevel.Administrator;

		private string m_SpawnFile;

		/* An absolute path is used as-is; a bare filename is looked for in the
		 * places listed by ResolvePath below.
		 */
		[CommandProperty( AccessLevel.Administrator )]
		public string SpawnFile
		{
			get { return m_SpawnFile; }
			set { m_SpawnFile = value; InvalidateProperties(); }
		}

		/// <summary>Force every spawner to fill immediately instead of waiting on its timer.</summary>
		[CommandProperty( AccessLevel.Administrator )]
		public bool RespawnAfterLoad { get; set; }

		[Constructable]
		public WorldSpawnOrb() : base( 0x1047 ) // globe
		{
			Name = "a world spawn orb";
			Hue = 0x48D;
			Weight = 3.0;
			LootType = LootType.Blessed;

			m_SpawnFile = "WorldSpawns.xml";
			RespawnAfterLoad = true;
		}

		public WorldSpawnOrb( Serial serial ) : base( serial )
		{
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );

			list.Add( 1060658, "Spawn file\t{0}", m_SpawnFile == null ? "(none)" : m_SpawnFile );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from == null || from.Deleted )
				return;

			if ( from.AccessLevel < RequiredAccess )
			{
				from.SendAsciiMessage( 0x22, "The orb does not answer to you." );
				return;
			}

			/* XmlSpawner gates its own disk commands behind DiskAccessLevel. Honour the
			 * same setting so raising it actually locks the orb down too.
			 */
			if ( from.AccessLevel < XmlSpawner.DiskAccessLevel )
			{
				from.SendAsciiMessage( 0x22, "You do not have rights to load spawn files from disk." );
				return;
			}

			if ( m_SpawnFile == null || m_SpawnFile.Length == 0 )
			{
				from.SendAsciiMessage( 0x22, "No spawn file is set on this orb." );
				return;
			}

			string path = ResolvePath( m_SpawnFile );

			if ( path == null )
			{
				from.SendAsciiMessage( 0x22, "Cannot find {0}. Looked in:", m_SpawnFile );

				foreach ( string candidate in CandidatePaths( m_SpawnFile ) )
					from.SendAsciiMessage( 0x22, "  {0}", candidate );

				return;
			}

			from.CloseGump( typeof( WarningGump ) );

			from.SendGump( new WarningGump( 1060637, 30720,
				String.Format(
					"You are about to load <b>{0}</b> and repopulate the world from it.<br><br>" +
					"Spawners with matching ids will be replaced, not duplicated.{1}<br><br>" +
					"The server will stall while this runs. Continue?",
					path,
					RespawnAfterLoad ? " Every spawner will then be forced to respawn immediately." : "" ),
				0xFFC000, 420, 280,
				new WarningGumpCallback( OnConfirm ), from ) );
		}

		private void OnConfirm( Mobile from, bool okay, object state )
		{
			if ( !okay || from == null || from.Deleted || Deleted )
				return;

			// Re-check on confirm; the gump could have sat open across a demotion.
			if ( from.AccessLevel < RequiredAccess || from.AccessLevel < XmlSpawner.DiskAccessLevel )
			{
				from.SendAsciiMessage( 0x22, "The orb does not answer to you." );
				return;
			}

			Load( from );
		}

		/// <summary>
		/// Everywhere the spawn file might reasonably live, in priority order.
		///
		/// The server does not run from the source tree -- it runs from the build
		/// output (Distribution\Release or \Debug), so Core.BaseDirectory is that
		/// folder. A spawn file sitting next to the .sln is therefore two levels up,
		/// which is why the parent directories are searched as well.
		/// </summary>
		private static List<string> CandidatePaths( string filename )
		{
			List<string> paths = new List<string>();

			if ( filename == null || filename.Length == 0 )
				return paths;

			if ( System.IO.Path.IsPathRooted( filename ) )
			{
				paths.Add( filename );
				return paths;
			}

			string baseDir = Core.BaseDirectory;

			// XmlSpawner's own convention first: the Spawns directory.
			paths.Add( System.IO.Path.Combine( baseDir, XmlSpawner.XmlSpawnDir, filename ) );

			// Then the running directory, then up towards the source tree root.
			string dir = baseDir;

			for ( int i = 0; i < 3 && dir != null; ++i )
			{
				paths.Add( System.IO.Path.Combine( dir, filename ) );

				System.IO.DirectoryInfo parent = System.IO.Directory.GetParent( dir );

				dir = ( parent == null ? null : parent.FullName );
			}

			return paths;
		}

		/// <summary>The first candidate that exists, or null.</summary>
		private static string ResolvePath( string filename )
		{
			foreach ( string candidate in CandidatePaths( filename ) )
			{
				if ( System.IO.File.Exists( candidate ) )
					return candidate;
			}

			return null;
		}

		public void Load( Mobile from )
		{
			string path = ResolvePath( m_SpawnFile );

			if ( path == null )
			{
				from.SendAsciiMessage( 0x22, "Cannot find {0}.", m_SpawnFile );
				return;
			}

			int maps = 0;
			int spawners = 0;

			Stopwatch sw = Stopwatch.StartNew();

			from.SendAsciiMessage( 0x35, "Loading {0}...", path );

			try
			{
				/* loadrelative false  -> spawners go to the coordinates recorded in the
				 *                        file rather than being placed around the user.
				 * loadnew      false  -> match on UniqueId and replace, so repeat uses
				 *                        do not duplicate the whole set.
				 */
				XmlSpawner.XmlLoadFromFile( path, String.Empty, from, false, 0, false, out maps, out spawners );
			}
			catch ( Exception e )
			{
				from.SendAsciiMessage( 0x22, "Load failed: {0}", e.Message );
				Console.WriteLine( "WorldSpawnOrb: error loading {0}: {1}", path, e );
				return;
			}

			sw.Stop();

			from.SendAsciiMessage( 0x35, "Loaded {0} spawner{1} across {2} map{3} in {4:F1} seconds.",
				spawners, spawners == 1 ? "" : "s",
				maps, maps == 1 ? "" : "s",
				sw.Elapsed.TotalSeconds );

			if ( RespawnAfterLoad )
				Respawn( from );
		}

		private static void Respawn( Mobile from )
		{
			/* Snapshot first. Respawning creates and deletes objects, and spawners can
			 * spawn items as well as mobiles, so World.Items is modified underneath us.
			 */
			List<XmlSpawner> list = new List<XmlSpawner>();

			foreach ( Item item in World.Items.Values )
			{
				XmlSpawner spawner = item as XmlSpawner;

				if ( spawner != null && !spawner.Deleted )
					list.Add( spawner );
			}

			int done = 0;
			int failed = 0;

			Stopwatch sw = Stopwatch.StartNew();

			for ( int i = 0; i < list.Count; ++i )
			{
				XmlSpawner spawner = list[i];

				if ( spawner.Deleted )
					continue;

				try
				{
					spawner.Respawn();
					++done;
				}
				catch ( Exception e )
				{
					++failed;
					Console.WriteLine( "WorldSpawnOrb: error respawning {0}: {1}", spawner.Serial, e );
				}
			}

			sw.Stop();

			from.SendAsciiMessage( 0x35, "Respawned {0} spawner{1} in {2:F1} seconds.{3}",
				done, done == 1 ? "" : "s", sw.Elapsed.TotalSeconds,
				failed > 0 ? String.Format( " {0} failed -- see the console.", failed ) : "" );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version

			writer.Write( (string) m_SpawnFile );
			writer.Write( (bool) RespawnAfterLoad );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			m_SpawnFile = reader.ReadString();
			RespawnAfterLoad = reader.ReadBool();

			if ( m_SpawnFile == null || m_SpawnFile.Length == 0 )
				m_SpawnFile = "WorldSpawns.xml";
		}
	}
}
