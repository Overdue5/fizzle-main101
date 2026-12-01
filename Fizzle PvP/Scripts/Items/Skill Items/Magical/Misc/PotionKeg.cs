using System;
using Server;
using Server.Items;

namespace Server.Items
{
	public class PotionKeg : Item
	{
		private PotionEffect m_Type;
		private int m_Held;

		[CommandProperty( AccessLevel.GameMaster )]
		public int Held
		{
			get
			{
				return m_Held;
			}
			set
			{
				if ( m_Held != value )
				{
					m_Held = value;
					UpdateWeight();
					UpdateAppearance();
					InvalidateProperties();
				}
			}
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public PotionEffect Type
		{
			get
			{
				return m_Type;
			}
			set
			{
				m_Type = value;
				UpdateAppearance();
				InvalidateProperties();
			}
		}

		[Constructable]
		public PotionKeg() : base( 0x1940 )
		{
			UpdateWeight();
		}

		/// <summary>Fizzle: how many potions the keg holds (GiantKeg raises this).</summary>
		public virtual int MaxHeld{ get{ return 100; } }

		/// <summary>How full the keg is, 0 - 100.</summary>
		public int PercentFull
		{
			get
			{
				int held = Math.Max( 0, Math.Min( m_Held, MaxHeld ) );
				return ( held * 100 ) / MaxHeld;
			}
		}

		public virtual void UpdateWeight()
		{
			this.Weight = 20 + ((PercentFull * 80) / 100);
		}

		/// <summary>The "how full is it" message, scaled to the keg's size.</summary>
		public int GetFullnessNumber()
		{
			int pct = PercentFull;

			if ( m_Held <= 0 )
				return 502246; // The keg is empty.
			else if ( pct < 5 )
				return 502248; // The keg is nearly empty.
			else if ( pct < 20 )
				return 502249; // The keg is not very full.
			else if ( pct < 30 )
				return 502250; // The keg is about one quarter full.
			else if ( pct < 40 )
				return 502251; // The keg is about one third full.
			else if ( pct < 47 )
				return 502252; // The keg is almost half full.
			else if ( pct < 54 )
				return 502254; // The keg is approximately half full.
			else if ( pct < 70 )
				return 502253; // The keg is more than half full.
			else if ( pct < 80 )
				return 502255; // The keg is about three quarters full.
			else if ( pct < 96 )
				return 502256; // The keg is very full.
			else if ( m_Held < MaxHeld )
				return 502257; // The liquid is almost to the top of the keg.
			else
				return 502258; // The keg is completely full.
		}

		/// <summary>
		/// Fizzle: custom potions the keg may hold on top of the stock ones
		/// (stock kegs refuse everything from Invisibility onward).
		/// </summary>
		public static bool CanHold( PotionEffect effect )
		{
			switch ( effect )
			{
				case PotionEffect.Invisibility:
				case PotionEffect.ManaLesser:
				case PotionEffect.Mana:
				case PotionEffect.ManaTotal:
				case PotionEffect.Shrink:
				case PotionEffect.ShrinkGreater:
				case PotionEffect.ShrinkAdvanced:
					return true;
			}

			return ( (int)effect < (int)PotionEffect.Invisibility );
		}

		/// <summary>Fizzle: keg hue for each kind of potion it holds.</summary>
		public static int GetKegHue( PotionEffect effect )
		{
			switch ( effect )
			{
				case PotionEffect.Refresh:
				case PotionEffect.RefreshTotal:			return 36;

				case PotionEffect.Agility:
				case PotionEffect.AgilityGreater:		return 96;

				case PotionEffect.Nightsight:			return 946;

				case PotionEffect.HealLesser:
				case PotionEffect.Heal:
				case PotionEffect.HealGreater:			return 56;

				case PotionEffect.Strength:
				case PotionEffect.StrengthGreater:		return 1154;

				case PotionEffect.PoisonLesser:
				case PotionEffect.Poison:
				case PotionEffect.PoisonGreater:
				case PotionEffect.PoisonDeadly:			return 66;

				case PotionEffect.CureLesser:
				case PotionEffect.Cure:
				case PotionEffect.CureGreater:			return 46;

				case PotionEffect.ExplosionLesser:
				case PotionEffect.Explosion:
				case PotionEffect.ExplosionGreater:		return 19;

				case PotionEffect.Invisibility:			return 2322;

				case PotionEffect.Shrink:
				case PotionEffect.ShrinkGreater:
				case PotionEffect.ShrinkAdvanced:		return 144;

				case PotionEffect.ManaLesser:
				case PotionEffect.Mana:
				case PotionEffect.ManaTotal:			return 100;
			}

			return 0;
		}

		/// <summary>Names for the custom potions, which have no keg cliloc.</summary>
		private static string CustomKegName( PotionEffect effect )
		{
			switch ( effect )
			{
				case PotionEffect.Invisibility:		return "a keg of Invisibility potions";
				case PotionEffect.ManaLesser:		return "a keg of Lesser Mana potions";
				case PotionEffect.Mana:				return "a keg of Mana potions";
				case PotionEffect.ManaTotal:		return "a keg of Total Mana potions";
				case PotionEffect.Shrink:			return "a keg of Shrink potions";
				case PotionEffect.ShrinkGreater:	return "a keg of Greater Shrink Potions";
				case PotionEffect.ShrinkAdvanced:	return "a keg of Advanced Shrink potions";
			}

			return null;
		}

		/// <summary>Hue (and name, for custom potions) follow what the keg holds.</summary>
		public virtual void UpdateAppearance()
		{
			if ( m_Held <= 0 )
			{
				Hue = 0;
				Name = null;
				return;
			}

			Hue = GetKegHue( m_Type );
			Name = CustomKegName( m_Type );
		}

		public PotionKeg( Serial serial ) : base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 1 ); // version

