using System;
using System.Collections.Generic;
using System.Globalization;
using Server;

namespace Server.Misc
{
	/// <summary>
	/// Turns an item name and an amount into a natural label: 1 gives
	/// "empty bottle", 2 gives "2 empty bottles", 500 gives "500 empty bottles".
	///
	/// Used by Item.OnSingleClick, so it applies to every item in the world rather
	/// than being wired up per class.
	///
	/// Both directions are needed. Item names that come from tiledata (the
	/// 1020000 + ItemID cliloc range) are inconsistent about number: bottles are
	/// stored singular, ingots are stored plural. So a stack of 5 ingots has to be
	/// left alone rather than becoming "ingotses", and a single one has to be cut
	/// back to "ingot".
	///
	/// English pluralisation has no closed set of rules, so this is deliberately
	/// small: the regular endings are handled, and the words UO actually uses that
	/// break them are listed out. Anything unrecognised takes "+s", which is right
	/// far more often than not.
	/// </summary>
	public static class Plural
	{
		/// <summary>
		/// Words to leave exactly as they are in both directions -- same in
		/// singular and plural, inherently plural garments, or mass nouns.
		/// </summary>
		private static readonly HashSet<string> m_Unchanged = new HashSet<string>( StringComparer.OrdinalIgnoreCase )
			{
				// identical in both numbers
				"fish", "deer", "sheep", "swine", "moose", "series", "species",
				// garments and tools that have no singular
				"boots", "gloves", "gauntlets", "greaves", "leggings", "sandals",
				"shoes", "sabatons", "vambraces", "pants", "trousers", "breeches",
				"shears", "scissors", "tongs", "pliers", "bellows",
				// mass nouns
				"armor", "armour", "clothing", "wool", "flour", "wax", "water",
				"blood", "sand", "hair", "silk", "cotton", "leather", "gold",
				// reagents, which are measured rather than counted -- "500 nightshade",
				// not "500 nightshades". These are the head nouns, so "sulfurous ash"
				// and "blood moss" are covered by "ash" and "moss".
				"garlic", "ginseng", "nightshade", "ash", "moss", "bloodmoss",
				"brimstone", "obsidian", "bark", "resin", "pitch", "tar"
			};

		/// <summary>Singular to plural for words whose ending does not predict it.</summary>
		private static readonly Dictionary<string, string> m_Irregular = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase )
			{
				{ "man", "men" },
				{ "woman", "women" },
				{ "human", "humans" },
				{ "shaman", "shamans" },
				{ "talisman", "talismans" },
				{ "swordsman", "swordsmen" },
				{ "child", "children" },
				{ "ox", "oxen" },
				{ "tooth", "teeth" },
				{ "foot", "feet" },
				{ "goose", "geese" },
				{ "mouse", "mice" },
				{ "louse", "lice" },
				{ "die", "dice" },
				{ "cactus", "cacti" },
				{ "fungus", "fungi" },
				{ "staff", "staves" },
				{ "hoof", "hooves" }
			};

		/// <summary>Built from m_Irregular so the two can never drift apart.</summary>
		private static readonly Dictionary<string, string> m_IrregularReverse = BuildReverse();

		/// <summary>-f / -fe words that take -ves. Everything else keeps the f and takes -s.</summary>
		private static readonly HashSet<string> m_Ves = new HashSet<string>( StringComparer.OrdinalIgnoreCase )
			{
				"leaf", "loaf", "knife", "life", "wife", "half", "calf", "shelf",
				"thief", "wolf", "elf", "self", "sheaf"
			};

		/// <summary>-o words that take -oes rather than -os.</summary>
		private static readonly HashSet<string> m_Oes = new HashSet<string>( StringComparer.OrdinalIgnoreCase )
			{
				"potato", "tomato", "hero", "echo", "torpedo", "veto", "volcano"
			};

		private const string Vowels = "aeiou";

		private static Dictionary<string, string> BuildReverse()
		{
			Dictionary<string, string> reverse = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

			foreach ( KeyValuePair<string, string> pair in m_Irregular )
				reverse[pair.Value] = pair.Key;

			return reverse;
		}

		/// <summary>A whole number with thousands commas: 1000 gives "1,000", 25000 "25,000".</summary>
		public static string Number( int value )
		{
			return value.ToString( "#,0", CultureInfo.InvariantCulture );
		}

