using System;
using Server;

namespace Server.Items
{
	/// <summary>
	/// Fizzle: reagent for mana potions (replaces Essence Dust).
	/// Sold by mage vendors for 14 gp.
	/// </summary>
	public class EyeOfNewt : Item
	{
		[Constructable]
		public EyeOfNewt() : this( 1 )
		{
		}

		[Constructable]
		public EyeOfNewt( int amount ) : base( 0xF87 )
		{
			Name = "Eye of Newt";
			Stackable = true;
			Weight = 0.1;
			Amount = amount;
		}

		public EyeOfNewt( Serial serial ) : base( serial )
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
