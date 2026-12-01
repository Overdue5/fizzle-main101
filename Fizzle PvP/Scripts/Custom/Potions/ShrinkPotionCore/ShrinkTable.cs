using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using Server;
using Server.Mobiles;

namespace Server.Custom.Shrink
{
	/// <summary>
	/// Which statue a creature turns into.
	///
	/// Mounts are matched on their mount graphic, which is the most reliable thing
	/// about them -- the figurine art used here is the same art the ethereal mounts
	/// use, so a shrunken horse looks like the horse figurine everyone knows.
	/// Everything else is matched on body value. Anything unlisted falls back to a
	/// deed, which is never pretty but is never wrong either.
	/// </summary>
	public static class ShrinkTable
	{
		public static int Fallback = 0x14F0; // a deed

		private static readonly Dictionary<int, int> m_ByMountItem = new Dictionary<int, int>();
		private static readonly Dictionary<int, int> m_ByBody = new Dictionary<int, int>();

		static ShrinkTable()
		{
			// Mount graphic -> figurine, taken from the ethereal mount definitions.
			RegisterMount( 0x3EAA, 0x20DD ); // horse
			RegisterMount( 0x3EAB, 0x20F6 ); // llama
			RegisterMount( 0x3EAC, 0x2135 ); // ostard
			RegisterMount( 0x3EAD, 0x2135 ); // ostard
			RegisterMount( 0x3EAF, 0x20DD ); // horse
			RegisterMount( 0x3EB0, 0x20DD ); // horse
			RegisterMount( 0x3EB1, 0x20DD ); // horse
			RegisterMount( 0x3EB2, 0x20DD ); // horse
			RegisterMount( 0x3EB3, 0x2135 ); // ostard
			RegisterMount( 0x3EB4, 0x2135 ); // ostard
			RegisterMount( 0x3EB5, 0x20F6 ); // llama
			RegisterMount( 0x3E9A, 0x2615 ); // ridgeback
			RegisterMount( 0x3E9B, 0x25CE ); // unicorn
			RegisterMount( 0x3E9C, 0x25A0 ); // ki-rin
			RegisterMount( 0x3E97, 0x260F ); // giant beetle
			RegisterMount( 0x3E98, 0x2619 ); // swamp dragon
			// Fizzle: nightmares used 0x20E1, which is the polar bear statue. 0x259C is the
			// Nightmare graphic shown in [add > Mobiles > Creatures > Animals > Mount.
			RegisterMount( 0x3EC5, 0x259C ); // nightmare
			RegisterMount( 0x3EA7, 0x259C ); // nightmare (body 0x74)
			RegisterMount( 0x3EA9, 0x259C ); // nightmare (body 0xB2)
			RegisterMount( 0x3EB7, 0x259C ); // nightmare (body 0xB3)
			RegisterMount( 0x3E91, 0x2D96 ); // cu sidhe
			RegisterMount( 0x3E94, 0x276A ); // hiryu
			RegisterMount( 0x3E90, 0x2D95 ); // reptalon
			RegisterMount( 0x3E92, 0x2D9C ); // dread warhorse

			// Body -> statuette, using the art the monster statuettes already use.
			RegisterBody( 0x01, 0x20DF ); // ogre
			RegisterBody( 0x02, 0x20D8 ); // ettin
			RegisterBody( 0x03, 0x20EC ); // zombie
			RegisterBody( 0x04, 0x20D9 ); // gargoyle
			RegisterBody( 0x09, 0x20D3 ); // daemon
			RegisterBody( 0x0E, 0x20D7 ); // earth elemental
			RegisterBody( 0x0F, 0x20F3 ); // fire elemental
			RegisterBody( 0x11, 0x20E0 ); // orc
			RegisterBody( 0x16, 0x20F4 ); // gazer
			RegisterBody( 0x18, 0x20F8 ); // lich
			RegisterBody( 0x1C, 0x25C4 ); // giant spider
			RegisterBody( 0x1D, 0x20F5 ); // gorilla
			RegisterBody( 0x21, 0x20DE ); // lizardman
			RegisterBody( 0x27, 0x20F9 ); // mongbat
			RegisterBody( 0x2A, 0x20E3 ); // ratman
			RegisterBody( 0x2F, 0x20FA ); // reaper
			RegisterBody( 0x32, 0x20E7 ); // skeleton
			RegisterBody( 0x33, 0x20E8 ); // slime
			RegisterBody( 0x36, 0x20E9 ); // troll
			RegisterBody( 0x3B, 0x20D6 ); // dragon
			RegisterBody( 0x3C, 0x20D6 ); // drake
			RegisterBody( 0xC9, 0x20DA ); // crocodile
			RegisterBody( 0xC8, 0x20DD ); // horse
			RegisterBody( 0xCC, 0x20DD ); // horse
			RegisterBody( 0xE2, 0x20DD ); // horse
			RegisterBody( 0xE4, 0x20DD ); // horse
			RegisterBody( 0xD8, 0x2103 ); // cow
			RegisterBody( 0xE7, 0x2103 ); // cow
			RegisterBody( 0xDC, 0x20F6 ); // llama
			RegisterBody( 0xDA, 0x2135 ); // ostard
			RegisterBody( 0xDB, 0x2135 ); // ostard
			RegisterBody( 0xD2, 0x2135 ); // ostard
			RegisterBody( 0xE1, 0x2122 ); // timber wolf
			RegisterBody( 0x19, 0x2122 ); // grey wolf
			RegisterBody( 0x17, 0x2122 ); // dire wolf
			RegisterBody( 0x74, 0x259C ); // nightmare
			RegisterBody( 0xB2, 0x259C ); // nightmare
			RegisterBody( 0xB3, 0x259C ); // nightmare
			RegisterBody( 0x7A, 0x25CE ); // unicorn
			RegisterBody( 0x84, 0x25A0 ); // ki-rin
		}

