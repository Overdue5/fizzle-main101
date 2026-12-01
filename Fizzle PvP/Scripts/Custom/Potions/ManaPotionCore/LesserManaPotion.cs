using System;
using Server;

namespace Server.Items
{
	public class LesserManaPotion : BaseManaPotion
	{
		public override double Restore{ get{ return 0.25; } }
		public override string PotionName{ get{ return "Lesser Mana potion"; } }

		[Constructable]
		public LesserManaPotion() : base( PotionEffect.ManaLesser )
		{
		}

		public LesserManaPotion( Serial serial ) : base( serial )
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
