using System;
using Server;
using Server.Items;
using Server.Misc;
using Server.Mobiles;
using Server.Targeting;

namespace Server.Custom.Shrink
{
	/// <summary>
	/// Double click, then pick one of your own pets. Basic takes plain animals,
	/// greater takes any animal however it is coloured, and advanced takes monsters
	/// as well for anyone with the lore for it. Greater and advanced both cost
	/// karma -- packing a living thing into a statue is not a kindness.
	/// </summary>
	public abstract class BaseShrinkPotion : BasePotion
	{
		public abstract ShrinkLevel Level { get; }

		/// <summary>Greater and advanced potions cost karma; the basic one does not.</summary>
		public virtual bool CostsKarma { get { return Level != ShrinkLevel.Basic; } }

		/// <summary>Fizzle: every shrink potion, and its alchemy menu icon, uses this hue.</summary>
		public const int ShrinkPotionHue = 2262;

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			// Recolour shrink potions made before the hue change.
			Hue = ShrinkPotionHue;
		}

		public BaseShrinkPotion( PotionEffect effect ) : base( 0xF06, effect )
		{
		}

		public BaseShrinkPotion( Serial serial ) : base( serial )
		{
		}

		/// <summary>
		/// A shrink potion is never drunk. This exists because BasePotion demands it
		/// and because a potion keg would otherwise find nothing to call.
		/// </summary>
		public override void Drink( Mobile from )
		{
			from.SendMessage( "Drinking that would do you no good. Use it on a pet instead." );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( !Movable )
				return;

			if ( !IsChildOf( from.Backpack ) )
			{
				from.SendLocalizedMessage( 1042001 ); // That must be in your pack for you to use it.
				return;
			}

			if ( !from.CheckAlive() )
				return;

			from.SendMessage( "Which of your pets do you wish to shrink?" );
			from.Target = new ShrinkPotionTarget( this );
		}

		private class ShrinkPotionTarget : Target
		{
			private BaseShrinkPotion m_Potion;

			public ShrinkPotionTarget( BaseShrinkPotion potion ) : base( 12, false, TargetFlags.None )
			{
				m_Potion = potion;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				if ( m_Potion == null || m_Potion.Deleted || !m_Potion.IsChildOf( from.Backpack ) )
					return;

				BaseCreature bc = targeted as BaseCreature;

				if ( bc == null )
				{
					from.SendMessage( "You can only shrink a creature." );
					return;
				}

				if ( !ShrinkHelper.CheckPlayerShrink( from, bc, m_Potion.Level ) )
					return;

				// The bottle is thrown, in its own colour, and nothing happens to the
				// pet until it lands.
				Effects.SendMovingEffect( from, bc, m_Potion.ItemID & 0x3FFF, ShrinkConfig.ThrowSpeed, 0, false, false, m_Potion.Hue, 0 );

				from.RevealingAction();

				BaseShrinkPotion potion = m_Potion;

				Timer.DelayCall( ShrinkConfig.ThrowDelay, delegate { Land( from, bc, potion ); } );
			}

			/// <summary>
			/// The bottle has landed. Everything is checked again, because a pet can
			/// die, be released or walk off during the throw -- and the potion is only
			/// spent if the shrink actually happens.
			/// </summary>
			private static void Land( Mobile from, BaseCreature bc, BaseShrinkPotion potion )
			{
				if ( from == null || from.Deleted || potion == null || potion.Deleted )
					return;

				if ( !potion.IsChildOf( from.Backpack ) )
					return;

				if ( !ShrinkHelper.CheckPlayerShrink( from, bc, potion.Level ) )
					return;

				Effects.PlaySound( bc.Location, bc.Map, ShrinkConfig.ThrowImpactSound );

				ShrunkPet statue = ShrinkHelper.Shrink( from, bc );

				if ( statue == null )
					return;

				ShrinkHelper.GiveTo( from, statue );

				if ( potion.CostsKarma && ShrinkConfig.KarmaLoss > 0 )
					Titles.AwardKarma( from, -ShrinkConfig.KarmaLoss, true );

				from.SendMessage( "{0} is now in your pack.", statue.PetName );

				potion.Consume();
			}
		}
	}

	public class ShrinkPotion : BaseShrinkPotion
	{
		public override ShrinkLevel Level { get { return ShrinkLevel.Basic; } }

		public override string DefaultName { get { return "Shrink potion"; } }

		[Constructable]
		public ShrinkPotion() : base( PotionEffect.Shrink )
		{
			Hue = ShrinkPotionHue;
		}

		public ShrinkPotion( Serial serial ) : base( serial )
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

	public class GreaterShrinkPotion : BaseShrinkPotion
	{
		public override ShrinkLevel Level { get { return ShrinkLevel.Greater; } }

		public override string DefaultName { get { return "Greater Shrink Potion"; } }

		[Constructable]
		public GreaterShrinkPotion() : base( PotionEffect.ShrinkGreater )
		{
			Hue = ShrinkPotionHue;
		}

		public GreaterShrinkPotion( Serial serial ) : base( serial )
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

	public class AdvancedShrinkPotion : BaseShrinkPotion
	{
		public override ShrinkLevel Level { get { return ShrinkLevel.Advanced; } }

		public override string DefaultName { get { return "Advanced Shrink potion"; } }

		[Constructable]
		public AdvancedShrinkPotion() : base( PotionEffect.ShrinkAdvanced )
		{
			Hue = ShrinkPotionHue;
		}

		public AdvancedShrinkPotion( Serial serial ) : base( serial )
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
