using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Pets
{
	/// <summary>
	/// Fizzle: tamed animals and mounts emote now and then, in the same dark
	/// red as the skill emotes (Misc/SkillEmotes.cs).
	///
	///     *You see the horse looking hungry*            (hungry: loyalty low)
	///     *You see the horse looking around in confusion*
	///     *You see the horse grunt and take a poop*     (horses only, emote only)
	///     *You see the horse poop*                      (horses only, very rare: horse dung at its feet)
	///
	/// A mount being ridden never emotes. Settings are on the Pets tab of
	/// [combat (CombatConfig.Pet*).
	/// </summary>
	public class PetEmotes : Timer
	{
		public static void Initialize()
		{
			new PetEmotes().Start();
		}

		public PetEmotes() : base( TimeSpan.FromMinutes( 1.0 ), TimeSpan.FromMinutes( 1.0 ) )
		{
			Priority = TimerPriority.FiveSeconds;
		}

		protected override void OnTick()
		{
			if ( !Server.Misc.CombatConfig.PetEmotesEnabled )
				return;

			List<BaseCreature> pets = new List<BaseCreature>();

			foreach ( NetState ns in NetState.Instances )
			{
				PlayerMobile pm = ns.Mobile as PlayerMobile;

				if ( pm == null || pm.Deleted )
					continue;

				foreach ( Mobile m in pm.AllFollowers )
				{
					BaseCreature bc = m as BaseCreature;

					if ( bc != null && !pets.Contains( bc ) )
						pets.Add( bc );
				}
			}

			for ( int i = 0; i < pets.Count; ++i )
				Check( pets[i] );
		}

		private static void Check( BaseCreature pet )
		{
			if ( pet.Deleted || !pet.Alive || pet.IsDeadPet || pet.Summoned || !pet.Controlled || pet.IsStabled )
				return;

			// Fizzle: a mount being ridden stays quiet -- no emotes, no dung.
			BaseMount mount = pet as BaseMount;

			if ( mount != null && mount.Rider != null )
				return;

			Mobile speaker = pet;

			if ( speaker.Map == null || speaker.Map == Map.Internal )
				return;

			string name = NameOf( pet );
			// Only horses poop: riding horses and pack horses.
			bool horse = ( pet is Horse || pet is PackHorse );

			if ( pet.Loyalty <= Server.Misc.CombatConfig.PetHungryLoyalty && Server.Misc.CombatConfig.PetHungryEmoteChance > Utility.RandomDouble() )
			{
				Emote( speaker, Utility.RandomBool() ? "You see {0} looking hungry" : "You see {0} looking around in confusion", name );
				speaker.PlaySound( pet.GetIdleSound() );
				return;
			}

			if ( !horse )
				return;

			if ( Server.Misc.CombatConfig.PetPoopChance > Utility.RandomDouble() )
			{
				Emote( speaker, "You see {0} poop", name );

				DecoHorseDung dung = new DecoHorseDung();
				dung.ItemID = Utility.RandomList( 0xF3B, 0xF3C );
				dung.MoveToWorld( speaker.Location, speaker.Map );
				return;
			}

			if ( Server.Misc.CombatConfig.PetGruntChance > Utility.RandomDouble() )
			{
				Emote( speaker, "You see {0} grunt and take a poop", name );
				speaker.PlaySound( pet.GetIdleSound() );
			}
		}

		private static void Emote( Mobile speaker, string format, string name )
		{
			Server.Misc.SkillEmotes.Emote( speaker, format, name );
		}

		/// <summary>"the horse" for "a horse"; a pet's own name ("Bessie") as it is.</summary>
		private static string NameOf( Mobile pet )
		{
			string name = ( pet.Name == null ) ? "" : pet.Name.Trim();

			if ( name.Length == 0 )
				return "the animal";

			string lower = name.ToLowerInvariant();

			if ( lower.StartsWith( "a " ) || lower.StartsWith( "an " ) || lower.StartsWith( "the " ) )
				return String.Concat( "the ", Server.Misc.Plural.StripArticle( name ) );

			return name;
		}
	}
}
