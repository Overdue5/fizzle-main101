// =====================================================================
//  PvX stats
//  Counts every player's PvP kills/deaths and PvM kills/deaths, saved in
//  Saves/PvXSystem/Stats.bin. The PvX leaderboard (PvXBoard.cs) reads it.
//
//  PvP kill   : a player (or their pet/summon) lands the killing blow on
//               another player. Kills between characters on the same
//               account don't count, so nobody can farm their own alts.
//  PvP death  : a player is killed by another player (or their pet).
//  PvM kill   : a player (or their pet/summon) kills a wild creature.
//               Killing someone's pet or summon doesn't count.
//  PvM death  : a player is killed by a wild creature.
//  Streaks    : kills in a row without dying, kept apart for PvP and PvM,
//               with the best streak ever. Any death ends both streaks.
//  Staff are never counted or listed.
// =====================================================================

using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Mobiles;

namespace Server.Custom.PvX
{
	public class PvXEntry
	{
		public int PvPKills;
		public int PvPDeaths;
		public int PvMKills;
		public int PvMDeaths;

		public int PvPStreak;		// PvP kills since your last death
		public int PvPBestStreak;
		public int PvMStreak;		// PvM kills since your last death
		public int PvMBestStreak;

		public void AddPvPKill()
		{
			PvPKills++;
			PvPStreak++;

			if ( PvPStreak > PvPBestStreak )
				PvPBestStreak = PvPStreak;
		}

		public void AddPvMKill()
		{
			PvMKills++;
			PvMStreak++;

			if ( PvMStreak > PvMBestStreak )
				PvMBestStreak = PvMStreak;
		}

		/// <summary>Dying ends both streaks.</summary>
		public void EndStreaks()
		{
			PvPStreak = 0;
			PvMStreak = 0;
		}
	}

	public static class PvXStats
	{
		private static Dictionary<int, PvXEntry> m_Stats = new Dictionary<int, PvXEntry>();

		private static string SaveDir = Core.SavePath( "PvXSystem" );
		private static string SavePath = Path.Combine( SaveDir, "Stats.bin" );

		public static void Configure()
		{
			EventSink.WorldLoad += new WorldLoadEventHandler( OnLoad );
			EventSink.WorldSave += new WorldSaveEventHandler( OnSave );
		}

		public static void Initialize()
		{
			EventSink.PlayerDeath += new PlayerDeathEventHandler( OnPlayerDeath );
		}

		// -----------------------------------------------------------------
		//  LOOKUPS
		// -----------------------------------------------------------------

		public static PvXEntry Get( Mobile m )
		{
			PvXEntry e;

			if ( m != null && m_Stats.TryGetValue( m.Serial.Value, out e ) )
				return e;

			return null;
		}

		private static PvXEntry GetOrCreate( Mobile m )
		{
			PvXEntry e;

			if ( !m_Stats.TryGetValue( m.Serial.Value, out e ) )
			{
				e = new PvXEntry();
				m_Stats[m.Serial.Value] = e;
			}

			return e;
		}

		/// <summary>Players who show up on the boards: existing, non-staff player characters.</summary>
		public static bool IsListed( Mobile m )
		{
			return m != null && !m.Deleted && m is PlayerMobile && m.AccessLevel == AccessLevel.Player;
		}

		/// <summary>Every listed player with stats, as (mobile, entry) pairs.</summary>
		public static List<KeyValuePair<Mobile, PvXEntry>> GetAll()
		{
			List<KeyValuePair<Mobile, PvXEntry>> list = new List<KeyValuePair<Mobile, PvXEntry>>();

			foreach ( KeyValuePair<int, PvXEntry> kv in m_Stats )
			{
				Mobile m = World.FindMobile( kv.Key );

				if ( IsListed( m ) )
					list.Add( new KeyValuePair<Mobile, PvXEntry>( m, kv.Value ) );
			}

			return list;
		}

		// -----------------------------------------------------------------
		//  COUNTING
		// -----------------------------------------------------------------

		/// <summary>The player behind a killer: the killer itself, or the master of a pet or summon.</summary>
		private static Mobile ResolvePlayer( Mobile killer )
		{
			if ( killer is BaseCreature )
				killer = ((BaseCreature)killer).GetMaster();

			return ( killer is PlayerMobile ) ? killer : null;
		}