		/// <summary>
		/// The label for an item: the singular alone at one or fewer,
		/// "{amount} {plural}" above that.
		/// </summary>
		public static string Format( int amount, string name )
		{
			if ( name == null || name.Length == 0 )
				return ( amount > 1 ? Number( amount ) : String.Empty );

			if ( amount <= 1 )
				return Singularize( name );

			return String.Concat( Number( amount ), " ", Pluralize( name ) );
		}

		/// <summary>
		/// Pluralises a whole item name. Leading articles are dropped, since
		/// "2 a full spellbooks" is not what anyone wants, and the head noun of an
		/// "x of y" name is what gets inflected -- "suits of plate", not "suit of plates".
		/// </summary>
		public static string Pluralize( string name )
		{
			return Transform( name, true );
		}

		/// <summary>Reduces a name to its singular. Already-singular names are returned as-is.</summary>
		public static string Singularize( string name )
		{
			return Transform( name, false );
		}

		/// <summary>True if the head noun of the name is already in plural form.</summary>
		public static bool IsPlural( string name )
		{
			string word = HeadWord( name );

			return ( word != null && IsPluralWord( Trim( word ) ) );
		}

		private static string Transform( string name, bool toPlural )
		{
			if ( name == null || name.Length == 0 )
				return name;

			string working = name.Trim();

			// The article only makes sense on a singular, so drop it when going up.
			if ( toPlural )
				working = StripArticle( working );

			if ( working.Length == 0 )
				return working;

			/* "of" splits the head noun from its qualifier. Only the first one
			 * matters: "suit of plate armor of the wind" inflects "suit".
			 */
			int of = IndexOfWord( working, "of" );

			if ( of > 0 )
				return String.Concat( InflectLastWord( working.Substring( 0, of ).TrimEnd(), toPlural ), working.Substring( of - 1 ) );

			return InflectLastWord( working, toPlural );
		}

		/// <summary>Inflects the last word of a phrase, leaving any preceding words alone.</summary>
		private static string InflectLastWord( string phrase, bool toPlural )
		{
			int space = phrase.LastIndexOf( ' ' );

			string head = ( space < 0 ? String.Empty : phrase.Substring( 0, space + 1 ) );
			string word = ( space < 0 ? phrase : phrase.Substring( space + 1 ) );

			if ( word.Length == 0 )
				return phrase;

			/* Trailing punctuation, as in a name like "bandage)", would otherwise be
			 * treated as part of the ending. Split it off and put it back after.
			 */
			int end = word.Length;

			while ( end > 0 && !Char.IsLetter( word[end - 1] ) )
				--end;

			if ( end == 0 )
				return phrase;

			string suffix = word.Substring( end );
			string bare = word.Substring( 0, end );

			string result = ( toPlural ? ToPlural( bare ) : ToSingular( bare ) );

			return String.Concat( head, result, suffix );
		}

		private static string ToPlural( string word )
		{
			if ( m_Unchanged.Contains( word ) || IsPluralWord( word ) )
				return word;

			string irregular;

			if ( m_Irregular.TryGetValue( word, out irregular ) )
				return MatchCase( word, irregular );

			string lower = word.ToLowerInvariant();

			// -s, -x, -z, -ch, -sh all take -es: "glasses", "boxes", "torches", "dishes".
			if ( lower.EndsWith( "s" ) || lower.EndsWith( "x" ) || lower.EndsWith( "z" )
				|| lower.EndsWith( "ch" ) || lower.EndsWith( "sh" ) )
				return word + "es";

			// consonant + y becomes -ies: "berries", but "keys" keeps the y.
			if ( lower.EndsWith( "y" ) && word.Length > 1 && Vowels.IndexOf( lower[lower.Length - 2] ) < 0 )
				return word.Substring( 0, word.Length - 1 ) + "ies";

			if ( m_Ves.Contains( lower ) )
			{
				if ( lower.EndsWith( "fe" ) )
					return word.Substring( 0, word.Length - 2 ) + "ves";

				return word.Substring( 0, word.Length - 1 ) + "ves";
			}

			if ( lower.EndsWith( "o" ) && m_Oes.Contains( lower ) )
				return word + "es";

			return word + "s";
		}

