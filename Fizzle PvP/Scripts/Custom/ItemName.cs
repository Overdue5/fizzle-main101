using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Server;
using Server.Items;
using Server.Network;

namespace Server.Misc
{
	/// <summary>
	/// Composes the single-click label for equippable items.
	///
	/// Armour, weapons, clothing, wands and instruments used to answer a click
	/// with a DisplayEquipmentInfo packet (0xBF, sub-command 0x10). That packet
	/// carries cliloc numbers only -- the client looks them up and draws the whole
	/// block itself, in a hue and font the server has no say over. It is the one
	/// label on the shard that could not be restyled.
	///
	/// So the block is gone, and the same information goes out as ordinary ASCII
	/// labels, tags stacked above the name:
	///
	///     (exceptional)
	///     a bronze plate helm crafted by Gavin
	///
	/// The attribute cliloc numbers are exactly the ones the packet used to carry,
	/// resolved here instead of on the client, so the wording still matches what
	/// players saw before.
	/// </summary>
	public static class ItemName
	{
		/// <summary>Wraps the attribute line in brackets when true, leaves it bare otherwise.</summary>
		public static bool BracketAttributes = true;

		/// <summary>
		/// Fizzle: attribute numbers with no client cliloc. Negative so they can
		/// never collide with a real string table entry.
		/// </summary>
		public const int LegendaryVanquishingNumber = -1038021;
		public const int SilverNumber = -1038022;
		public const int GoldenNumber = -1038023;

		private static readonly Dictionary<int, string> m_CustomWords = new Dictionary<int, string>()
		{
			{ LegendaryVanquishingNumber, "legendary vanquishing" },
			{ SilverNumber, "silver" },
			{ GoldenNumber, "golden" }
		};

		/// <summary>
		/// Sends the composed label. Falls back to the plain name when the string
		/// table is unavailable, since without it none of the attribute numbers
		/// can be turned into words.
		/// </summary>
		public static void SendLabel( Item item, Mobile to, int nameNumber, Mobile crafter, IEnumerable attributes )
		{
			if ( item == null || to == null )
				return;

			/* Tags go out first so they stack above the name, matching what every
			 * non-equippable item does in Item.OnSingleClick:
			 *
			 *     (blessed)
			 *     (poison charges: 4)
			 *     a kryss (silver)
			 */
			if ( item.DisplayLootType )
				item.LabelLootTypeTo( to );

			/* The attributes are their own line too, directly above the name:
			 *
			 *     (blessed)
			 *     (exceptional)
			 *     a bronze platemail tunic crafted by Gavin
			 *
			 * which keeps the name itself readable however many tags an item picks
			 * up. The name line is composed without them.
			 */
			string tags = Describe( attributes );

			if ( tags.Length > 0 )
				item.LabelTo( to, BracketAttributes ? String.Concat( "(", tags, ")" ) : tags );

			/* Poison charges come last of the tags, directly under the attribute
			 * line, so a venomed exceptional blade reads:
			 *
			 *     (exceptional)
			 *     (poison charges: 5)
			 *     a kryss
			 */
			BaseWeapon weapon = item as BaseWeapon;

			if ( weapon != null )
				weapon.LabelPoisonChargesTo( to );

			string text = Compose( item, nameNumber, crafter, null );

			if ( text == null )
			{
				// No cliloc.enu -- let the item label itself the ordinary way.
				if ( item.Name != null )
					item.LabelTo( to, item.Name );
				else
					item.LabelTo( to, nameNumber );

				return;
			}

			item.LabelTo( to, text );
		}

		/// <summary>
		/// The item's plain name with no article, count or attributes -- "robe",
		/// "platemail tunic" -- for dropping into a sentence.
		/// </summary>
		public static string Bare( Item item )
		{
			if ( item == null )
				return "item";

			string name = item.Name;

			if ( name == null )
				name = Cliloc.LookupClean( item.LabelNumber );

			if ( name == null || name.Length == 0 )
				return "item";

			return Plural.StripArticle( name.Trim() );
		}

