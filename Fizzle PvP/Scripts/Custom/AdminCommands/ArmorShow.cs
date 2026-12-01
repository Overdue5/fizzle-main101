using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Engines.Craft;
using Server.Items;
using Server.Menus.ItemLists;

namespace Server.Custom.AdminCommands
{
	/// <summary>
	/// A frozen, invulnerable male mannequin wearing a suit of armor. Purely a
	/// display piece -- it never moves, never fights and cannot be looted.
	/// </summary>
	public class ArmorDisplayMobile : Mobile
	{
		[Constructable]
		public ArmorDisplayMobile()
		{
			Body = 0x190; // male human
			Female = false;
			Hue = Utility.RandomSkinHue();
			HairItemID = 0x203B; // short hair
			HairHue = Utility.RandomHairHue();
			Direction = Direction.South;

			Blessed = true;
			Frozen = true;
			CantWalk = true;

			InitStats( 10, 10, 10 );
		}

		public ArmorDisplayMobile( Serial serial ) : base( serial )
		{
		}

		public override bool CanBeDamaged()
		{
			return false;
		}

		public override bool ShouldCheckStatTimers{ get{ return false; } }

		public override bool AllowEquipFrom( Mobile from )
		{
			return false;
		}

		/// <summary>Dresses the mannequin and locks the piece down on it.</summary>
		public void Wear( Item item )
		{
			if ( item == null )
				return;

			item.Movable = false;
			item.LootType = LootType.Blessed;

			AddItem( item );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			// Whatever the save held, these always hold true for a display piece.
			Blessed = true;
			Frozen = true;
			CantWalk = true;
		}
	}

	/// <summary>
	/// [ArmorShow -- lines up male mannequins wearing a full suit of every
	/// craftable smith armor set (ringmail, chainmail, platemail) in every
	/// mineable metal. One row per metal, weakest first; each is named with
	/// the suit's total armor rating. [ArmorClear removes them.
	/// </summary>
	public class ArmorShow
	{
		/// <summary>Mineable metals, weakest first. Iron leads as the baseline.</summary>
		private static CraftResource[] Ores{ get{ return Metals.Order; } }

		/// <summary>One full suit per column. Pieces a smith can't make are skipped.</summary>
		private static readonly string[] m_SetNames = new string[]{ "Ringmail", "Chainmail", "Platemail" };

		private static readonly Type[][] m_Sets = new Type[][]
			{
				new Type[]{ typeof( RingmailChest ), typeof( RingmailLegs ), typeof( RingmailArms ), typeof( RingmailGloves ) },
				new Type[]{ typeof( ChainChest ), typeof( ChainLegs ), typeof( ChainCoif ) },
				new Type[]{ typeof( PlateChest ), typeof( PlateLegs ), typeof( PlateArms ), typeof( PlateGloves ), typeof( PlateGorget ), typeof( PlateHelm ) }
			};

		/// <summary>Tiles between mannequins, and between one metal's row and the next.</summary>
		private const int ColumnSpacing = 2;
		private const int RowSpacing = 2;

		public static void Initialize()
		{
			CommandSystem.Register( "ArmorShow", AccessLevel.Administrator, new CommandEventHandler( ArmorShow_OnCommand ) );
			CommandSystem.Register( "ArmorClear", AccessLevel.Administrator, new CommandEventHandler( ArmorClear_OnCommand ) );
		}

		[Usage( "ArmorShow" )]
		[Description( "Lines up male mannequins in a full suit of each smith armor set, one row per mineable metal, named with the suit's AR. Clears any previous set first." )]
		public static void ArmorShow_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( from == null || from.Map == null || from.Map == Map.Internal )
				return;

			int removed = Clear();

			List<Type> craftable = GetCraftableArmor();

			Point3D start = from.Location;
			Map map = from.Map;
			CraftResource[] ores = Ores;
			int made = 0;

			for ( int row = 0; row < ores.Length; ++row )
			{
				CraftResource ore = ores[row];

				for ( int col = 0; col < m_Sets.Length; ++col )
				{
					ArmorDisplayMobile mob = new ArmorDisplayMobile();
					double ar = 0.0;
					int pieces = 0;

					for ( int i = 0; i < m_Sets[col].Length; ++i )
					{
						if ( !craftable.Contains( m_Sets[col][i] ) )
							continue;

						BaseArmor armor = Build( m_Sets[col][i], ore );

						if ( armor == null )
							continue;

						ar += armor.ArmorRatingScaled;
						mob.Wear( armor );
						++pieces;
					}

					if ( pieces == 0 )
					{
						mob.Delete();
						continue;
					}

					mob.Name = String.Format( "{0} {1} [AR {2}]", OreName( ore ), m_SetNames[col], (int)Math.Round( ar ) );

					Point3D loc = new Point3D( start.X + ( col * ColumnSpacing ), start.Y + ( row * RowSpacing ), start.Z );

					mob.MoveToWorld( loc, map );
					++made;
				}
			}

			if ( removed > 0 )
				from.SendMessage( "Cleared {0} old display{1}.", removed, removed == 1 ? "" : "s" );

			from.SendMessage( "Placed {0} armor displays -- {1} sets across {2} metals.", made, m_Sets.Length, ores.Length );
		}

		[Usage( "ArmorClear" )]
		[Description( "Deletes every armor display mannequin in the world." )]
		public static void ArmorClear_OnCommand( CommandEventArgs e )
		{
			int removed = Clear();

			if ( e.Mobile != null )
				e.Mobile.SendMessage( "Removed {0} armor display{1}.", removed, removed == 1 ? "" : "s" );
		}

		private static int Clear()
		{
			List<Mobile> doomed = new List<Mobile>();

			foreach ( Mobile m in World.Mobiles.Values )
			{
				if ( m is ArmorDisplayMobile )
					doomed.Add( m );
			}

			for ( int i = 0; i < doomed.Count; ++i )
				doomed[i].Delete();

			return doomed.Count;
		}

		/// <summary>Every armor type on the blacksmith menu, so the show never offers what a smith can't make.</summary>
		private static List<Type> GetCraftableArmor()
		{
			List<Type> list = new List<Type>();

			CraftSystem system = DefBlacksmithy.CraftSystem;

			for ( int i = 0; i < system.CraftItems.Count; ++i )
			{
				CraftItem item = system.CraftItems.GetAt( i );

				if ( item != null && item.ItemType != null && typeof( BaseArmor ).IsAssignableFrom( item.ItemType ) && !list.Contains( item.ItemType ) )
					list.Add( item.ItemType );
			}

			return list;
		}

		private static BaseArmor Build( Type type, CraftResource ore )
		{
			try
			{
				BaseArmor armor = Activator.CreateInstance( type ) as BaseArmor;

				if ( armor == null )
					return null;

				armor.Resource = ore;

				// Resource only recolours types that retain colour; force it so
				// the whole suit reads as the metal it is made from.
				if ( ore != CraftResource.Iron )
					armor.Hue = CraftResources.GetHue( ore );

				return armor;
			}
			catch
			{
				return null;
			}
		}

		private static string OreName( CraftResource ore )
		{
			string name = CraftResources.GetName( ore );
			return ( name == null || name.Length == 0 ) ? "Iron" : name;
		}
	}
}
