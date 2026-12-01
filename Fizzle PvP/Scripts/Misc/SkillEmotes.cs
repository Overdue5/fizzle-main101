using System;
using Server;
using Server.Engines.Craft;
using Server.Network;

namespace Server.Misc
{
	/// <summary>
	/// Fizzle: overhead emotes, in the dark red of monster names, that let
	/// everyone nearby see what a player is doing -- crafting, taming,
	/// poisoning and bandaging.
	///
	///     *You see Storm grinding the ginseng in her mortar*
	///     *You see Storm complete the potion*
	///     *You see Storm toss the failed potion away*
	/// </summary>
	public static class SkillEmotes
	{
		/// <summary>Sphere red, the same as monster and murderer names (Notoriety.Murderer).
		/// Sent as ASCII so it uses the shard font like every other label.</summary>
		public const int Hue = 0x26;

		/// <summary>Everyone, the player included, sees the same line.</summary>
		public static void Emote( Mobile m, string format, params object[] args )
		{
			if ( m == null || m.Deleted || m.Map == null || m.Map == Map.Internal )
				return;

			m.PublicOverheadMessage( MessageType.Emote, Hue, true, Star( format, args ) );
		}

		/// <summary>The player sees the first line ("You begin..."), everyone else the second ("You see Storm...").</summary>
		public static void EmoteSplit( Mobile m, string self, string others, params object[] args )
		{
			if ( m == null || m.Deleted || m.Map == null || m.Map == Map.Internal )
				return;

			m.LocalOverheadMessage( MessageType.Emote, Hue, true, Star( self, args ) );
			m.NonlocalOverheadMessage( MessageType.Emote, Hue, true, Star( others, args ) );
		}

		private static string Star( string format, object[] args )
		{
			return String.Concat( "*", String.Format( format, args ), "*" );
		}

		public static string His( Mobile m )
		{
			return ( m != null && m.Female ) ? "her" : "his";
		}

		/// <summary>"the mustang" from "a mustang".</summary>
		public static string The( string name )
		{
			if ( name == null || name.Length == 0 )
				return "it";

			return String.Concat( "the ", Plural.StripArticle( name.Trim() ) );
		}

		#region Crafting

		private static string Clean( string name, int number )
		{
			if ( name == null || name.Length == 0 )
				name = ( number > 0 ) ? Cliloc.LookupClean( number ) : null;

			if ( name == null || name.Length == 0 )
				return null;

			return Plural.StripArticle( name.Trim() ).ToLowerInvariant();
		}

		private static string CraftItemName( CraftItem item )
		{
			string name = ( item == null ) ? null : Clean( item.NameString, item.NameNumber );

			return name ?? "item";
		}

		private static string ResourceName( CraftItem item )
		{
			if ( item == null || item.Resources == null || item.Resources.Count == 0 )
				return "materials";

			CraftRes res = item.Resources.GetAt( 0 );
			string name = ( res == null ) ? null : Clean( res.NameString, res.NameNumber );

			return name ?? "materials";
		}