		/// <summary>The composed label, or null if the name could not be resolved.</summary>
		public static string Compose( Item item, int nameNumber, Mobile crafter, IEnumerable attributes )
		{
			if ( item == null )
				return null;

			string name = item.Name;

			if ( name == null )
			{
				name = Cliloc.LookupClean( nameNumber );

				if ( name == null || name.Length == 0 )
					return null;
			}

			/* The material goes in front of the name, before the article is worked
			 * out, so the result reads "a bronze platemail tunic" rather than
			 * "bronze a platemail tunic".
			 */
			string material = Material( item );

			if ( material != null )
				name = String.Concat( material, " ", name );

			StringBuilder builder = new StringBuilder( Plural.Format( item.Amount, name ) );

			if ( crafter != null && crafter.Name != null && crafter.Name.Length > 0 )
			{
				builder.Append( " crafted by " );
				builder.Append( crafter.Name );
			}

			string attrs = Describe( attributes );

			if ( attrs.Length > 0 )
			{
				if ( BracketAttributes )
				{
					builder.Append( " (" );
					builder.Append( attrs );
					builder.Append( ")" );
				}
				else
				{
					builder.Append( ", " );
					builder.Append( attrs );
				}
			}

			return builder.ToString();
		}

		/// <summary>
		/// The word that goes in front of a crafted item's name, or null when the
		/// item is made of the ordinary material for its kind. Iron plate is just
		/// "a platemail tunic"; bronze plate is "a bronze platemail tunic".
		///
		/// These are the same words the AoS tooltip uses in BaseArmor and
		/// BaseWeapon's AddNameProperty, spelled out here because that path never
		/// runs on a pre-AoS shard -- object property lists are switched off, so a
		/// click goes through OnSingleClick and lands in this file instead.
		/// </summary>
		public static string Material( Item item )
		{
			CraftResource resource = ResourceOf( item );

			if ( resource == CraftResource.None || CraftResources.IsStandard( resource ) )
				return null;

			switch ( resource )
			{
				case CraftResource.DullCopper:		return "dull copper";
				case CraftResource.ShadowIron:		return "shadow iron";
				case CraftResource.Copper:			return "copper";
				case CraftResource.Bronze:			return "bronze";
				case CraftResource.Gold:			return "golden";
				case CraftResource.Agapite:			return "agapite";
				case CraftResource.Verite:			return "verite";
				case CraftResource.Valorite:		return "valorite";
				case CraftResource.Blackrock:		return "blackrock";

				case CraftResource.SpinedLeather:	return "spined";
				case CraftResource.HornedLeather:	return "horned";
				case CraftResource.BarbedLeather:	return "barbed";

				case CraftResource.RedScales:		return "red";
				case CraftResource.YellowScales:	return "yellow";
				case CraftResource.BlackScales:		return "black";
				case CraftResource.GreenScales:		return "green";
				case CraftResource.WhiteScales:		return "white";
				case CraftResource.BlueScales:		return "blue";

				case CraftResource.OakWood:			return "oak";
				case CraftResource.AshWood:			return "ash";
				case CraftResource.YewWood:			return "yew";
				case CraftResource.Heartwood:		return "heartwood";
				case CraftResource.Bloodwood:		return "bloodwood";
				case CraftResource.Frostwood:		return "frostwood";
			}

			// Anything added later falls back on the resource's own name.
			string name = CraftResources.GetName( resource );

			return ( name == null || name.Length == 0 ) ? null : name.ToLowerInvariant();
		}

		/// <summary>The craft resource of any item that carries one.</summary>
		private static CraftResource ResourceOf( Item item )
		{
			if ( item is BaseArmor )
				return ( (BaseArmor) item ).Resource;

			if ( item is BaseWeapon )
				return ( (BaseWeapon) item ).Resource;

			if ( item is BaseClothing )
				return ( (BaseClothing) item ).Resource;

			return CraftResource.None;
		}

		/// <summary>
		/// Turns the equipment attributes into a comma separated phrase. An
		/// attribute carrying a charge count renders as "name: count", which is
		/// how poison charges and wand charges used to read.
		/// </summary>
		private static string Describe( IEnumerable attributes )
		{
			if ( attributes == null )
				return String.Empty;

			List<string> parts = new List<string>();

			foreach ( object entry in attributes )
			{
				EquipInfoAttribute attr = entry as EquipInfoAttribute;

				if ( attr == null )
					continue;

				string word;

				if ( !m_CustomWords.TryGetValue( attr.Number, out word ) )
					word = Cliloc.LookupClean( attr.Number );

				if ( word == null || word.Length == 0 )
					continue;

				word = word.ToLowerInvariant();

				if ( attr.Charges >= 0 )
					word = String.Concat( word, ": ", attr.Charges.ToString() );

				// Guard against a slayer title appearing twice on a dual-slayer weapon.
				if ( !parts.Contains( word ) )
					parts.Add( word );
			}

			return String.Join( ", ", parts.ToArray() );
		}
	}
}
