using System;
using System.Collections.Generic;
using System.Text;
using Server;
using Server.Engines.Craft;
using Server.Items;
using Server.Menus.ItemLists;
using Server.Network;

namespace Server.Menus.ItemLists
{
	/// <summary>
	/// Old-style pre-AoS crafting menus, replacing CraftGump for every craft
	/// system -- blacksmithy, carpentry, alchemy, cooking, tailoring, tinkering,
	/// inscription, bowcraft and anything else built on CraftSystem.
	///
	/// Written against CraftSystem's own data (CraftGroups, CraftItems,
	/// CraftSubRes) rather than per-skill, so a single implementation covers
	/// every skill and any craft added later works with no extra code.
	/// </summary>
	public class CraftMenuHelper
	{
		public static bool Enabled = true;

		/// <summary>
		/// Entry point used everywhere CraftGump used to be sent. Falls back to
		/// the stock gump when disabled.
		/// </summary>
		public static void Send( Mobile from, CraftSystem system, BaseTool tool, object notice )
		{
			if ( from == null || system == null )
				return;

			if ( !Enabled )
			{
				from.SendGump( new Server.Engines.Craft.CraftGump( from, system, tool, notice ) );
				return;
			}

			ShowNotice( from, notice );

			/* Blacksmithy gets its own hand-built layout -- Repair / Smelt /
			 * Shields / Armor / Weapons plus the two Special entries -- rather
			 * than the craft system's own group names. Every other skill uses
			 * the generic group-driven menu.
			 */
			if ( system is DefBlacksmithy )
			{
				from.SendMenu( new BlacksmithMenu( from, system, tool ) );
				return;
			}

			from.SendMenu( new CraftCategoryMenu( from, system, tool ) );
		}

		/// <summary>
		/// CraftGump prints the result of the last attempt in its header. A menu
		/// has no header, so it goes overhead instead -- the notice may be a
		/// cliloc number, a plain string, or a TextDefinition.
		/// </summary>
		public static void ShowNotice( Mobile from, object notice )
		{
			if ( notice == null )
				return;

			if ( notice is int )
			{
				int number = (int)notice;

				if ( number > 0 )
					from.SendLocalizedMessage( number );
			}
			else if ( notice is string )
			{
				string text = (string)notice;

				if ( text.Length > 0 )
					from.SendMessage( text );
			}
			else if ( notice is TextDefinition )
			{
				TextDefinition def = (TextDefinition)notice;

				if ( def.Number > 0 )
					from.SendLocalizedMessage( def.Number );
				else if ( def.String != null && def.String.Length > 0 )
					from.SendMessage( def.String );
			}
		}

		/// <summary>
		/// Display name for a group/item that may be named by string or cliloc.
		/// Menus can only carry plain text, so cliloc numbers are resolved from
		/// the client string table rather than sent as "#1044014".
		/// </summary>
		public static string NameOf( int number, string text, string fallback )
		{
			if ( text != null && text.Length > 0 )
				return Titled( text );

			if ( number > 0 )
			{
				string looked = Server.Misc.Cliloc.LookupClean( number );

				if ( looked != null && looked.Length > 0 )
					return Titled( looked );
			}

			return Titled( fallback );
		}

		/// <summary>
		/// Menu rows are labels, not sentences, so they read as titles: "Refresh
		/// Potion", "Total Refresh", "Dagger". Most craft names come from clilocs
		/// written in lowercase, which looks wrong next to an icon.
		///
		/// Words already carrying a capital are left alone, so a heading such as
		/// "ALCHEMY MENU" is not reshaped, and small joining words stay lowercase.
		/// </summary>
		public static string Titled( string text )
		{
			if ( text == null || text.Length == 0 )
				return text;

			return Server.Mobiles.CreatureNames.Capitalize( text );
		}