		private static string ToSingular( string word )
		{
			if ( m_Unchanged.Contains( word ) || !IsPluralWord( word ) )
				return word;

			string irregular;

			if ( m_IrregularReverse.TryGetValue( word, out irregular ) )
				return MatchCase( word, irregular );

			string lower = word.ToLowerInvariant();

			if ( lower.EndsWith( "ies" ) && word.Length > 3 )
				return word.Substring( 0, word.Length - 3 ) + "y";

			if ( lower.EndsWith( "ves" ) && word.Length > 3 )
			{
				string stem = word.Substring( 0, word.Length - 3 );

				// knives -> knife, but leaves -> leaf.
				if ( m_Ves.Contains( stem + "fe" ) )
					return stem + "fe";

				return stem + "f";
			}

			if ( lower.EndsWith( "es" ) && word.Length > 2 )
			{
				string stem = word.Substring( 0, word.Length - 2 );
				string stemLower = stem.ToLowerInvariant();

				// Only -s/-x/-z/-ch/-sh stems took the extra e on the way up.
				if ( stemLower.EndsWith( "s" ) || stemLower.EndsWith( "x" ) || stemLower.EndsWith( "z" )
					|| stemLower.EndsWith( "ch" ) || stemLower.EndsWith( "sh" ) )
					return stem;

				if ( m_Oes.Contains( stemLower ) )
					return stem;
			}

			return word.Substring( 0, word.Length - 1 );
		}

		/// <summary>
		/// Whether a single word looks plural.
		///
		/// The useful signal is a trailing "s" that is not "ss": genuine singulars
		/// ending in s are almost all double-s in this game -- glass, cutlass,
		/// hourglass, moss. Latin-style "-us" singulars are covered by the
		/// irregular table, so they are excluded here too.
		/// </summary>
		private static bool IsPluralWord( string word )
		{
			if ( word == null || word.Length < 3 )
				return false;

			if ( m_Unchanged.Contains( word ) || m_IrregularReverse.ContainsKey( word ) )
				return true;

			if ( m_Irregular.ContainsKey( word ) )
				return false;

			string lower = word.ToLowerInvariant();

			if ( !lower.EndsWith( "s" ) )
				return false;

			return !( lower.EndsWith( "ss" ) || lower.EndsWith( "us" ) || lower.EndsWith( "is" ) );
		}

		/// <summary>The head noun of a name, ignoring any "of ..." qualifier.</summary>
		private static string HeadWord( string name )
		{
			if ( name == null || name.Length == 0 )
				return null;

			string working = StripArticle( name.Trim() );

			int of = IndexOfWord( working, "of" );

			if ( of > 0 )
				working = working.Substring( 0, of ).TrimEnd();

			int space = working.LastIndexOf( ' ' );

			return ( space < 0 ? working : working.Substring( space + 1 ) );
		}

		/// <summary>Strips any leading and trailing non-letters.</summary>
		private static string Trim( string word )
		{
			int start = 0;
			int end = word.Length;

			while ( start < end && !Char.IsLetter( word[start] ) )
				++start;

			while ( end > start && !Char.IsLetter( word[end - 1] ) )
				--end;

			return word.Substring( start, end - start );
		}

		/// <summary>Drops a leading "a ", "an " or "the ".</summary>
		public static string StripArticle( string name )
		{
			if ( name == null )
				return null;

			if ( name.StartsWith( "a ", StringComparison.OrdinalIgnoreCase ) )
				return name.Substring( 2 );

			if ( name.StartsWith( "an ", StringComparison.OrdinalIgnoreCase ) )
				return name.Substring( 3 );

			if ( name.StartsWith( "the ", StringComparison.OrdinalIgnoreCase ) )
				return name.Substring( 4 );

			return name;
		}

		/// <summary>Index of a standalone occurrence of <paramref name="word"/>, or -1.</summary>
		private static int IndexOfWord( string text, string word )
		{
			int index = 0;

			while ( index < text.Length )
			{
				int found = text.IndexOf( word, index, StringComparison.OrdinalIgnoreCase );

				if ( found < 0 )
					return -1;

				bool startOk = ( found > 0 && text[found - 1] == ' ' );
				bool endOk = ( found + word.Length < text.Length && text[found + word.Length] == ' ' );

				if ( startOk && endOk )
					return found;

				index = found + word.Length;
			}

			return -1;
		}

		/// <summary>Applies the casing of the original word to its replacement.</summary>
		private static string MatchCase( string original, string replacement )
		{
			if ( original.Length == 0 || !Char.IsUpper( original[0] ) )
				return replacement;

			return Char.ToUpperInvariant( replacement[0] ) + replacement.Substring( 1 );
		}
	}
}