			writer.Write( (int) m_Type );
			writer.Write( (int) m_Held );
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
					m_Type = (PotionEffect)reader.ReadInt();
					m_Held = reader.ReadInt();

					break;
				}
			}

			if ( version < 1 )
				Timer.DelayCall( TimeSpan.Zero, new TimerCallback( UpdateWeight ) );

			UpdateAppearance();
		}

		public override int LabelNumber
		{ 
			get
			{
				if( m_Held > 0 && ( int )m_Type >= ( int )PotionEffect.Invisibility )
					return 1041641; // replaced by the custom Name set in UpdateAppearance

				if( m_Held > 0 && ( int )m_Type >= ( int )PotionEffect.Conflagration )
				{
					return 1072658 + ( int )m_Type - ( int )PotionEffect.Conflagration;
				}

				return (m_Held > 0 ? 1041620 + (int)m_Type : 1041641); 
			} 
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );

			int number = GetFullnessNumber();

			list.Add( number );
		}

		public override void OnSingleClick( Mobile from )
		{
			base.OnSingleClick( from );

			int number = GetFullnessNumber();

			this.LabelTo( from, number );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from.InRange( GetWorldLocation(), 2 ) )
			{
				if ( m_Held > 0 )
				{
					Container pack = from.Backpack;

					if ( pack != null && pack.ConsumeTotal( typeof( Bottle ), 1 ) )
					{
						from.SendLocalizedMessage( 502242 ); // You pour some of the keg's contents into an empty bottle...

						BasePotion pot = FillBottle();

						if ( pack.TryDropItem( from, pot, false ) )
						{
							from.SendLocalizedMessage( 502243 ); // ...and place it into your backpack.
							from.PlaySound( 0x240 );

							if ( --Held == 0 )
								from.SendLocalizedMessage( 502245 ); // The keg is now empty.
						}
						else
						{
							from.SendLocalizedMessage( 502244 ); // ...but there is no room for the bottle in your backpack.
							pot.Delete();
						}
					}
					else
					{
						// TODO: Target a bottle
					}
				}
				else
				{
					from.SendLocalizedMessage( 502246 ); // The keg is empty.
				}
			}
			else
			{
				from.LocalOverheadMessage( Network.MessageType.Regular, 0x3B2, 1019045 ); // I can't reach that.
			}
		}

		public override bool OnDragDrop( Mobile from, Item item )
		{
			if ( item is BasePotion )
			{
				BasePotion pot = (BasePotion)item;
                int toHold = Math.Min( MaxHeld - m_Held, pot.Amount );

				if ( toHold <= 0 )
				{
					from.SendLocalizedMessage( 502233 ); // The keg will not hold any more!
					return false;
				}
				else if ( m_Held == 0 )
				{
					#region Mondain's Legacy
					if ( !CanHold( pot.PotionEffect ) )
					{
						from.SendLocalizedMessage( 502232 ); // The keg is not designed to hold that type of object.
						return false;
					}
					#endregion

					if ( GiveBottle( from, toHold ) )
					{
						m_Type = pot.PotionEffect;
						Held = toHold;

						from.PlaySound( 0x240 );

						from.SendLocalizedMessage( 502237 ); // You place the empty bottle in your backpack.

                        item.Consume( toHold );

						if( !item.Deleted )
							item.Bounce( from );

						return true;
					}
					else
					{
						from.SendLocalizedMessage( 502238 ); // You don't have room for the empty bottle in your backpack.
						return false;
					}
				}
				else if ( pot.PotionEffect != m_Type )
				{
					from.SendLocalizedMessage( 502236 ); // You decide that it would be a bad idea to mix different types of potions.
					return false;
				}
				else
				{
					if ( GiveBottle( from, toHold ) )
					{
						Held += toHold;

						from.PlaySound( 0x240 );

						from.SendLocalizedMessage( 502237 ); // You place the empty bottle in your backpack.

						item.Consume( toHold );

						if( !item.Deleted )
							item.Bounce( from );

						return true;
					}
					else
					{
						from.SendLocalizedMessage( 502238 ); // You don't have room for the empty bottle in your backpack.
						return false;
					}
				}
			}
			else
			{
				from.SendLocalizedMessage( 502232 ); // The keg is not designed to hold that type of object.
				return false;
			}
		}

		public bool GiveBottle( Mobile m, int amount )
		{
			Container pack = m.Backpack;

			Bottle bottle = new Bottle( amount );

			if ( pack == null || !pack.TryDropItem( m, bottle, false ) )
			{
				bottle.Delete();
				return false;
			}

			return true;
		}

		public BasePotion FillBottle()
		{
			switch ( m_Type )
			{
				default:
				case PotionEffect.Nightsight:			return new NightSightPotion();

				case PotionEffect.CureLesser:			return new LesserCurePotion();
				case PotionEffect.Cure:				return new CurePotion();
				case PotionEffect.CureGreater:			return new GreaterCurePotion();

				case PotionEffect.Agility:			return new AgilityPotion();
				case PotionEffect.AgilityGreater:		return new GreaterAgilityPotion();

				case PotionEffect.Strength:			return new StrengthPotion();
				case PotionEffect.StrengthGreater:		return new GreaterStrengthPotion();

				case PotionEffect.PoisonLesser:			return new LesserPoisonPotion();
				case PotionEffect.Poison:			return new PoisonPotion();
				case PotionEffect.PoisonGreater:		return new GreaterPoisonPotion();
				case PotionEffect.PoisonDeadly:			return new DeadlyPoisonPotion();

				case PotionEffect.Refresh:			return new RefreshPotion();
				case PotionEffect.RefreshTotal:			return new TotalRefreshPotion();

				case PotionEffect.HealLesser:			return new LesserHealPotion();
				case PotionEffect.Heal:				return new HealPotion();
				case PotionEffect.HealGreater:			return new GreaterHealPotion();

				case PotionEffect.ExplosionLesser:		return new LesserExplosionPotion();
				case PotionEffect.Explosion:			return new ExplosionPotion();
				case PotionEffect.ExplosionGreater:		return new GreaterExplosionPotion();
				
				case PotionEffect.Conflagration:		return new ConflagrationPotion();
				case PotionEffect.ConflagrationGreater:		return new GreaterConflagrationPotion();

				case PotionEffect.ConfusionBlast:		return new ConfusionBlastPotion();
				case PotionEffect.ConfusionBlastGreater:	return new GreaterConfusionBlastPotion();

				// Fizzle custom potions
				case PotionEffect.Invisibility:			return new InvisPotion();
				case PotionEffect.ManaLesser:			return new LesserManaPotion();
				case PotionEffect.Mana:					return new ManaPotion();
				case PotionEffect.ManaTotal:			return new TotalManaPotion();
				case PotionEffect.Shrink:				return new Server.Custom.Shrink.ShrinkPotion();
				case PotionEffect.ShrinkGreater:		return new Server.Custom.Shrink.GreaterShrinkPotion();
				case PotionEffect.ShrinkAdvanced:		return new Server.Custom.Shrink.AdvancedShrinkPotion();
			}
		}

		public static void Initialize()
		{
			TileData.ItemTable[0x1940].Height = 4;
		}
	}
}