		/// <summary>
		/// Turns a type name into something readable -- "PlateChest" becomes
		/// "Plate Chest". Used when a craftable has neither a usable string name
		/// nor a resolvable cliloc.
		/// </summary>
		public static string PrettyTypeName( Type type )
		{
			if ( type == null )
				return "Item";

			string name = type.Name;
			StringBuilder sb = new StringBuilder( name.Length + 8 );

			for ( int i = 0; i < name.Length; ++i )
			{
				if ( i > 0 && Char.IsUpper( name[i] ) && !Char.IsUpper( name[i - 1] ) )
					sb.Append( ' ' );

				sb.Append( name[i] );
			}

			return sb.ToString();
		}

		/// <summary>Icon for a craft entry: the item it produces.</summary>
		public static int IconOf( CraftItem item )
		{
			if ( item == null )
				return 0x14EF; // a scroll, as a neutral stand-in

			int itemID = CraftItem.ItemIDOf( item.ItemType );

			return ( itemID > 0 ? itemID : 0x14EF );
		}

		/// <summary>
		/// Checks a craft's materials before attempting it. When something is
		/// short it puts up the parchment scroll listing every requirement --
		/// the stock refusal is one line that names neither the material nor the
		/// amount -- and returns false so the craft is not attempted.
		/// </summary>
		public static bool CheckResources( Mobile from, CraftSystem system, BaseTool tool, CraftGroup group, CraftItem item, Type typeRes )
		{
			if ( from == null || system == null || item == null )
				return true;

			if ( item.HasRequirements( from, typeRes, system ) )
				return true;

			Server.Gumps.CraftRequirementsGump.Send( from, system, tool, group, item, typeRes );

			return false;
		}

		private static Dictionary<Type, int> m_Hues = new Dictionary<Type, int>();

		/// <summary>
		/// Default hue of a craftable, so a menu row shows it in the colour the
		/// finished item will actually be. Resolved once per type by making a
		/// throwaway instance, the same way CraftItem.ItemIDOf works, and cached.
		/// </summary>
		public static int HueOf( CraftItem item )
		{
			if ( item == null || item.ItemType == null )
				return 0;

			Type type = item.ItemType;

			int hue;

			if ( m_Hues.TryGetValue( type, out hue ) )
				return hue;

			Item instance = null;

			try { instance = Activator.CreateInstance( type ) as Item; } catch { }

			if ( instance != null )
			{
				hue = instance.Hue;
				instance.Delete();
			}

			m_Hues[type] = hue;

			return hue;
		}
	}

	/// <summary>Top level: the craft groups, plus a material entry when the system has one.</summary>
	public class CraftCategoryMenu : ItemListMenu
	{
		private Mobile m_From;
		private CraftSystem m_System;
		private BaseTool m_Tool;

		// Parallel to the menu entries: the group each row opens, or null for
		// the "choose material" row.
		private CraftGroup[] m_Groups;
		private bool m_HasMaterialRow;

		public CraftCategoryMenu( Mobile from, CraftSystem system, BaseTool tool )
			: base( TitleOf( system ), BuildEntries( system ) )
		{
			m_From = from;
			m_System = system;
			m_Tool = tool;
			m_HasMaterialRow = HasMaterials( system );

			m_Groups = new CraftGroup[system.CraftGroups.Count];

			for ( int i = 0; i < m_Groups.Length; ++i )
				m_Groups[i] = system.CraftGroups.GetAt( i );
		}

		private static string TitleOf( CraftSystem system )
		{
			string name = CraftMenuHelper.NameOf( system.GumpTitleNumber, system.GumpTitleString, "Craft Menu" );

			return name;
		}

		private static bool HasMaterials( CraftSystem system )
		{
			return ( system.CraftSubRes != null && system.CraftSubRes.Count > 0 );
		}

		private static ItemListEntry[] BuildEntries( CraftSystem system )
		{
			bool hasMaterialRow = HasMaterials( system );

			int count = system.CraftGroups.Count + ( hasMaterialRow ? 1 : 0 );

			ItemListEntry[] entries = new ItemListEntry[count];

			for ( int i = 0; i < system.CraftGroups.Count; ++i )
			{
				CraftGroup group = system.CraftGroups.GetAt( i );

				string name = CraftMenuHelper.NameOf( group.NameNumber, group.NameString, "Category" );

				// Show the first craftable in the group as the category icon.
				CraftItem first = ( group.CraftItems.Count > 0 ? group.CraftItems.GetAt( 0 ) : null );

				entries[i] = new ItemListEntry( name, CraftMenuHelper.IconOf( first ), CraftMenuHelper.HueOf( first ) );
			}

			if ( hasMaterialRow )
			{
				string matName = system.CraftSubRes.NameString;

				if ( matName == null || matName.Length == 0 )
					matName = "Choose Material";

				entries[count - 1] = new ItemListEntry( matName, 0x1BEF ); // ingot
			}

			return entries;
		}

