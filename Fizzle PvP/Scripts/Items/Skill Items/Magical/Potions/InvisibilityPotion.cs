using System;
using Server;

namespace Server.Items
{
	/// <summary>
	/// Fizzle: retired. The only invisibility potion on the shard is the
	/// alchemy-crafted InvisPotion (Scripts/Custom/Potions/InvisPotionCore).
	///
	/// This class is kept only so worlds saved with the old stock potion still
	/// load: when the world loads, every old InvisibilityPotion is swapped for
	/// an InvisPotion stack of the same size, in the same place. It can't be
	/// [add]ed any more (no [Constructable]).
	/// </summary>
	public class InvisibilityPotion : BasePotion
	{
		public InvisibilityPotion( Serial serial ) : base( serial )
		{
		}

		public override void Drink( Mobile from )
		{
			// Only reachable in the moment before the swap below runs.
			from.SendMessage( "Please try that again." );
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

			Timer.DelayCall( TimeSpan.Zero, new TimerCallback( ReplaceWithCrafted ) );
		}

		/// <summary>Puts an InvisPotion stack where this potion was, then deletes this one.</summary>
		private void ReplaceWithCrafted()
		{
			if ( Deleted )
				return;

			InvisPotion potion = new InvisPotion();
			potion.Amount = Amount;
			potion.LootType = LootType;

			object parent = Parent;

			if ( parent is Container )
			{
				Container c = (Container)parent;
				Point3D loc = Location;

				c.AddItem( potion );
				potion.Location = loc;
			}
			else if ( parent is Mobile )
			{
				Mobile m = (Mobile)parent;

				if ( m.Backpack != null )
					m.Backpack.DropItem( potion );
				else
					potion.MoveToWorld( m.Location, m.Map );
			}
			else if ( Map != null && Map != Map.Internal )
			{
				potion.MoveToWorld( Location, Map );
				potion.Movable = Movable;
			}
			else
			{
				potion.Delete();	// nowhere sensible to put it
			}

			Delete();
		}
	}
}