		/// <summary>Who landed the killing blow, ignoring stale damage.</summary>
		private static Mobile FindKiller( Mobile victim )
		{
			Mobile killer = victim.LastKiller;

			if ( killer == null || killer == victim || victim.FindDamageEntryFor( killer ) == null )
				killer = victim.FindMostRecentDamager( false );

			return killer;
		}

		private static void OnPlayerDeath( PlayerDeathEventArgs e )
		{
			Mobile victim = e.Mobile;

			if ( !( victim is PlayerMobile ) || victim.AccessLevel > AccessLevel.Player )
				return;

			// Any death ends the victim's streaks, whoever (or whatever) killed them.
			PvXEntry dead = Get( victim );

			if ( dead != null )
				dead.EndStreaks();

			Mobile killer = FindKiller( victim );

			if ( killer == null || killer == victim )
				return;

			Mobile player = ResolvePlayer( killer );

			if ( player != null )
			{
				if ( player == victim || player.AccessLevel > AccessLevel.Player )
					return;

				// No farming your own characters.
				if ( player.Account != null && player.Account == victim.Account )
					return;

				GetOrCreate( player ).AddPvPKill();
				GetOrCreate( victim ).PvPDeaths++;
			}
			else if ( killer is BaseCreature )
			{
				GetOrCreate( victim ).PvMDeaths++;
			}
		}

		/// <summary>Called from BaseCreature.OnDeath.</summary>
		public static void OnCreatureDeath( BaseCreature creature )
		{
			if ( creature == null || creature.GetMaster() != null )
				return;	// someone's pet or summon -- not PvM

			Mobile player = ResolvePlayer( FindKiller( creature ) );

			if ( player == null || player.AccessLevel > AccessLevel.Player )
				return;

			GetOrCreate( player ).AddPvMKill();
		}

		// -----------------------------------------------------------------
		//  SAVE / LOAD
		// -----------------------------------------------------------------

		private static void OnSave( WorldSaveEventArgs e )
		{
			try
			{
				if ( !Directory.Exists( SaveDir ) )
					Directory.CreateDirectory( SaveDir );

				using ( FileStream fs = new FileStream( SavePath, FileMode.Create, FileAccess.Write ) )
				{
					BinaryWriter w = new BinaryWriter( fs );

					w.Write( (int)1 ); // version 1: streaks
					w.Write( m_Stats.Count );

					foreach ( KeyValuePair<int, PvXEntry> kv in m_Stats )
					{
						w.Write( kv.Key );
						w.Write( kv.Value.PvPKills );
						w.Write( kv.Value.PvPDeaths );
						w.Write( kv.Value.PvMKills );
						w.Write( kv.Value.PvMDeaths );
						w.Write( kv.Value.PvPStreak );
						w.Write( kv.Value.PvPBestStreak );
						w.Write( kv.Value.PvMStreak );
						w.Write( kv.Value.PvMBestStreak );
					}

					w.Flush();
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "PvXStats: failed to save: {0}", ex.Message );
			}
		}

		private static void OnLoad()
		{
			m_Stats.Clear();

			if ( !File.Exists( SavePath ) )
				return;

			try
			{
				using ( FileStream fs = new FileStream( SavePath, FileMode.Open, FileAccess.Read ) )
				{
					BinaryReader r = new BinaryReader( fs );

					int version = r.ReadInt32();
					int count = r.ReadInt32();

					for ( int i = 0; i < count; ++i )
					{
						int serial = r.ReadInt32();

						PvXEntry e = new PvXEntry();
						e.PvPKills = r.ReadInt32();
						e.PvPDeaths = r.ReadInt32();
						e.PvMKills = r.ReadInt32();
						e.PvMDeaths = r.ReadInt32();

						if ( version >= 1 )
						{
							e.PvPStreak = r.ReadInt32();
							e.PvPBestStreak = r.ReadInt32();
							e.PvMStreak = r.ReadInt32();
							e.PvMBestStreak = r.ReadInt32();
						}

						// Drop characters that no longer exist.
						if ( World.FindMobile( serial ) != null )
							m_Stats[serial] = e;
					}
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "PvXStats: failed to load: {0}", ex.Message );
			}
		}
	}
}
