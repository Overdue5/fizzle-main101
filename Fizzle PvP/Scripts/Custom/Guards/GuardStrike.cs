using System;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Mobiles
{
	/// <summary>
	/// Fizzle: a called guard visibly strikes before the insta-kill. The guard
	/// faces the target, swings its weapon (archers draw and shoot) with the
	/// weapon's hit sound, and the kill -- lightning bolt and all -- lands a
	/// moment later so the swing reads on screen before the body drops.
	/// </summary>
	public static class GuardStrike
	{
		/// <summary>Gap between the swing and the kill.</summary>
		public static TimeSpan StrikeDelay = TimeSpan.FromSeconds( 0.5 );

		public static void Strike( Mobile guard, Mobile target )
		{
			if ( guard == null || target == null || guard.Deleted || target.Deleted )
				return;

			guard.Direction = guard.GetDirectionTo( target );

			BaseWeapon weapon = guard.Weapon as BaseWeapon;

			if ( weapon != null )
			{
				weapon.PlaySwingAnimation( guard );

				if ( weapon.HitSound > 0 )
					guard.PlaySound( weapon.HitSound );
			}

			Timer.DelayCall( StrikeDelay, new TimerStateCallback( Finish ), new Mobile[] { guard, target } );
		}

		private static void Finish( object state )
		{
			Mobile[] pair = (Mobile[])state;
			Mobile guard = pair[0];
			Mobile target = pair[1];

			if ( target == null || target.Deleted || !target.Alive )
				return;

			target.BoltEffect( 0 );

			if ( target is BaseCreature )
				((BaseCreature)target).NoKillAwards = true;

			target.Damage( target.HitsMax, ( guard != null && !guard.Deleted ) ? guard : null );
			target.Kill(); // just in case Damage is overridden somewhere

			if ( target.Corpse != null && !target.Player )
				target.Corpse.Delete();
		}
	}
}
