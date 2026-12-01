using System;
using Server;
using Server.Engines.Craft;
using System.Collections.Generic;

namespace Server.Items
{
	public enum PotionEffect
	{
		Nightsight,
		CureLesser,
		Cure,
		CureGreater,
		Agility,
		AgilityGreater,
		Strength,
		StrengthGreater,
		PoisonLesser,
		Poison,
		PoisonGreater,
		PoisonDeadly,
		Refresh,
		RefreshTotal,
		HealLesser,
		Heal,
		HealGreater,
		ExplosionLesser,
		Explosion,
		ExplosionGreater,
		Conflagration,
		ConflagrationGreater,
		MaskOfDeath,		// Mask of Death is not available in OSI but does exist in cliloc files
		MaskOfDeathGreater,	// included in enumeration for compatability if later enabled by OSI
		ConfusionBlast,
		ConfusionBlastGreater,
		Invisibility,
		Parasitic,
		Darkglow,

		// Custom -- appended so existing serialized values keep their meaning.
		ManaLesser,
		Mana,
		ManaTotal,
		Shrink,
		ShrinkGreater,
		ShrinkAdvanced,
	}

	public abstract class BasePotion : Item, ICraftable, ICommodity
	{
		private PotionEffect m_PotionEffect;

		public PotionEffect PotionEffect
		{
			get
			{
				return m_PotionEffect;
			}
			set
			{
				m_PotionEffect = value;
				InvalidateProperties();
			}
		}

		int ICommodity.DescriptionNumber { get { return LabelNumber; } }
		bool ICommodity.IsDeedable { get { return (Core.ML); } }

		public override int LabelNumber{ get{ return 1041314 + (int)m_PotionEffect; } }

		/* Potions stack.
		 *
		 * Stock ties this to Core.ML, which is false on a pre-AoS shard, so every
		 * potion sat in its own slot. Every potion type already consumes itself
		 * with Consume() rather than Delete(), so drinking from a stack correctly
		 * takes one and leaves the rest.
		 */
		public static bool StackablePotions = true;

		public BasePotion( int itemID, PotionEffect effect ) : base( itemID )
		{
			m_PotionEffect = effect;

			Stackable = StackablePotions;
			Weight = 1.0;
		}

		public BasePotion( Serial serial ) : base( serial )
		{
		}

		/// <summary>
		/// Whether a hand must be empty to drink. Off by default: an axe or a
		/// two-handed weapon should not stop anyone downing a potion.
		///
		/// HasFreeHand is left in place -- the ninja weapons call it for their own
		/// reasons and are not affected by this.
		/// </summary>
		public static bool EnforceFreeHand = false;

		public virtual bool RequireFreeHand{ get{ return EnforceFreeHand; } }

		public static bool HasFreeHand( Mobile m )
		{
			Item handOne = m.FindItemOnLayer( Layer.OneHanded );
			Item handTwo = m.FindItemOnLayer( Layer.TwoHanded );

			if ( handTwo is BaseWeapon )
				handOne = handTwo;
			if ( handTwo is BaseRanged )
			{
				BaseRanged ranged = (BaseRanged) handTwo;
				
				if ( ranged.Balanced )
					return true;
			}

			return ( handOne == null || handTwo == null );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( !Movable )
				return;

			if ( from.InRange( this.GetWorldLocation(), 1 ) )
			{
				if (!RequireFreeHand || HasFreeHand(from))
				{
					if ( UsesDrinkCooldown && !CanDrinkNow( from ) )
					{
						from.SendMessage( "You can't drink another potion yet!" );
						return;
					}

					if (this is BaseExplosionPotion && Amount > 1)
					{
						BasePotion pot = (BasePotion)Activator.CreateInstance(this.GetType());

						if (pot != null)
						{
							Amount--;

							if (from.Backpack != null && !from.Backpack.Deleted)
							{
								from.Backpack.DropItem(pot);
							}
							else
							{
								pot.MoveToWorld(from.Location, from.Map);
							}
							pot.Drink( from );
						}
					}
					else
					{
						this.Drink( from );
					}
				}
				else
				{
					from.SendLocalizedMessage(502172); // You must have a free hand to drink a potion.
				}
			}
			else
			{
				from.SendLocalizedMessage( 502138 ); // That is too far away for you to use
			}
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 1 ); // version

			writer.Write( (int) m_PotionEffect );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			switch ( version )
			{
				case 1:
				case 0:
				{
					m_PotionEffect = (PotionEffect)reader.ReadInt();
					break;
				}
			}

			/* Stackable is serialized in the item flags, so potions already saved
			 * in the world would keep the old non-stacking setting forever.
			 * Re-apply it on load instead of only fixing up version 0.
			 */
			Stackable = StackablePotions;
		}

