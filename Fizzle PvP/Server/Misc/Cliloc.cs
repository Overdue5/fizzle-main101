using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Server;

namespace Server.Misc
{
	/// <summary>
	/// Minimal reader for the client's cliloc.enu string table.
	///
	/// Gumps send cliloc numbers and let the client look them up, but the
	/// old-style item-list menus can only carry plain ASCII strings. Craft
	/// groups and craftables are almost all named by cliloc, so without this
	/// the crafting menus would read "#1044014" instead of "Ring Mail".
	///
	/// Loaded lazily from the UO data directory. If the file is missing every
	/// lookup simply returns null and callers fall back to their own naming.
	/// </summary>
	public static class Cliloc
	{
		private static Dictionary<int, string> m_Table;
		private static bool m_Loaded;

		public static string Lookup( int number )
		{
			if ( !m_Loaded )
				Load();

			if ( m_Table == null )
				return null;

			string result;

			return ( m_Table.TryGetValue( number, out result ) ? result : null );
		}

		/// <summary>Lookup with the tilde-delimited argument slots stripped.</summary>
		public static string LookupClean( int number )
		{
			string text = Lookup( number );

			if ( text == null )
				return null;

			/* Entries carry argument placeholders such as "~1_val~". Strip them
			 * so a menu row does not show markup.
			 */
			while ( true )
			{
				int open = text.IndexOf( '~' );

				if ( open < 0 )
					break;

				int close = text.IndexOf( '~', open + 1 );

				if ( close < 0 )
					break;

				text = text.Remove( open, close - open + 1 );
			}

			/* Some entries are wrapped in gump markup, e.g. 1044001 is
			 * "<CENTER>ALCHEMY MENU</CENTER>". A menu shows raw text, so the
			 * tags have to come off or they end up on screen.
			 */
			while ( true )
			{
				int open = text.IndexOf( '<' );

				if ( open < 0 )
					break;

				int close = text.IndexOf( '>', open + 1 );

				if ( close < 0 )
					break;

				text = text.Remove( open, close - open + 1 );
			}

			return text.Trim();
		}

		/// <summary>
		/// Resolves an entry and fills in its argument slots, the way the client
		/// would. Arguments are tab separated and positional: the first fills
		/// "~1_...~", the second "~2_...~", and so on.
		///
		/// An argument may itself be a cliloc reference written as "#1044014",
		/// which is how nested names arrive -- so those are looked up in turn.
		///
		/// Returns null when the entry is unknown, so callers can fall back to
		/// letting the client do the lookup.
		/// </summary>
		public static string Format( int number, string args )
		{
			string text = Lookup( number );

			if ( text == null )
				return null;

			if ( args == null || args.Length == 0 )
				return LookupClean( number );

			string[] values = args.Split( '\t' );

			for ( int i = 0; i < values.Length; ++i )
			{
				string value = Resolve( values[i] );

				/* A slot can appear more than once in an entry. Search forward from
				 * the end of each replacement so a value containing a tilde cannot
				 * send this round in circles.
				 */
				int from = 0;

				while ( from < text.Length )
				{
					int slot = FindSlot( text, i + 1, from );

					if ( slot < 0 )
						break;

					int close = text.IndexOf( '~', slot + 1 );

					if ( close < 0 )
						break;

					text = text.Remove( slot, close - slot + 1 ).Insert( slot, value );
					from = slot + value.Length;
				}
			}

			// Any slot the caller did not supply is dropped rather than shown raw.
			return StripSlots( text ).Trim();
		}

		/// <summary>Expands a "#1044014" style argument into its entry text.</summary>
		public static string Resolve( string argument )
		{
			if ( argument == null || argument.Length < 2 || argument[0] != '#' )
				return ( argument == null ? String.Empty : argument );

			int number;

			if ( !Int32.TryParse( argument.Substring( 1 ), out number ) )
				return argument;

			string text = LookupClean( number );

			return ( text == null ? argument : text );
		}

		/// <summary>Index of the "~N_...~" slot for the given position, or -1.</summary>
		private static int FindSlot( string text, int position, int startIndex )
		{
			if ( startIndex < 0 || startIndex >= text.Length )
				return -1;

			string prefix = String.Concat( "~", position.ToString(), "_" );

			return text.IndexOf( prefix, startIndex, StringComparison.Ordinal );
		}

		private static string StripSlots( string text )
		{
			while ( true )
			{
				int open = text.IndexOf( '~' );

				if ( open < 0 )
					break;

				int close = text.IndexOf( '~', open + 1 );

				if ( close < 0 )
					break;

				text = text.Remove( open, close - open + 1 );
			}

			return text;
		}

		private static void Load()
		{
			m_Loaded = true;

			try
			{
				string path = Core.FindDataFile( "cliloc.enu" );

				if ( path == null || !File.Exists( path ) )
				{
					Console.WriteLine( "Cliloc: cliloc.enu not found; menus will fall back to generated names." );
					return;
				}

				Dictionary<int, string> table = new Dictionary<int, string>();

				using ( FileStream fs = new FileStream( path, FileMode.Open, FileAccess.Read, FileShare.Read ) )
				using ( BinaryReader bin = new BinaryReader( fs ) )
				{
					// 6 byte header: int32 then int16, both ignored.
					bin.ReadInt32();
					bin.ReadInt16();

					while ( fs.Position < fs.Length )
					{
						int number = bin.ReadInt32();
						bin.ReadByte();							// flag
						int length = bin.ReadInt16();

						if ( length < 0 || fs.Position + length > fs.Length )
							break;

						byte[] buffer = bin.ReadBytes( length );

						table[number] = Encoding.UTF8.GetString( buffer );
					}
				}

				m_Table = table;

				Console.WriteLine( "Cliloc: loaded {0} entries.", table.Count );
			}
			catch ( Exception e )
			{
				m_Table = null;
				Console.WriteLine( "Cliloc: failed to load cliloc.enu ({0}).", e.Message );
			}
		}
	}
}
