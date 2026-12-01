using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.VeteranSystem
{
	public enum VeteranRank
	{
		Newbie,
		Novice,
		Seasoned,
		Veteran,
		SuperiorPlayer,
		LegendaryPlayer,
		ElitePlayer
	}

	public class VeteranRankInfo
	{
		public VeteranRank Rank;
		public string Title;
		public TimeSpan Required;
		public int Hue;

		public VeteranRankInfo( VeteranRank rank, string title, double hours, int hue )
		{
			Rank = rank;
			Title = title;
			Required = TimeSpan.FromHours( hours );
			Hue = hue;
		}
	}

	/// <summary>
	/// Playtime ranks. Every character starts as a Newbie and climbs the ladder
	/// purely on time spent logged in (PlayerMobile.GameTime, which the server
	/// already saves), so nothing new is written to the save files.
	///
	/// The rank is shown above the player's name when they are single-clicked:
	///
	///   [Newbie]
	///   TesterPlayer
	///
	/// Players type [veteran (or [rank / [playtime) to see their progress.
	/// </summary>
	public static class VeteranSystem
	{
		/// <summary>Turn the whole system on or off.</summary>
		public static bool Enabled = true;

		/// <summary>Show the rank above the name for staff characters too.</summary>
		public static bool ShowForStaff = false;

		/// <summary>Announce a new rank to everyone online, not just the player.</summary>
		public static bool BroadcastRankUps = true;

		/// <summary>How often online players are checked for a new rank.</summary>
		public static TimeSpan CheckInterval = TimeSpan.FromMinutes( 1.0 );

		/// <summary>
		/// The ladder, lowest first. Change the hours (third value) or the hue of
		/// the overhead title (fourth value) here.
		/// </summary>
		public static readonly VeteranRankInfo[] Ranks = new VeteranRankInfo[]
		{
			new VeteranRankInfo( VeteranRank.Newbie,          "Newbie",            0.0, 0x3B2 ), // grey
			new VeteranRankInfo( VeteranRank.Novice,          "Novice",           15.0, 0x59  ), // light blue
			new VeteranRankInfo( VeteranRank.Seasoned,        "Seasoned",         30.0, 0x3F  ), // green
			new VeteranRankInfo( VeteranRank.Veteran,         "Veteran",          60.0, 0x35  ), // yellow
			new VeteranRankInfo( VeteranRank.SuperiorPlayer,  "Superior Player", 100.0, 0x2B  ), // orange
			new VeteranRankInfo( VeteranRank.LegendaryPlayer, "Legendary Player",250.0, 0x21  ), // red
			new VeteranRankInfo( VeteranRank.ElitePlayer,     "Elite Player",    500.0, 0x501 )  // gold
		};

		private static Dictionary<Mobile, VeteranRank> m_KnownRanks = new Dictionary<Mobile, VeteranRank>();

		public static void Initialize()
		{
			if ( !Enabled )
				return;

			CommandSystem.Register( "Veteran", AccessLevel.Player, new CommandEventHandler( Veteran_OnCommand ) );
			CommandSystem.Register( "Rank", AccessLevel.Player, new CommandEventHandler( Veteran_OnCommand ) );
			CommandSystem.Register( "Playtime", AccessLevel.Player, new CommandEventHandler( Veteran_OnCommand ) );

			EventSink.Login += new LoginEventHandler( OnLogin );
			EventSink.Logout += new LogoutEventHandler( OnLogout );

			Timer.DelayCall( CheckInterval, CheckInterval, new TimerCallback( CheckOnline ) );
		}

		[Usage( "Veteran" )]
		[Aliases( "Rank", "Playtime" )]
		[Description( "Shows your playtime rank and how long until the next one." )]
		private static void Veteran_OnCommand( CommandEventArgs e )
		{
			PlayerMobile pm = e.Mobile as PlayerMobile;

			if ( pm == null )
				return;

			pm.CloseGump( typeof( VeteranGump ) );
			pm.SendGump( new VeteranGump( pm ) );
		}

		public static TimeSpan GetPlayTime( Mobile m )
		{
			PlayerMobile pm = m as PlayerMobile;

			return pm == null ? TimeSpan.Zero : pm.GameTime;
		}

		public static VeteranRankInfo GetInfo( VeteranRank rank )
		{
			return Ranks[(int)rank];
		}

		public static VeteranRankInfo GetRank( Mobile m )
		{
			TimeSpan played = GetPlayTime( m );
			VeteranRankInfo result = Ranks[0];

			for ( int i = 0; i < Ranks.Length; ++i )
			{
				if ( played >= Ranks[i].Required )
					result = Ranks[i];
			}

			return result;
		}

		/// <summary>The next rank up, or null at the top of the ladder.</summary>
		public static VeteranRankInfo GetNextRank( Mobile m )
		{
			int index = (int)GetRank( m ).Rank + 1;

			return index < Ranks.Length ? Ranks[index] : null;
		}

		/// <summary>Progress from the current rank to the next, 0.0 to 1.0.</summary>
		public static double GetProgress( Mobile m )
		{
			VeteranRankInfo cur = GetRank( m );
			VeteranRankInfo next = GetNextRank( m );

			if ( next == null )
				return 1.0;

			double span = ( next.Required - cur.Required ).TotalSeconds;
			double done = ( GetPlayTime( m ) - cur.Required ).TotalSeconds;

			if ( span <= 0 )
				return 1.0;

			return Math.Max( 0.0, Math.Min( 1.0, done / span ) );
		}

		public static bool ShowsTitle( Mobile m )
		{
			return Enabled && m is PlayerMobile && ( ShowForStaff || m.AccessLevel == AccessLevel.Player );
		}

		/// <summary>
		/// Called from PlayerMobile.OnSingleClick just before the name label is
		/// sent, so the rank lands directly above the name.
		/// </summary>
		public static void SendOverheadTitle( Mobile m, Mobile from )
		{
			if ( from == null || from.NetState == null || !ShowsTitle( m ) )
				return;

			VeteranRankInfo info = GetRank( m );

			m.PrivateOverheadMessage( MessageType.Label, info.Hue, true, String.Format( "[{0}]", info.Title ), from.NetState );
		}

		public static string FormatTime( TimeSpan ts )
		{
			if ( ts < TimeSpan.Zero )
				ts = TimeSpan.Zero;

			int hours = (int)ts.TotalHours;

			return String.Format( "{0}h {1:D2}m", hours, ts.Minutes );
		}

		private static void OnLogin( LoginEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( !( m is PlayerMobile ) )
				return;

			m_KnownRanks[m] = GetRank( m ).Rank;

			VeteranCoins.Check( (PlayerMobile) m );
		}

		private static void OnLogout( LogoutEventArgs e )
		{
			if ( e.Mobile != null )
				m_KnownRanks.Remove( e.Mobile );
		}

		private static void CheckOnline()
		{
			List<NetState> states = NetState.Instances;

			for ( int i = 0; i < states.Count; ++i )
			{
				PlayerMobile pm = states[i].Mobile as PlayerMobile;

				if ( pm == null || pm.Deleted )
					continue;

				VeteranCoins.Check( pm ); // 10 veteran coins per hour played

				VeteranRank now = GetRank( pm ).Rank;
				VeteranRank known;

				if ( !m_KnownRanks.TryGetValue( pm, out known ) )
				{
					m_KnownRanks[pm] = now;
					continue;
				}

				if ( now > known )
				{
					m_KnownRanks[pm] = now;
					OnRankUp( pm, GetInfo( now ) );
				}
			}
		}

		private static void OnRankUp( PlayerMobile pm, VeteranRankInfo info )
		{
			pm.SendMessage( info.Hue, "You have reached the rank of {0}!", info.Title );
			pm.FixedParticles( 0x376A, 9, 32, 5030, EffectLayer.Waist );
			pm.PlaySound( 0x1F7 );

			if ( BroadcastRankUps && ShowsTitle( pm ) )
			{
				string text = String.Format( "{0} has reached the rank of {1}!", pm.Name, info.Title );
				List<NetState> states = NetState.Instances;

				for ( int i = 0; i < states.Count; ++i )
				{
					Mobile m = states[i].Mobile;

					if ( m != null && m != pm )
						m.SendMessage( info.Hue, text );
				}
			}
		}
	}
}
