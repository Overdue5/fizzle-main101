using System;
using System.Collections.Generic;
using Server;
using Server.Mobiles;

namespace Server.Items
{
	/// <summary>
	/// Double click a weapon, shield, piece of armor, clothing or jewellery to
	/// wear it -- whether it is sitting in your backpack or lying on the ground
	/// next to you. Stock RunUO only lets you equip by dragging onto the paperdoll.
	/// </summary>
	public static class EquipOnDoubleClick
	{
		public static bool Enabled = true;

		/// <summary>How far away a ground item can be and still be picked up and worn.</summary>
		public static int GroundRange = 2;

		public static bool TryEquip( Mobile from, Item item )
		{
			if ( !Enabled || from == null || item == null || item.Deleted )
				return false;

			if ( !from.Player || !from.Alive )
				return false;

			// Already wearing it -- double click means "use", not "re-equip".
			if ( item.Parent == from )
				return false;

			object root = item.RootParent;

			/* Only your own backpack, or the bare ground. Anything inside another
			 * mobile -- another player's pack, a vendor's stock -- is off limits.
			 */
			if ( root != null && root != from )
			{
				from.SendLocalizedMessage( 500685 ); // You can't use that, it belongs to someone else.
				return false;
			}

			if ( !from.CanSee( item ) )
				return false;

			if ( !from.InRange( item.GetWorldLocation(), GroundRange ) )
			{
				from.SendLocalizedMessage( 500486 ); // That is too far away.
				return false;
			}

			if ( !item.IsAccessibleTo( from ) )
			{
				from.SendLocalizedMessage( 500447 ); // That is not accessible.
				return false;
			}

			if ( !item.Movable )
				return false;

			/* Whatever occupies the slot comes off first, so double clicking a
			 * second platemail chest swaps it for the one already worn rather than
			 * refusing. Two-handed weapons and shields conflict across layers, so
			 * this asks the mobile which items clash rather than assuming one.
			 */
			if ( !MakeRoom( from, item ) )
				return false;

			/* EquipItem covers CanEquip, layer conflicts, race and body checks,
			 * and the spell-disturb hook, then reparents the item to the mobile.
			 * That reparenting is what lifts it off the ground or out of the pack,
			 * so no separate pickup step is needed.
			 */
			if ( from.EquipItem( item ) )
			{
				from.PlaySound( 0x57 );
				return true;
			}

			/* Genuinely cannot be worn -- wrong body, stat requirement, gender
			 * restriction. Sent as plain text rather than a cliloc number: the
			 * number that used to be here was 500509, which is actually
			 * "You can't bless this object!", and nothing caught it.
			 */
			from.SendAsciiMessage( "You cannot equip that." );
			return false;
		}

		/// <summary>
		/// Moves anything that clashes with <paramref name="item"/> into the
		/// backpack. Returns false if something refuses to come off, in which case
		/// the caller should leave well alone.
		/// </summary>
		private static bool MakeRoom( Mobile from, Item item )
		{
			if ( from.CheckEquip( item ) )
				return true;

			Container pack = from.Backpack;

			if ( pack == null )
				return false;

			List<Item> conflicting = new List<Item>();

			foreach ( Item worn in from.Items )
			{
				if ( worn == item || worn == pack )
					continue;

				// The same test EquipItem will apply, asked in both directions.
				if ( worn.CheckConflictingLayer( from, item, item.Layer )
					|| item.CheckConflictingLayer( from, worn, worn.Layer ) )
					conflicting.Add( worn );
			}

			for ( int i = 0; i < conflicting.Count; ++i )
			{
				Item worn = conflicting[i];

				// Cursed items and the like can refuse to be removed.
				if ( !worn.CanEquip( from ) && worn.LootType == LootType.Cursed )
					return false;

				pack.DropItem( worn );

				// Still worn means something vetoed the removal.
				if ( worn.Parent == from )
					return false;

				from.SendAsciiMessage( "You put the {0} in your pack.", Server.Misc.ItemName.Bare( worn ) );
			}

			return true;
		}
	}
}
