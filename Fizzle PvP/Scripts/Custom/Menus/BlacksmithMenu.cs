using System;
using System.Collections.Generic;
using Server;
using Server.Engines.Craft;
using Server.Items;
using Server.Menus.ItemLists;
using Server.Network;

namespace Server.Menus.ItemLists
{
	/// <summary>An item-list row that remembers which type it makes.</summary>
	public class ItemListEntryWithType : ItemListEntry
	{
		private Type m_ItemType;

		public Type ItemType{ get{ return m_ItemType; } }

		public ItemListEntryWithType( string name, Type itemType, int itemID ) : base( name, itemID )
		{
			m_ItemType = itemType;
		}

		public ItemListEntryWithType( string name, Type itemType, int itemID, int hue ) : base( name, itemID, hue )
		{
			m_ItemType = itemType;
		}
	}

	/// <summary>
	/// Blacksmithy top-level menu: Repair, Smelt, Shields, Armor, Weapons, and
	/// the two Special entries when the smith is carrying coloured ingots.
	///
	/// The category rows are fixed and hand-named, but the item lists underneath
	/// are read out of the craft system and filtered by skill and materials, so
	/// they stay correct if the craft list changes.
	/// </summary>
	public class BlacksmithMenu : ItemListMenu
	{
		private Mobile m_From;
		private CraftSystem m_System;
		private BaseTool m_Tool;
		private Category[] m_Categories;

		private enum Category
		{
			Repair,
			Smelt,
			Shields,
			Armor,
			Weapons,
			SpecialShields,
			SpecialArmor,
			SpecialWeapons
		}

		/// <summary>Coloured ingots, in the order the old smithing menu listed them.</summary>
		public static readonly Type[] SpecialIngots = new Type[]
			{
				typeof( DullCopperIngot ),
				typeof( ShadowIronIngot ),
				typeof( CopperIngot ),
				typeof( BronzeIngot ),
				typeof( GoldIngot ),
				typeof( SnowIngot ),
				typeof( AgapiteIngot ),
				typeof( VeriteIngot ),
				typeof( ValoriteIngot ),
				typeof( AcidIngot ),
				typeof( IceIngot ),
				typeof( BlackrockIngot ),
				typeof( FireIngot ),
				typeof( MithrilIngot ),
				typeof( BloodstoneIngot ),
				typeof( MoltenIngot ),
				typeof( BastileIngot ),
				typeof( EverboomIngot ),
				typeof( RunicSteelIngot ),
				typeof( TitansteelIngot ),
				typeof( SolariteIngot ),
				typeof( KryptoniteIngot ),
				typeof( AqualisIngot ),
				typeof( SacratusIngot ),
				typeof( SoulsteelIngot ),
				typeof( VoidIngot )
			};

		/// <summary>Hue of each entry in <see cref="SpecialIngots"/>, same order.</summary>
		public static readonly int[] SpecialHues = new int[]
			{
				0x973,	// Dull Copper
				0x966,	// Shadow Iron
				0x96D,	// Copper
				0x972,	// Bronze
				0x8A5,	// Gold
				1153,	// Snow
				0x979,	// Agapite
				0x89F,	// Verite
				0x8AB,	// Valorite
				1272,	// Acid
				1152,	// Ice
				1175,	// Blackrock
				1185,	// Fire
				1560,	// Mithril
				1398,	// Bloodstone
				2773,	// Molten
				1559,	// Bastile
				2281,	// Everboom
				2871,	// Runic Steel
				2825,	// Titansteel
				1593,	// Solarite
				2253,	// Kryptonite
				2073,	// Aqualis
				2974,	// Sacratus
				2930,	// Soulsteel
				2070	// Void
			};

		/// <summary>Art used for the special menus: a plate chest, a viking sword and a metal kite shield.</summary>
		public const int PlateChestID = 5141;
		public const int WeaponID = 0x13B9;  // viking sword
		public const int ShieldID = 0x1B74;  // metal kite shield

		/// <summary>Hue worn by every "special" row, so they read as a set.</summary>
		public const int SpecialHue = 2219;

		/// <summary>Ore hue for a coloured ingot type, or 0 for plain iron.</summary>
		public static int HueOfIngot( Type ingot )
		{
			for ( int i = 0; i < SpecialIngots.Length; ++i )
			{
				if ( SpecialIngots[i] == ingot )
					return SpecialHues[i];
			}

			return 0;
		}

		/// <summary>Ore name for a coloured ingot type -- "Shadow Iron" and so on.</summary>
		public static string NameOfIngot( Type ingot )
		{
			for ( int i = 0; i < SpecialIngots.Length; ++i )
			{
				if ( SpecialIngots[i] == ingot )
					return SpecialNamesPublic[i];
			}

			return null;
		}