		/// <summary>
		/// Start / success / fail, each as { what the crafter sees, what others see }.
		/// {0} name, {1} his/her, {2} resource, {3} item.
		/// </summary>
		private static string[] Lines( CraftSystem system )
		{
			if ( system is DefAlchemy )
				return new string[]{
					"You begin grinding the {2} in your mortar", "You see {0} grinding the {2} in {1} mortar",
					"You complete the potion", "You see {0} complete the potion",
					"You toss the failed potion away", "You see {0} toss the failed potion away" };

			if ( system is DefBlacksmithy )
				return new string[]{
					"You begin hitting some {2} with your hammer", "You see {0} hitting some {2} with {1} hammer",
					"You have finished forging the {3}", "You see {0} finish forging the {3}",
					"You ruin the metal", "You see {0} ruin the metal" };

			if ( system is DefTinkering )
				return new string[]{
					"You begin tinkering with some {2}", "You see {0} tinkering with some {2}",
					"You have finished tinkering the {3}", "You see {0} finish tinkering the {3}",
					"You fumble and ruin the parts", "You see {0} fumble and ruin the parts" };

			if ( system is DefCarpentry )
				return new string[]{
					"You begin sawing and shaping some {2}", "You see {0} sawing and shaping some {2}",
					"You have finished building the {3}", "You see {0} finish building the {3}",
					"You split the wood", "You see {0} split the wood" };

			if ( system is DefTailoring )
				return new string[]{
					"You begin cutting and stitching some {2}", "You see {0} cutting and stitching some {2}",
					"You have finished sewing the {3}", "You see {0} finish sewing the {3}",
					"You tear the material", "You see {0} tear the material" };

			if ( system is DefBowFletching )
				return new string[]{
					"You begin carving some {2}", "You see {0} carving some {2}",
					"You have finished crafting the {3}", "You see {0} finish crafting the {3}",
					"You snap the wood", "You see {0} snap the wood" };

			if ( system is DefInscription )
				return new string[]{
					"You begin inscribing a scroll", "You see {0} inscribing a scroll",
					"You have finished inscribing the {3}", "You see {0} finish inscribing the {3}",
					"You smudge the ink and ruin the scroll", "You see {0} smudge the ink and ruin the scroll" };

			if ( system is DefCooking )
				return new string[]{
					"You begin preparing some {2}", "You see {0} preparing some {2}",
					"You have finished cooking the {3}", "You see {0} finish cooking the {3}",
					"You burn the food", "You see {0} burn the food" };

			if ( system is DefCartography )
				return new string[]{
					"You begin drawing a map", "You see {0} drawing a map",
					"You have finished drawing the {3}", "You see {0} finish drawing the {3}",
					"You ruin the map", "You see {0} ruin the map" };

			if ( system is DefGlassblowing )
				return new string[]{
					"You begin blowing some molten glass", "You see {0} blowing some molten glass",
					"You have finished blowing the {3}", "You see {0} finish blowing the {3}",
					"You shatter the glass", "You see {0} shatter the glass" };

			if ( system is DefMasonry )
				return new string[]{
					"You begin chiseling some {2}", "You see {0} chiseling some {2}",
					"You have finished carving the {3}", "You see {0} finish carving the {3}",
					"You crack the stone", "You see {0} crack the stone" };

			return new string[]{
				"You begin crafting the {3}", "You see {0} starting to craft the {3}",
				"You have finished crafting the {3}", "You see {0} finish crafting the {3}",
				"You fail to craft the {3}", "You see {0} fail to craft the {3}" };
		}

		private static void Craft( int step, Mobile from, CraftSystem system, CraftItem item )
		{
			if ( from == null )
				return;

			string[] lines = Lines( system );

			EmoteSplit( from, lines[step * 2], lines[step * 2 + 1], from.Name, His( from ), ResourceName( item ), CraftItemName( item ) );
		}

		public static void CraftStart( Mobile from, CraftSystem system, CraftItem item ) { Craft( 0, from, system, item ); }
		public static void CraftSuccess( Mobile from, CraftSystem system, CraftItem item ) { Craft( 1, from, system, item ); }
		public static void CraftFail( Mobile from, CraftSystem system, CraftItem item ) { Craft( 2, from, system, item ); }

		#endregion

		#region Taming and poisoning

		public static void TameStart( Mobile tamer, Mobile creature )
		{
			EmoteSplit( tamer, "You begin to tame {1}", "You see {0} begin to tame {1}", tamer.Name, The( creature.Name ) );
		}

		public static void TameSuccess( Mobile tamer, Mobile creature )
		{
			EmoteSplit( tamer, "You successfully tame {1}", "You see {0} successfully tame {1}", tamer.Name, The( creature.Name ) );
		}

		public static void TameFail( Mobile tamer, Mobile creature )
		{
			EmoteSplit( tamer, "You fail to tame {1}", "You see {0} fail to tame {1}", tamer.Name, The( creature.Name ) );
		}

		public static void PoisonSuccess( Mobile from, Item target )
		{
			EmoteSplit( from, "You apply the poison to the {1}", "You see {0} apply the poison to the {1}", from.Name, Server.Misc.ItemName.Bare( target ) );
		}

		public static void PoisonFail( Mobile from )
		{
			EmoteSplit( from, "You fail to apply the poison", "You see {0} fail to apply the poison", from.Name );
		}

		/// <summary>"some cake", "an apple": the tiledata article where there is one, else "some".</summary>
		public static string WithArticle( Item item )
		{
			string name = Server.Misc.ItemName.Bare( item );
			TileFlag flags = item.ItemData.Flags;

			if ( ( flags & TileFlag.ArticleAn ) != 0 )
				return String.Concat( "an ", name );

			if ( ( flags & TileFlag.ArticleA ) != 0 )
				return String.Concat( "a ", name );

			return String.Concat( "some ", name );
		}

		public static void Eat( Mobile from, Item food )
		{
			if ( from == null || food == null )
				return;

			EmoteSplit( from, "You begin to eat {1}", "You see {0} eat {1}", from.Name, WithArticle( food ) );
		}

		public static void BandageStart( Mobile healer )
		{
			EmoteSplit( healer, "You begin applying a bandage", "You see {0} applying a bandage", healer.Name );
		}

		public static void BandageFail( Mobile healer )
		{
			EmoteSplit( healer, "Your bandage fails", "You see {0}'s bandage fail", healer.Name );
		}

		#endregion
	}
}
