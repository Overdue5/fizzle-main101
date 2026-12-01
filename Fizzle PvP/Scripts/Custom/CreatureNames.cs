using System;
using System.Text;

namespace Server.Mobiles
{
	/// <summary>
	/// Display names for creatures and NPCs.
	///
	/// Stock names are written the way a sentence would use them -- "a zombie",
	/// "an orc lord", "a dire wolf". On screen that reads badly: lowercase and
	/// carrying an article that belongs to a sentence, not to a label. This turns
	/// them into "Zombie", "Orc Lord", "Dire Wolf".
	///
	/// Only the displayed name changes. The stored value is untouched, so saves,
	/// spawners and anything matching on RawName all keep working.
	/// </summary>
	public static class CreatureNames
	{
		/// <summary>Set false to show names exactly as they are stored.</summary>
		public static bool Enabled = true;

		private static readonly string[] m_Articles = new string[]{ "a ", "an ", "the " };

		/* Small words that stay lowercase inside a name -- "Lord of the Dead"
		 * rather than "Lord Of The Dead". Never applied to the first word.
		 */
		private static readonly string[] m_MinorWords = new string[]
			{
				"a", "an", "and", "at", "by", "de", "for", "from", "in", "of",
				"on", "or", "the", "to", "upon", "with"
			};

		public static string Prettify( string name )
		{
			if ( !Enabled || name == null || name.Length == 0 )
				return name;

			name = StripArticle( name );

			return Capitalize( name );
		}

		public static string StripArticle( string name )
		{
			for ( int i = 0; i < m_Articles.Length; ++i )
			{
				string article = m_Articles[i];

				if ( name.Length > article.Length && name.StartsWith( article, StringComparison.OrdinalIgnoreCase ) )
					return name.Substring( article.Length );
			}

			return name;
		}

		/// <summary>
		/// Capitalises each word. A word that already carries a capital anywhere is
		/// left alone, so hand-written names such as "MacGregor" or "SirName" are
		/// not flattened.
		/// </summary>
		public static string Capitalize( string name )
		{
			StringBuilder builder = new StringBuilder( name.Length );

			int index = 0;
			bool first = true;

			while ( index < name.Length )
			{
				// Separators pass through as they are.
				if ( !Char.IsLetter( name[index] ) )
				{
					builder.Append( name[index] );
					++index;
					continue;
				}

				int start = index;

				while ( index < name.Length && ( Char.IsLetter( name[index] ) || name[index] == '\'' ) )
					++index;

				string word = name.Substring( start, index - start );

				builder.Append( CapitalizeWord( word, first ) );
				first = false;
			}

			return builder.ToString();
		}

		private static string CapitalizeWord( string word, bool first )
		{
			if ( word.Length == 0 )
				return word;

			// Already has a capital of its own -- leave it exactly as written.
			for ( int i = 0; i < word.Length; ++i )
			{
				if ( Char.IsUpper( word[i] ) )
					return word;
			}

			if ( !first && IsMinorWord( word ) )
				return word;

			return Char.ToUpper( word[0] ) + word.Substring( 1 );
		}

		private static bool IsMinorWord( string word )
		{
			for ( int i = 0; i < m_MinorWords.Length; ++i )
			{
				if ( String.Equals( word, m_MinorWords[i], StringComparison.OrdinalIgnoreCase ) )
					return true;
			}

			return false;
		}
	}
}
