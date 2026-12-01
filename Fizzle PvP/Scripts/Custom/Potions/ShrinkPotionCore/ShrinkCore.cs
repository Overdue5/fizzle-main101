using System;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Misc;

namespace Server.Custom.Shrink
{
	/// <summary>Which creatures a potion is allowed to work on.</summary>
	public enum ShrinkLevel
	{
		/// <summary>Ordinary animals only -- nothing hued.</summary>
		Basic,
		/// <summary>Any animal, whatever colour it is.</summary>
		Greater,
		/// <summary>Animals, and monsters for anyone with the lore to handle them.</summary>
		Advanced
	}

	public static class ShrinkConfig
	{
		/// <summary>Played to the shrinker and everyone nearby.</summary>
		public static int ShrinkSound = 0x201;

		/// <summary>How fast the bottle flies. Lower is faster; the client counts in its own units.</summary>
		public static int ThrowSpeed = 7;

		/// <summary>
		/// How long the bottle is in the air before it breaks over the pet. Roughly
		/// matches the flight at the speed above; the shrink happens when it lands.
		/// </summary>
		public static TimeSpan ThrowDelay = TimeSpan.FromSeconds( 0.7 );

		/// <summary>Glass breaking as the bottle lands.</summary>
		public static int ThrowImpactSound = 0x207;

		/// <summary>The puff of smoke a vanishing creature leaves behind.</summary>
		public static int ShrinkEffect = 0x3728;

		public static int ReleaseSound = 0x201;

		/// <summary>The pet calls out in its own voice as it comes back out.</summary>
		public static bool PetSoundOnRelease = true;

		/// <summary>Karma lost for using a greater or advanced potion.</summary>
		public static int KarmaLoss = 1000;

		/// <summary>Animal Lore needed before an advanced potion will take a monster.</summary>
		public static double AdvancedLoreRequired = 100.0;

		/// <summary>
		/// Advanced potions want the lore for everything, not only for monsters.
		/// </summary>
		public static bool AdvancedRequiresLoreAlways = false;

		/// <summary>A pet cannot be pocketed out of a fight it is losing.</summary>
		public static bool BlockInCombat = true;

		/// <summary>Weight of a shrunken pet, in stones.</summary>
		public static double Weight = 5.0;

		/// <summary>
		/// Shrunken pets are ordinary loot: they drop on death and can be taken and
		/// released by whoever ends up holding them.
		/// </summary>
		public static bool Blessed = false;
	}

	/// <summary>
	/// The shrinking itself, shared by the potions and the staff command.
	/// </summary>
	public static class ShrinkHelper
	{
		/// <summary>
		/// Checks a player is allowed to shrink this creature with this potion, and
		/// says why not if they are not.
		/// </summary>
		public static bool CheckPlayerShrink( Mobile from, BaseCreature bc, ShrinkLevel level )
		{
			if ( bc == null || bc.Deleted )
				return false;

			if ( !bc.Controlled || bc.ControlMaster != from )
			{
				from.SendMessage( "That is not your pet." );
				return false;
			}

			if ( bc.Summoned )
			{
				from.SendMessage( "You cannot shrink a summoned creature." );
				return false;
			}

			if ( bc.IsDeadPet )
			{
				from.SendMessage( "You cannot shrink a dead pet." );
				return false;
			}

			if ( bc.IsStabled )
			{
				from.SendMessage( "That pet is stabled." );
				return false;
			}

			if ( bc.Map == null || bc.Map == Map.Internal )
			{
				from.SendMessage( "That pet is not here." );
				return false;
			}

			if ( ShrinkConfig.BlockInCombat && ( bc.Combatant != null || from.Combatant != null ) )
			{
				from.SendMessage( "You cannot shrink a pet in the middle of a fight." );
				return false;
			}

			bool animal = bc.Body.IsAnimal;

			switch ( level )
			{
				case ShrinkLevel.Basic:
				{
					if ( !animal )
					{
						from.SendMessage( "This potion only works on animals." );
						return false;
					}

					if ( bc.Hue != 0 )
					{
						from.SendMessage( "This potion is not strong enough for a coloured creature." );
						return false;
					}

					break;
				}
				case ShrinkLevel.Greater:
				{
					if ( !animal )
					{
						from.SendMessage( "This potion only works on animals. A monster needs an advanced potion." );
						return false;
					}

					break;
				}
				case ShrinkLevel.Advanced:
				{
					if ( !animal || ShrinkConfig.AdvancedRequiresLoreAlways )
					{
						if ( from.Skills[SkillName.AnimalLore].Value < ShrinkConfig.AdvancedLoreRequired )
						{
							from.SendMessage( "You need {0:F0} animal lore to handle a creature like that.", ShrinkConfig.AdvancedLoreRequired );
							return false;
						}
					}

					break;
				}
			}

			return true;
		}

		/// <summary>
		/// Puts the creature into its statue. The creature itself is internalised
		/// and marked stabled, which is what stops it starving, decaying or dying
		/// while it is packed away.
		/// </summary>
		public static ShrunkPet Shrink( Mobile from, BaseCreature bc )
		{
			if ( bc == null || bc.Deleted )
				return null;

			Point3D loc = bc.Location;
			Map map = bc.Map;

			bc.ControlTarget = null;
			bc.ControlOrder = OrderType.Stay;

			bc.Internalize();

			bc.SetControlMaster( null );
			bc.SummonMaster = null;

			/* Stabled is the state the core already understands as "put away": the
			 * delete timer stops, the AI timer will not run on the internal map, and
			 * nothing ages, starves or decays. The pet is not in anyone's stable
			 * list, so the stablemaster is none the wiser.
			 */
			bc.IsStabled = true;
			bc.StabledBy = null;

			if ( Core.SE )
				bc.Loyalty = BaseCreature.MaxLoyalty;

			ShrunkPet statue = new ShrunkPet( bc, from );

			PlayEffect( loc, map, ShrinkConfig.ShrinkSound );

			return statue;
		}

		/// <summary>Drops the statue in the pack, or at their feet if there is no room.</summary>
		public static void GiveTo( Mobile from, Item item )
		{
			if ( from.Backpack == null || !from.Backpack.TryDropItem( from, item, false ) )
			{
				item.MoveToWorld( from.Location, from.Map );
				from.SendMessage( "Your pack is full, so it fell at your feet." );
			}
		}

		public static void PlayEffect( Point3D loc, Map map, int sound )
		{
			if ( map == null || map == Map.Internal )
				return;

			Effects.SendLocationParticles( EffectItem.Create( loc, map, EffectItem.DefaultDuration ), ShrinkConfig.ShrinkEffect, 8, 20, 5042 );
			Effects.PlaySound( loc, map, sound );
		}
	}
}