		/// <summary>Coloured ingots the smith is actually carrying, in list order.</summary>
		public static Type[] CarriedSpecialIngots( Mobile from )
		{
			List<Type> list = new List<Type>();
			Container pack = ( from == null ? null : from.Backpack );

			if ( pack != null )
			{
				for ( int i = 0; i < SpecialIngots.Length; ++i )
				{
					if ( pack.FindItemByType( SpecialIngots[i] ) != null )
						list.Add( SpecialIngots[i] );
				}
			}

			return list.ToArray();
		}

		public static readonly string[] SpecialNamesPublic = new string[]
			{
				"Dull Copper",
				"Shadow Iron",
				"Copper",
				"Bronze",
				"Gold",
				"Snow",
				"Agapite",
				"Verite",
				"Valorite",
				"Acid",
				"Ice",
				"Blackrock",
				"Fire",
				"Mithril",
				"Bloodstone",
				"Molten",
				"Bastile",
				"Everboom",
				"Runic Steel",
				"Titansteel",
				"Solarite",
				"Kryptonite",
				"Aqualis",
				"Sacratus",
				"Soulsteel",
				"Void"
			};

		public BlacksmithMenu( Mobile from, CraftSystem system, BaseTool tool )
			: base( "BLACKSMITH MENU", BuildEntries( from ) )
		{
			m_From = from;
			m_System = system;
			m_Tool = tool;
			m_Categories = BuildCategories( from );
		}

		/* Every category is always listed, whatever is in the pack. The menus
		 * underneath still filter by skill and materials, so an empty-handed
		 * smith can browse but not craft.
		 */
		private static Category[] BuildCategories( Mobile from )
		{
			return new Category[]
				{
					Category.Repair,
					Category.Smelt,
					Category.Shields,
					Category.Armor,
					Category.Weapons,
					Category.SpecialShields,
					Category.SpecialArmor,
					Category.SpecialWeapons
				};
		}

		private static ItemListEntry[] BuildEntries( Mobile from )
		{
			Category[] cats = BuildCategories( from );

			ItemListEntry[] entries = new ItemListEntry[cats.Length];

			for ( int i = 0; i < cats.Length; ++i )
			{
				switch ( cats[i] )
				{
					case Category.Repair:			entries[i] = new ItemListEntry( "Repair", 4015 ); break;
					case Category.Smelt:			entries[i] = new ItemListEntry( "Smelt", 4017 ); break;
					case Category.Shields:			entries[i] = new ItemListEntry( "Shields", 7026 ); break;
					case Category.Armor:			entries[i] = new ItemListEntry( "Armor", 5141 ); break;
					case Category.Weapons:			entries[i] = new ItemListEntry( "Weapons", 5049 ); break;
					// Hued art sets the special rows apart from the plain ones.
					// The old 5384 had no art, so the client drew an empty slot.
					case Category.SpecialShields:	entries[i] = new ItemListEntry( "Special Shields", ShieldID, SpecialHue ); break;
					case Category.SpecialArmor:		entries[i] = new ItemListEntry( "Special Armor", PlateChestID, SpecialHue ); break;
					case Category.SpecialWeapons:	entries[i] = new ItemListEntry( "Special Weapon", WeaponID, SpecialHue ); break;
				}
			}

			return entries;
		}

		public override void OnResponse( NetState state, int index )
		{
			if ( m_From == null || index < 0 || index >= m_Categories.Length )
				return;

			switch ( m_Categories[index] )
			{
				case Category.Repair:
					Repair.Do( m_From, m_System, m_Tool );
					break;
				case Category.Smelt:
					Resmelt.Do( m_From, m_System, m_Tool );
					break;
				case Category.Shields:
					SmithItemMenu.Send( m_From, m_System, m_Tool, SmithItemMenu.Kind.Shield, null, "Select a shield to craft:" );
					break;
				case Category.Armor:
					SmithItemMenu.Send( m_From, m_System, m_Tool, SmithItemMenu.Kind.Armor, null, "Select armor to craft:" );
					break;
				case Category.Weapons:
					SmithItemMenu.Send( m_From, m_System, m_Tool, SmithItemMenu.Kind.Weapon, null, "Select a weapon to craft:" );
					break;
				case Category.SpecialShields:
					SmithMaterialMenu.Send( m_From, m_System, m_Tool, SmithItemMenu.Kind.Shield );
					break;
				case Category.SpecialArmor:
					SmithMaterialMenu.Send( m_From, m_System, m_Tool, SmithItemMenu.Kind.Armor );
					break;
				case Category.SpecialWeapons:
					SmithMaterialMenu.Send( m_From, m_System, m_Tool, SmithItemMenu.Kind.Weapon );
					break;
			}
		}

