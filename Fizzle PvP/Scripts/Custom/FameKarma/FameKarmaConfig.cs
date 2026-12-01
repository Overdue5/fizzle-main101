using System;
using System.Collections.Generic;
using Server;
using Server.Mobiles;

namespace Server.Misc
{
	/* Fizzle: fame and karma rules ported from ImagineNation.
	 *
	 *  1. Name colour of wild NPCs and monsters comes from karma:
	 *       karma <= NpcKarmaRed  -> red
	 *       karma <= NpcKarmaGrey -> grey (freely attackable)
	 *       above                 -> as before (blue for humans)
	 *     Tamed and summoned creatures, vendors and escorts are left alone.
	 *  2. A creature whose script leaves karma at 0 rolls one a tick after it
	 *     is made (once its stats are set): fighters -1000..-3000 (under 150
	 *     total stats) or -1000..-5000, animals -0..-400, vendors +500..+5000.
	 *     Only new spawns; creatures already in the save keep their karma.
	 *  3. Player deaths: the dead player loses Fame / PvpDivisor; the killer
	 *     gains the victim's Fame / PvpDivisor and -Karma / PvpDivisor (made
	 *     negative for an innocent, positive for a red or grey), karma only if
	 *     the killer was in the fight. Replaces the stock report-murderer awards.
	 *     Murder counts still come from the report gump.
	 *  4. Players: karma <= PlayerKarmaRed is red (guards treat them as
	 *     murderers), karma <= PlayerKarmaGrey is grey (attackable, not
	 *     guardable). Guild allies/enemies still show green/orange over grey.
	 *
	 * All of it is tuned on the "Karma" tab of [combatconfig.
	 */
	public static class FameKarmaConfig
	{
		[CombatSetting( "Karma", "Karma name colours", "Wild NPC and monster names are red or grey by karma (thresholds below). Off: any negative karma is red." )]
		public static bool KarmaNameColours = true;

		[CombatSetting( "Karma", "Red at karma", "A wild NPC or monster at or below this karma has a red name.", 50 )]
		public static int NpcKarmaRed = -800;

		[CombatSetting( "Karma", "Grey at karma", "At or below this (and above red) the name is grey and it can be attacked freely.", 50 )]
		public static int NpcKarmaGrey = 100;

		[CombatSetting( "Karma", "Random creature karma", "Creatures whose script sets no karma roll one when spawned." )]
		public static bool RandomCreatureKarma = true;

		[CombatSetting( "Karma", "Player karma colours", "Players are grey or red by karma too (thresholds below), on top of criminal flags and murder counts." )]
		public static bool PlayerKarmaColours = true;

		[CombatSetting( "Karma", "Player red at karma", "A player at or below this karma has a red name, like a murderer.", 100 )]
		public static int PlayerKarmaRed = -9000;

		[CombatSetting( "Karma", "Player grey at karma", "A player at or below this (and above red) is grey and can be attacked freely.", 100 )]
		public static int PlayerKarmaGrey = -2500;

		[CombatSetting( "Karma", "Criminal name tag", "A criminal player's name shows \"(criminal)\" after it while the flag lasts, whatever their karma." )]
		public static bool CriminalNameTag = true;

		[CombatSetting( "Karma", "PvP fame & karma", "Player kills use the ImagineNation awards below instead of the stock ones." )]
		public static bool PvpAwards = true;

		[CombatSetting( "Karma", "PvP divisor", "Death costs Fame / this; the killer gains the victim's Fame / this and -Karma / this.", 1 )]
		public static int PvpDivisor = 10;

		#region Name colour

		/// <summary>A player red by karma alone (ImagineNation: -9000).</summary>
		public static bool IsPlayerKarmaRed( Mobile m )
		{
			return PlayerKarmaColours && m is PlayerMobile && m.AccessLevel == AccessLevel.Player && m.Karma <= PlayerKarmaRed;
		}

		/// <summary>A player grey by karma alone (ImagineNation: -2500).</summary>
		public static bool IsPlayerKarmaGrey( Mobile m )
		{
			return PlayerKarmaColours && m is PlayerMobile && m.AccessLevel == AccessLevel.Player && m.Karma <= PlayerKarmaGrey;
		}

