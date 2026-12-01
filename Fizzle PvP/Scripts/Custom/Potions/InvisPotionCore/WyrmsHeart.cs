using System;
using Server;

namespace Server.Items
{
	/// <summary>
	/// Fizzle: reagent for the Invisibility potion. Sold by mage vendors for 13 gp.
	/// </summary>
	public class WyrmsHeart : Item
	{
		[Constructable]
		public WyrmsHeart() : this( 1 )
		{
		}

		[Constructable]
		public WyrmsHeart( int amount ) : base( 0xF91 )
		{
			Name = "Wyrm's Heart";
			Stackable = true;
			Weight = 0.1;
			Amount = amount;
		}

		public WyrmsHeart( Serial serial ) : base( serial )
		{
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
		}
	}
}