		public override void OnResponse( NetState state, int index )
		{
			if ( m_From == null || index < 0 )
				return;

			if ( m_HasMaterialRow && index == m_Groups.Length )
			{
				/* An empty material list is a dead end -- the menu would open on
				 * nothing. Say so in chat instead and leave the player where they
				 * are.
				 */
				if ( !CraftMaterialMenu.HasAny( m_From, m_System ) )
				{
					m_From.SendMessage( "You don't have resources to craft with." );
					m_From.SendMenu( new CraftCategoryMenu( m_From, m_System, m_Tool ) );
					return;
				}

				m_From.SendMenu( new CraftMaterialMenu( m_From, m_System, m_Tool ) );
				return;
			}

			if ( index >= m_Groups.Length || m_Groups[index] == null )
				return;

			m_From.SendMenu( new CraftGroupMenu( m_From, m_System, m_Tool, m_Groups[index] ) );
		}

		public override void OnCancel( NetState state )
		{
		}
	}

	/// <summary>The craftables inside one group.</summary>
	public class CraftGroupMenu : ItemListMenu
	{
		private Mobile m_From;
		private CraftSystem m_System;
		private BaseTool m_Tool;
		private CraftGroup m_Group;

		public CraftGroupMenu( Mobile from, CraftSystem system, BaseTool tool, CraftGroup group )
			: base( CraftMenuHelper.NameOf( group.NameNumber, group.NameString, "Category" ), BuildEntries( group ) )
		{
			m_From = from;
			m_System = system;
			m_Tool = tool;
			m_Group = group;
		}

		private static ItemListEntry[] BuildEntries( CraftGroup group )
		{
			ItemListEntry[] entries = new ItemListEntry[group.CraftItems.Count];

			for ( int i = 0; i < group.CraftItems.Count; ++i )
			{
				CraftItem item = group.CraftItems.GetAt( i );

				string name = CraftMenuHelper.NameOf( item.NameNumber, item.NameString, CraftMenuHelper.PrettyTypeName( item.ItemType ) );

				entries[i] = new ItemListEntry( name, CraftMenuHelper.IconOf( item ), CraftMenuHelper.HueOf( item ) );
			}

			return entries;
		}

		public override void OnResponse( NetState state, int index )
		{
			if ( m_From == null || m_Group == null || index < 0 || index >= m_Group.CraftItems.Count )
				return;

			CraftItem item = m_Group.CraftItems.GetAt( index );

			if ( item == null )
				return;

			/* Resolve the chosen material the same way CraftGump does, from the
			 * player's saved context, so "choose material" sticks between crafts.
			 */
			CraftContext context = m_System.GetContext( m_From );

			Type typeRes = null;

			if ( context != null && m_System.CraftSubRes != null && m_System.CraftSubRes.Count > 0 )
			{
				int resIndex = context.LastResourceIndex;

				if ( resIndex >= 0 && resIndex < m_System.CraftSubRes.Count )
					typeRes = m_System.CraftSubRes.GetAt( resIndex ).ItemType;
			}

			// Show what is short rather than letting the craft fail on one vague line.
			if ( !CraftMenuHelper.CheckResources( m_From, m_System, m_Tool, m_Group, item, typeRes ) )
				return;

			item.Craft( m_From, m_System, typeRes, m_Tool );
		}

		public override void OnCancel( NetState state )
		{
			// Step back to the category list rather than closing outright.
			if ( m_From != null )
				m_From.SendMenu( new CraftCategoryMenu( m_From, m_System, m_Tool ) );
		}
	}

