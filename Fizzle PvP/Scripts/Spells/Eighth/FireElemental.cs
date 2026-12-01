using System;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Spells.Eighth
{
	public class FireElementalSpell : MagerySpell
	{
		private static SpellInfo m_Info = new SpellInfo(
				"Fire Elemental", "Kal Vas Xen Flam",
				269,
				9050,
				false,
				Reagent.Bloodmoss,
				Reagent.MandrakeRoot,
				Reagent.SpidersSilk,
				Reagent.SulfurousAsh
			);

		public override SpellCircle Circle { get { return SpellCircle.Eighth; } }

		/// <summary>One of the few spells a solid hit still ruins.</summary>
		public override bool BreaksOnDisturb{ get{ return true; } }

		public FireElementalSpell( Mobile caster, Item scroll ) : base( caster, scroll, m_Info )
		{
		}

		/// <summary>Fizzle: this summon takes 4 follower slots (the creature's ControlSlots).</summary>
		public const int SummonSlots = 4;

		public override bool CheckCast()
		{
			if ( !base.CheckCast() )
				return false;

			if ( (Caster.Followers + SummonSlots) > Caster.FollowersMax )
			{
				Caster.SendLocalizedMessage( 1049645 ); // You have too many followers to summon that creature.
				return false;
			}

			return true;
		}

		public override void OnCast()
		{
			// Fizzle: check again as the spell goes off -- with target-first
			// casting you could tame or summon something during the cast.
			if ( (Caster.Followers + SummonSlots) > Caster.FollowersMax )
				Caster.SendLocalizedMessage( 1049645 ); // You have too many followers to summon that creature.
			else if ( CheckSequence() )
			{
				TimeSpan duration = TimeSpan.FromSeconds( (2 * Caster.Skills.Magery.Fixed) / 5 );

				if ( Core.AOS )
					SpellHelper.Summon( new SummonedFireElemental(), Caster, 0x217, duration, false, false );
				else
					SpellHelper.Summon( new FireElemental(), Caster, 0x217, duration, false, false );
			}

			FinishSequence();
		}
	}
}