		/// <summary>
		/// Notoriety for a wild BaseCreature from its karma, or -1 to fall through
		/// to the normal rules. Called from NotorietyHandlers.MobileNotoriety.
		/// </summary>
		public static int ComputeCreature( BaseCreature bc )
		{
			if ( bc == null || bc.Controlled || bc.Summoned )
				return -1;

			if ( !KarmaNameColours )
				return bc.Karma < 0 ? Notoriety.Murderer : -1;

			if ( bc.Karma <= NpcKarmaRed )
				return Notoriety.Murderer;

			if ( bc.Criminal )
				return Notoriety.Criminal;

			if ( bc.Karma <= NpcKarmaGrey && !IsTownsfolk( bc ) )
				return Notoriety.CanBeAttacked;

			return -1;
		}

		/// <summary>NPCs that keep their stock colour whatever their karma.</summary>
		private static bool IsTownsfolk( BaseCreature bc )
		{
			return bc is BaseVendor || bc is BaseEscortable || bc.InitialInnocent || bc.Blessed
				|| bc.AI == AIType.AI_Vendor || bc.AI == AIType.AI_Healer;
		}

		#endregion

		#region Random karma

		/// <summary>
		/// Called from the BaseCreature constructor. The roll waits one tick so the
		/// script's constructor has set stats and any karma of its own first.
		/// </summary>
		public static void QueueKarmaRoll( BaseCreature bc )
		{
			if ( RandomCreatureKarma )
				Timer.DelayCall( TimeSpan.Zero, new TimerStateCallback( RollKarma_Callback ), bc );
		}

		private static void RollKarma_Callback( object state )
		{
			BaseCreature bc = (BaseCreature) state;

			if ( bc.Deleted || bc.Karma != 0 || bc.Controlled || bc.Summoned )
				return;

			RollKarma( bc );
		}

		public static void RollKarma( BaseCreature bc )
		{

			AIType ai = bc.AI;

			if ( IsFighter( bc ) )
			{
				if ( bc.RawStatTotal < 150 )
					bc.Karma = -Utility.RandomMinMax( 1000, 3000 );
				else
					bc.Karma = -Utility.RandomMinMax( 1000, 5000 );
			}
			else if ( ai == AIType.AI_Animal )
				bc.Karma = -Utility.RandomMinMax( 0, 400 );
			else if ( ai == AIType.AI_Vendor )
				bc.Karma = Utility.RandomMinMax( 500, 5000 );
		}

		private static bool IsFighter( BaseCreature bc )
		{
			if ( bc.FightMode == FightMode.None )
				return false;

			switch ( bc.AI )
			{
				case AIType.AI_Melee:
				case AIType.AI_Archer:
				case AIType.AI_Mage:
				case AIType.AI_Berserk:
				case AIType.AI_Predator:
					return true;
			}

			return false;
		}

		#endregion

		#region Player kills

		/// <summary>Called on every player death when PvpAwards is on.</summary>
		public static void OnPlayerDeath( Mobile killed )
		{
			int divisor = Math.Max( 1, PvpDivisor );

			// Every death costs fame, whoever or whatever did it.
			Titles.AwardFame( killed, -( killed.Fame / divisor ), false );

			Mobile killer = killed.LastKiller;

			if ( killer is BaseCreature )
			{
				BaseCreature pet = (BaseCreature)killer;

				if ( pet.Controlled && pet.ControlMaster != null )
					killer = pet.ControlMaster;
				else
					return; // monsters get nothing
			}

			if ( killer == null || killer == killed || !killer.Player || !killer.InRange( killed.Location, 15 ) )
				return;

			bool inFight = NotorietyHandlers.CheckAggressor( killed.Aggressors, killer ) || NotorietyHandlers.CheckAggressed( killed.Aggressors, killer );

			/* ImagineNation asked for killer.Combatant == killed. A mage finishing
			 * someone with a spell often has no combatant set, so being in the
			 * fight (aggressor either way) counts too.
			 */
			if ( killer.Combatant != killed && !inFight )
				return;

			int n = Notoriety.Compute( killer, killed );

			bool innocent = ( n == Notoriety.Innocent );
			bool war = ( n == Notoriety.Enemy || n == Notoriety.Ally );
			bool evil = ( n == Notoriety.Criminal || n == Notoriety.Murderer || n == Notoriety.CanBeAttacked );

			int fameAward = killed.Fame / divisor;
			int karmaAward = -killed.Karma / divisor;

			if ( innocent && karmaAward > 0 )
				karmaAward = -karmaAward;
			else if ( evil && karmaAward < 0 )
				karmaAward = -karmaAward;

			if ( !war && inFight && karmaAward != 0 )
				Titles.AwardKarma( killer, karmaAward, true );

			if ( fameAward > 0 )
				Titles.AwardFame( killer, fameAward, true );
		}

		#endregion
	}
}
