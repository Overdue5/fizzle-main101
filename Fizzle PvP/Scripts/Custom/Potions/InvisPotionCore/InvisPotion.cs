using System;
using Server;

namespace Server.Items
{
	/// <summary>
	/// Fizzle: Invisibility potion. Drinking it hides you instantly, exactly as
	/// if you had just succeeded at Hiding -- you stay hidden until you reveal
	/// yourself (attacking, casting, walking without stealth, etc).
	///
	/// Brewed with 73.5+ Alchemy from 2 Wyrm's Hearts and an empty bottle.
	/// Named InvisPotion so it does not clash with the stock (unused) OSI
	/// InvisibilityPotion, which has a 2 second delay and a 30 second limit.
	/// </summary>
	public class InvisPotion : BasePotion
	{
		public const int PotionHue = 2266;
		public const int PotionItemID = 3854; // 0xF0E -- the bottle art, also shown on the alchemy menu

		public override int LabelNumber{ get{ return 0; } }

		[Constructable]
		public InvisPotion() : base( PotionItemID, PotionEffect.Invisibility )
		{
			Hue = PotionHue;
			Name = "Invisibility potion";
		}

		public InvisPotion( Serial serial ) : base( serial )
		{
		}

		public override void Drink( Mobile from )
		{
			if ( from.Hidden )
			{
				from.SendMessage( "You are already hidden." );
				return;
			}

			BasePotion.PlayDrinkEffect( from );

			from.Hidden = true;
			from.Combatant = null;
			from.Warmode = false;
			InvisEffects.Play( from ); // everyone nearby sees and hears it
			InvisEffects.MarkInvisible( from );

			if ( !Engines.ConPVP.DuelContext.IsFreeConsume( from ) )
				this.Consume();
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

			Hue = PotionHue;
			ItemID = PotionItemID; // re-art bottles made before the change
			Name = "Invisibility potion";
		}
	}
}