		public override void OnCancel( NetState state )
		{
		}
	}

	/// <summary>Pick which coloured ingot the special shield, armor or weapon is made from.</summary>
	public class SmithMaterialMenu : ItemListMenu
	{
		private Mobile m_From;
		private CraftSystem m_System;
		private BaseTool m_Tool;
		private SmithItemMenu.Kind m_Kind;
		private Type[] m_Types;

		public SmithMaterialMenu( Mobile from, CraftSystem system, BaseTool tool, SmithItemMenu.Kind kind )
			: base( TitleOf( kind ), BuildEntries( from, kind ) )
		{
			m_From = from;
			m_System = system;
			m_Tool = tool;
			m_Kind = kind;
			m_Types = BuildTypes( from );
		}

		private static string TitleOf( SmithItemMenu.Kind kind )
		{
			if ( kind == SmithItemMenu.Kind.Armor )
				return "Select a special armor material:";

			if ( kind == SmithItemMenu.Kind.Shield )
				return "Select a special shield material:";

			return "Select a special weapon material:";
		}

		/// <summary>
		/// Opens the material picker, or refuses when the smith is carrying no
		/// coloured ingots at all -- nothing special could be made from an empty
		/// pack, so the section does not open.
		/// </summary>
		public static void Send( Mobile from, CraftSystem system, BaseTool tool, SmithItemMenu.Kind kind )
		{
			if ( BuildTypes( from ).Length == 0 )
			{
				from.SendMessage( "You don't have the resources to craft with." );
				return;
			}

			from.SendMenu( new SmithMaterialMenu( from, system, tool, kind ) );
		}

		/// <summary>Only the coloured ingots actually in the pack are offered.</summary>
		private static Type[] BuildTypes( Mobile from )
		{
			return BlacksmithMenu.CarriedSpecialIngots( from );
		}

		private static ItemListEntry[] BuildEntries( Mobile from, SmithItemMenu.Kind kind )
		{
			Type[] types = BuildTypes( from );

			ItemListEntry[] entries = new ItemListEntry[types.Length];

			// One piece of art for the whole list -- plate chest, axe or shield --
			// recoloured to the ore it is made from.
			int icon;
			string suffix;

			if ( kind == SmithItemMenu.Kind.Armor )
			{
				icon = BlacksmithMenu.PlateChestID;
				suffix = " Armor";
			}
			else if ( kind == SmithItemMenu.Kind.Shield )
			{
				icon = BlacksmithMenu.ShieldID;
				suffix = " Shield";
			}
			else
			{
				icon = BlacksmithMenu.WeaponID;
				suffix = " Weapon";
			}

			for ( int i = 0; i < types.Length; ++i )
			{
				string name = "Special";
				int hue = 0;

				for ( int j = 0; j < BlacksmithMenu.SpecialIngots.Length; ++j )
				{
					if ( BlacksmithMenu.SpecialIngots[j] == types[i] )
					{
						name = BlacksmithMenu.SpecialNamesPublic[j];
						hue = BlacksmithMenu.SpecialHues[j];
						break;
					}
				}

				entries[i] = new ItemListEntryWithType( name + suffix, types[i], icon, hue );
			}

			return entries;
		}

		public override void OnResponse( NetState state, int index )
		{
			if ( m_From == null || index < 0 || index >= m_Types.Length )
				return;

			string title;

			if ( m_Kind == SmithItemMenu.Kind.Armor )
				title = "Select armor to craft:";
			else if ( m_Kind == SmithItemMenu.Kind.Shield )
				title = "Select a shield to craft:";
			else
				title = "Select a weapon to craft:";

			SmithItemMenu.Send( m_From, m_System, m_Tool, m_Kind, m_Types[index], title );
		}

		public override void OnCancel( NetState state )
		{
			if ( m_From != null )
				m_From.SendMenu( new BlacksmithMenu( m_From, m_System, m_Tool ) );
		}
	}

	/// <summary>
	/// The craftables of one kind, filtered to what the smith can actually make
	/// right now -- enough skill, and enough of the required resource.
	/// </summary>
	public class SmithItemMenu : ItemListMenu
	{
		public enum Kind
		{
			Shield,
			Armor,
			Weapon
		}

		private Mobile m_From;
		private CraftSystem m_System;
		private BaseTool m_Tool;
		private Kind m_Kind;
		private Type m_Resource;
		private CraftItem[] m_Items;

