using System;
using Server;

namespace Server.Items
{
	public class ManaPotion : BaseManaPotion
	{
		public override double Restore{ get{ return 0.5; } }
		public override string PotionName{ get{ return "Mana potion"; } }

		[Constructable]
		public ManaPotion() : base( PotionEffect.Mana )
		{
		}

		public ManaPotion( Serial serial ) : base( serial )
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
