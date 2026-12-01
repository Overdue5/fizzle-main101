using System;
using Server;

namespace Server.Items
{
	/// <summary>
	/// Mana restoration potions. Mirrors the refresh potion line, but works on
	/// the mana pool instead of stamina.
	///
	/// These have no cliloc of their own, so the name is set directly rather
	/// than left to BasePotion's LabelNumber arithmetic.
	/// </summary>
	public abstract class BaseManaPotion : BasePotion
	{
		/// <summary>Fraction of the drinker's maximum mana restored.</summary>
		public abstract double Restore{ get; }

		/// <summary>Name shown on the item and in the crafting menu.</summary>
		public abstract string PotionName{ get; }

		public override int LabelNumber{ get{ return 0; } }

		public BaseManaPotion( PotionEffect effect ) : base( 0xF09, effect )
		{
			Hue = 100;
			Name = PotionName;
		}

		public BaseManaPotion( Serial serial ) : base( serial )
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

			// Older saves may predate the hue/name, so re-apply both.
			Hue = 100;

			if ( Name == null || Name.Length == 0 )
				Name = PotionName;
		}

		public override void Drink( Mobile from )
		{
			if ( from.Mana < from.ManaMax )
			{
				from.Mana += Scale( from, (int)( Restore * from.ManaMax ) );

				BasePotion.PlayDrinkEffect( from );

				if ( !Engines.ConPVP.DuelContext.IsFreeConsume( from ) )
					this.Consume();
			}
			else
			{
				from.SendMessage( "You decide against drinking this potion, as you are already at full mana." );
			}
		}
	}
}
