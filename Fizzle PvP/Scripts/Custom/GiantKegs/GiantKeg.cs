using System;
using Server;

namespace Server.Items
{
	/// <summary>
	/// Fizzle: a potion keg that holds up to 500 potions. Works exactly like a
	/// normal potion keg -- drop potions on it, double click with an empty bottle
	/// to pour one out, crafting tops it up, and its hue follows the potion.
	/// [add GiantKeg
	/// </summary>
	public class GiantKeg : PotionKeg
	{
		public static int Capacity = 500;

		public const int GiantKegID = 4014;

		public override int MaxHeld{ get{ return Capacity; } }

		[Constructable]
		public GiantKeg() : base()
		{
			ItemID = GiantKegID;
			UpdateAppearance();
		}

		public GiantKeg( Serial serial ) : base( serial )
		{
		}

		public override void UpdateAppearance()
		{
			base.UpdateAppearance();

			Name = ( Held > 0 ? String.Format( "a giant keg of {0} potions", PotionName( Type ) ) : "an empty giant potion keg" );
		}

		public static string PotionName( PotionEffect effect )
		{
			switch ( effect )
			{
				case PotionEffect.Nightsight:			return "Night Sight";
				case PotionEffect.CureLesser:			return "Lesser Cure";
				case PotionEffect.Cure:					return "Cure";
				case PotionEffect.CureGreater:			return "Greater Cure";
				case PotionEffect.Agility:				return "Agility";
				case PotionEffect.AgilityGreater:		return "Greater Agility";
				case PotionEffect.Strength:				return "Strength";
				case PotionEffect.StrengthGreater:		return "Greater Strength";
				case PotionEffect.PoisonLesser:			return "Lesser Poison";
				case PotionEffect.Poison:				return "Poison";
				case PotionEffect.PoisonGreater:		return "Greater Poison";
				case PotionEffect.PoisonDeadly:			return "Deadly Poison";
				case PotionEffect.Refresh:				return "Refresh";
				case PotionEffect.RefreshTotal:			return "Total Refresh";
				case PotionEffect.HealLesser:			return "Lesser Heal";
				case PotionEffect.Heal:					return "Heal";
				case PotionEffect.HealGreater:			return "Greater Heal";
				case PotionEffect.ExplosionLesser:		return "Lesser Explosion";
				case PotionEffect.Explosion:			return "Explosion";
				case PotionEffect.ExplosionGreater:		return "Greater Explosion";
				case PotionEffect.Conflagration:		return "Conflagration";
				case PotionEffect.ConflagrationGreater:	return "Greater Conflagration";
				case PotionEffect.ConfusionBlast:		return "Confusion Blast";
				case PotionEffect.ConfusionBlastGreater:return "Greater Confusion Blast";
				case PotionEffect.Invisibility:			return "Invisibility";
				case PotionEffect.ManaLesser:			return "Lesser Mana";
				case PotionEffect.Mana:					return "Mana";
				case PotionEffect.ManaTotal:			return "Total Mana";
				case PotionEffect.Shrink:				return "Shrink";
				case PotionEffect.ShrinkGreater:		return "Greater Shrink";
				case PotionEffect.ShrinkAdvanced:		return "Advanced Shrink";
			}

			return effect.ToString();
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

			ItemID = GiantKegID;
			UpdateAppearance();
		}
	}
}