	/// <summary>Material picker -- ingot type, wood type, cloth type and so on.</summary>
	public class CraftMaterialMenu : ItemListMenu
	{
		private Mobile m_From;
		private CraftSystem m_System;
		private BaseTool m_Tool;

		// Row -> index into the system's CraftSubRes, since unavailable
		// materials are left out of the list entirely.
		private int[] m_Indices;

		public CraftMaterialMenu( Mobile from, CraftSystem system, BaseTool tool )
			: this( from, system, tool, Available( from, system ) )
		{
		}

		private CraftMaterialMenu( Mobile from, CraftSystem system, BaseTool tool, List<int> available )
			: base( TitleOf( system ), BuildEntries( system, available ) )
		{
			m_From = from;
			m_System = system;
			m_Tool = tool;
			m_Indices = available.ToArray();
		}

		private static string TitleOf( CraftSystem system )
		{
			string name = system.CraftSubRes.NameString;

			return ( name != null && name.Length > 0 ? name : "Choose Material" );
		}

		/// <summary>
		/// Which materials to offer: only the ones actually carried. Listing metals
		/// the player has never seen is just noise, and picking one only produces a
		/// "you have no ingots" refusal at the moment of crafting.
		///
		/// Returns indices into the system's CraftSubRes so the menu rows can be
		/// mapped back after the gaps are removed.
		/// </summary>
		public static List<int> Available( Mobile from, CraftSystem system )
		{
			List<int> list = new List<int>();

			if ( system == null || system.CraftSubRes == null )
				return list;

			Container pack = ( from == null ? null : from.Backpack );

			for ( int i = 0; i < system.CraftSubRes.Count; ++i )
			{
				CraftSubRes res = system.CraftSubRes.GetAt( i );

				if ( res == null || res.ItemType == null )
					continue;

				if ( pack != null && pack.GetAmount( res.ItemType, true ) > 0 )
					list.Add( i );
			}

			return list;
		}

		/// <summary>True when the player carries at least one usable material.</summary>
		public static bool HasAny( Mobile from, CraftSystem system )
		{
			return ( Available( from, system ).Count > 0 );
		}

		private static ItemListEntry[] BuildEntries( CraftSystem system, List<int> available )
		{
			ItemListEntry[] entries = new ItemListEntry[available.Count];

			for ( int i = 0; i < available.Count; ++i )
			{
				CraftSubRes res = system.CraftSubRes.GetAt( available[i] );

				/* Named from the ingot type rather than the craft system's cliloc.
				 * Those entries are shouted capitals with a bracketed slot the
				 * client fills in -- "VALORITE []" -- which is meaningless in a
				 * plain list. The type name reads "Valorite Ingot".
				 */
				string name = CraftMenuHelper.PrettyTypeName( res.ItemType );

				int itemID = CraftItem.ItemIDOf( res.ItemType );

				// Ingots are all the same graphic, so without the resource hue
				// every row in the list looks identical.
				int hue = CraftResources.GetHue( CraftResources.GetFromType( res.ItemType ) );

				entries[i] = new ItemListEntry( name, ( itemID > 0 ? itemID : 0x1BEF ), hue );
			}

			return entries;
		}

		public override void OnResponse( NetState state, int index )
		{
			if ( m_From == null || index < 0 || index >= m_Indices.Length )
				return;

			// Rows are only the materials carried, so map back to the real one.
			index = m_Indices[index];

			if ( index < 0 || index >= m_System.CraftSubRes.Count )
				return;

			CraftContext context = m_System.GetContext( m_From );

			if ( context != null )
				context.LastResourceIndex = index;

			CraftSubRes res = m_System.CraftSubRes.GetAt( index );

			m_From.SendMessage( "You will use {0}.", CraftMenuHelper.NameOf( res.NameNumber, res.NameString, "that material" ) );

			m_From.SendMenu( new CraftCategoryMenu( m_From, m_System, m_Tool ) );
		}

		public override void OnCancel( NetState state )
		{
			if ( m_From != null )
				m_From.SendMenu( new CraftCategoryMenu( m_From, m_System, m_Tool ) );
		}
	}
}