		/// <summary>
		/// Opens the list, or says so when nothing in it can be made. The list is
		/// already filtered by skill and materials, so an empty one means the
		/// smith is short of something -- better to say that than to show a menu
		/// with no rows in it.
		/// </summary>
		public static void Send( Mobile from, CraftSystem system, BaseTool tool, Kind kind, Type resource, string title )
		{
			if ( BuildItems( from, system, kind, resource ).Length == 0 )
			{
				from.SendMessage( "You do not have any resources to craft with." );
				return;
			}

			from.SendMenu( new SmithItemMenu( from, system, tool, kind, resource, title ) );
		}

		public SmithItemMenu( Mobile from, CraftSystem system, BaseTool tool, Kind kind, Type resource, string title )
			: base( title, BuildEntries( from, system, kind, resource ) )
		{
			m_From = from;
			m_System = system;
			m_Tool = tool;
			m_Kind = kind;
			m_Resource = resource;
			m_Items = BuildItems( from, system, kind, resource );
		}

		private static bool Matches( Kind kind, Type type )
		{
			if ( type == null )
				return false;

			if ( kind == Kind.Shield )
				return typeof( BaseShield ).IsAssignableFrom( type );

			if ( kind == Kind.Armor )
				return typeof( BaseArmor ).IsAssignableFrom( type ) && !typeof( BaseShield ).IsAssignableFrom( type );

			return typeof( BaseWeapon ).IsAssignableFrom( type );
		}

		/// <summary>Enough skill for at least one of the item's skill requirements.</summary>
		private static bool HasSkill( Mobile from, CraftItem item )
		{
			for ( int i = 0; i < item.Skills.Count; ++i )
			{
				CraftSkill skill = item.Skills.GetAt( i );

				if ( from.Skills[skill.SkillToMake].Value >= skill.MinSkill )
					return true;
			}

			return ( item.Skills.Count == 0 );
		}

		/// <summary>
		/// Enough materials. When a coloured ingot was chosen it is substituted
		/// for the item's iron requirement, matching how Craft resolves typeRes.
		/// </summary>
		private static bool HasResources( Mobile from, CraftItem item, Type resource )
		{
			Container pack = from.Backpack;

			if ( pack == null )
				return false;

			for ( int i = 0; i < item.Resources.Count; ++i )
			{
				CraftRes res = item.Resources.GetAt( i );

				Type need = res.ItemType;

				if ( resource != null && need == typeof( IronIngot ) )
					need = resource;

				if ( pack.GetAmount( need ) < res.Amount )
					return false;
			}

			return true;
		}

		private static CraftItem[] BuildItems( Mobile from, CraftSystem system, Kind kind, Type resource )
		{
			List<CraftItem> list = new List<CraftItem>();

			for ( int i = 0; i < system.CraftItems.Count; ++i )
			{
				CraftItem item = system.CraftItems.GetAt( i );

				if ( item == null || !Matches( kind, item.ItemType ) )
					continue;

				if ( !HasSkill( from, item ) || !HasResources( from, item, resource ) )
					continue;

				list.Add( item );
			}

			return list.ToArray();
		}

		private static ItemListEntry[] BuildEntries( Mobile from, CraftSystem system, Kind kind, Type resource )
		{
			CraftItem[] items = BuildItems( from, system, kind, resource );

			ItemListEntry[] entries = new ItemListEntry[items.Length];

			/* Inside a coloured-ingot section every row is shown in that ore's
			 * hue and named after it -- "Shadow Iron Tunic" rather than "Tunic".
			 */
			int hue = BlacksmithMenu.HueOfIngot( resource );
			string prefix = BlacksmithMenu.NameOfIngot( resource );

			for ( int i = 0; i < items.Length; ++i )
			{
				string name = CraftMenuHelper.NameOf( items[i].NameNumber, items[i].NameString, CraftMenuHelper.PrettyTypeName( items[i].ItemType ) );

				if ( prefix != null )
					name = prefix + " " + name;

				entries[i] = new ItemListEntryWithType( name, items[i].ItemType, CraftMenuHelper.IconOf( items[i] ), hue );
			}

			return entries;
		}

		public override void OnResponse( NetState state, int index )
		{
			if ( m_From == null || index < 0 || index >= m_Items.Length )
				return;

			CraftItem item = m_Items[index];

			if ( item == null )
			{
				m_From.SendMessage( "The selected item cannot be crafted." );
				return;
			}

			if ( !CraftMenuHelper.CheckResources( m_From, m_System, m_Tool, null, item, m_Resource ) )
				return;

			item.Craft( m_From, m_System, m_Resource, m_Tool );
		}

		public override void OnCancel( NetState state )
		{
			if ( m_From != null )
				m_From.SendMenu( new BlacksmithMenu( m_From, m_System, m_Tool ) );
		}
	}
}