		public static void RegisterMount( int mountItemID, int statueID )
		{
			m_ByMountItem[mountItemID] = statueID;
		}

		public static void RegisterBody( int body, int statueID )
		{
			m_ByBody[body] = statueID;
		}

		/* Fizzle: the statue is the same graphic the [add menu shows for that
		 * creature (Data/objects.xml, the file CategorizedAddGump reads). The
		 * hand-made mount/body tables below are only used for creatures that
		 * file doesn't list.
		 */
		private static Dictionary<string, int> m_ByType;

		/// <summary>
		/// Fizzle: hand-picked statues that win over the [add menu graphic.
		/// Keyed by the creature's full type name.
		/// </summary>
		private static readonly Dictionary<string, int> m_Overrides = new Dictionary<string, int>()
		{
		};

		/// <summary>
		/// Fizzle: colour variants -- the statue follows the creature's body, so each
		/// horse colour and each ostard gets its matching statuette. Wins over everything.
		/// </summary>
		private static readonly Dictionary<int, int> m_BodyOverrides = new Dictionary<int, int>()
		{
			{ 0xE2, 0x211F }, // gray horse (mount 0x3EA0)
			{ 0xC8, 0x2124 }, // light brown horse (mount 0x3E9F)
			{ 0xE4, 0x2121 }, // brown horse (mount 0x3EA1)
			{ 0xCC, 0x2121 }, // dark brown horse (mount 0x3EA2) -- 8481, set by owner (0x2120 is light tan)
			{ 0xD2, 0x2135 }, // desert ostard
			{ 0xDA, 0x2136 }, // frenzied ostard
			{ 0xDB, 0x2137 }, // forest ostard
			{ 0xD9, 0x2122 }  // dog (8482)
		};

		private static void LoadAddMenuArt()
		{
			m_ByType = new Dictionary<string, int>();

			string path = Path.Combine( Core.BaseDirectory, Path.Combine( "Data", "objects.xml" ) );

			if ( !File.Exists( path ) )
				path = Path.Combine( "Data", "objects.xml" );

			if ( !File.Exists( path ) )
			{
				Console.WriteLine( "Shrink: Data/objects.xml not found, using the built-in statue table" );
				return;
			}

			try
			{
				XmlDocument doc = new XmlDocument();
				doc.Load( path );

				foreach ( XmlElement el in doc.GetElementsByTagName( "object" ) )
				{
					string type = el.GetAttribute( "type" );
					string gfx = el.GetAttribute( "gfx" );
					int id;

					if ( type.Length > 0 && int.TryParse( gfx, out id ) && id > 0 && !m_ByType.ContainsKey( type ) )
						m_ByType[type] = id;
				}
			}
			catch ( Exception e )
			{
				Console.WriteLine( "Shrink: could not read {0}: {1}", path, e.Message );
			}
		}

		/// <summary>Fizzle: the hand-picked statue for a body (colour variants, dog...), if there is one. Used by the polymorph menu too.</summary>
		public static bool TryGetBodyOverride( int body, out int statueID )
		{
			return m_BodyOverrides.TryGetValue( body, out statueID );
		}

		/// <summary>The [add menu graphic for this creature's type, or -1 if it has none.</summary>
		public static int LookupByType( BaseCreature bc )
		{
			if ( bc == null )
				return -1;

			int id;

			if ( m_BodyOverrides.TryGetValue( bc.Body.BodyID, out id ) )
				return id;

			if ( m_Overrides.TryGetValue( bc.GetType().FullName, out id ) )
				return id;

			if ( m_ByType == null )
				LoadAddMenuArt();

			if ( m_ByType.TryGetValue( bc.GetType().FullName, out id ) )
				return id;

			return -1;
		}

		/// <summary>
		/// Fizzle: the statue a shrunken creature of this type and body gets, worked
		/// out the same way as Lookup but without needing a live creature (used by
		/// the Summon Creature menu). -1 if there is none.
		/// </summary>
		public static int LookupStatue( Type type, int body )
		{
			int id;

			if ( m_BodyOverrides.TryGetValue( body, out id ) )
				return id;

			if ( type != null )
			{
				if ( m_Overrides.TryGetValue( type.FullName, out id ) )
					return id;

				if ( m_ByType == null )
					LoadAddMenuArt();

				if ( m_ByType.TryGetValue( type.FullName, out id ) )
					return id;
			}

			if ( m_ByBody.TryGetValue( body, out id ) )
				return id;

			return -1;
		}

		public static int Lookup( BaseCreature bc )
		{
			if ( bc == null )
				return Fallback;

			int id = LookupByType( bc );

			if ( id > 0 )
				return id;

			BaseMount mount = bc as BaseMount;

			if ( mount != null && m_ByMountItem.TryGetValue( mount.ItemID, out id ) )
				return id;

			if ( m_ByBody.TryGetValue( bc.Body.BodyID, out id ) )
				return id;

			return Fallback;
		}
	}
}