		public abstract void Drink( Mobile from );

		public static void PlayDrinkEffect( Mobile m )
		{
			m.RevealingAction();

			m.PlaySound( 0x2D6 );

			#region Dueling
			if ( !Engines.ConPVP.DuelContext.IsFreeConsume( m ) )
				m.AddToBackpack( new Bottle() );
			#endregion

			if ( m.Body.IsHuman )
			{
				if ( m.Mounted )
					m.Animate( MountedDrinkAnimation, 5, 1, true, false, 0 );
				else
					m.Animate( DrinkAnimation, 5, 1, true, false, 0 );
			}

			StartDrinkCooldown( m );
		}

		#region Global drink cooldown
		/// <summary>
		/// Shared cooldown between every drinkable potion. Drinking any potion
		/// (heal, mana, cure, poison, refresh...) blocks all other drinkable
		/// potions for this long. Thrown potions (explosion, conflagration,
		/// confusion blast) are not affected.
		/// </summary>
		public static TimeSpan DrinkCooldown = TimeSpan.FromSeconds( 12.0 );

		/// <summary>On-foot drink animation (arm raised to the mouth).</summary>
		public static int DrinkAnimation = 34;

		/// <summary>Mounted drink animation (arm movement while riding).</summary>
		public static int MountedDrinkAnimation = 28;

		private static Dictionary<Mobile, DateTime> m_NextDrink = new Dictionary<Mobile, DateTime>();

		/// <summary>False for thrown potions, which are not drunk.</summary>
		public virtual bool UsesDrinkCooldown
		{
			get
			{
				return !( this is BaseExplosionPotion || this is BaseConflagrationPotion || this is BaseConfusionBlastPotion );
			}
		}

		public static bool CanDrinkNow( Mobile m )
		{
			DateTime next;

			if ( m_NextDrink.TryGetValue( m, out next ) )
			{
				if ( DateTime.UtcNow < next )
					return false;

				m_NextDrink.Remove( m );
			}

			return true;
		}

		public static void StartDrinkCooldown( Mobile m )
		{
			m_NextDrink[m] = DateTime.UtcNow + DrinkCooldown;
		}
		#endregion

		public static int EnhancePotions( Mobile m )
		{
			int EP = AosAttributes.GetValue( m, AosAttribute.EnhancePotions );
			int skillBonus = m.Skills.Alchemy.Fixed / 330 * 10;

			if ( Core.ML && EP > 50 && m.AccessLevel <= AccessLevel.Player )
				EP = 50;

			return ( EP + skillBonus );
		}

		public static TimeSpan Scale( Mobile m, TimeSpan v )
		{
			if ( !Core.AOS )
				return v;

			double scalar = 1.0 + ( 0.01 * EnhancePotions( m ) );

			return TimeSpan.FromSeconds( v.TotalSeconds * scalar );
		}

		public static double Scale( Mobile m, double v )
		{
			if ( !Core.AOS )
				return v;

			double scalar = 1.0 + ( 0.01 * EnhancePotions( m ) );

			return v * scalar;
		}

		public static int Scale( Mobile m, int v )
		{
			if ( !Core.AOS )
				return v;

			return AOS.Scale( v, 100 + EnhancePotions( m ) );
		}

		public override bool StackWith( Mobile from, Item dropped, bool playSound )
		{
			if( dropped is BasePotion && ((BasePotion)dropped).m_PotionEffect == m_PotionEffect )
				return base.StackWith( from, dropped, playSound );

			return false;
		}

		#region ICraftable Members

		public int OnCraft( int quality, bool makersMark, Mobile from, CraftSystem craftSystem, Type typeRes, BaseTool tool, CraftItem craftItem, int resHue )
		{
			if ( craftSystem is DefAlchemy )
			{
				Container pack = from.Backpack;

				if ( pack != null )
				{
					if ( !PotionKeg.CanHold( PotionEffect ) ) // Fizzle: custom potions may go in kegs
						return 1;

					List<PotionKeg> kegs = pack.FindItemsByType<PotionKeg>();

					for ( int i = 0; i < kegs.Count; ++i )
					{
						PotionKeg keg = kegs[i];

						if ( keg == null )
							continue;

						if ( keg.Held <= 0 || keg.Held >= keg.MaxHeld )
							continue;

						if ( keg.Type != PotionEffect )
							continue;

						++keg.Held;

						Consume();
						from.AddToBackpack( new Bottle() );

						return -1; // signal placed in keg
					}
				}
			}

			return 1;
		}

		#endregion
	}
}