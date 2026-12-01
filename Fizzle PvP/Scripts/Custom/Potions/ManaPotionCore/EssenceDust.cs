using System;
using Server;

namespace Server.Items
{
	/// <summary>
	/// Reagent used by the mana potion line. Sold by mages.
	/// </summary>
	public class EssenceDust : Item
	{
		[Constructable]
		public EssenceDust() : this( 1 )
		{
		}

		[Constructable]
		public EssenceDust( int amount ) : base( 3983 )
		{
			Name = "Essence Dust";
			Hue = 100;
			Stackable = true;
			Weight = 0.1;
			Amount = amount;
		}

		public EssenceDust( Serial serial ) : base( serial )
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
