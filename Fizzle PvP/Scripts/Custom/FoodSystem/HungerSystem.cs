// =====================================================================
//  Fizzle: hunger.
//
//  Players must eat once every 24 hours of online time. Hunger is the
//  stock 0-20 value saved on every character (Mobile.Hunger); eating food
//  raises it the usual way (Food.FillHunger). This system only replaces how
//  it drops and what happens when it runs out:
//
//    20 .. 6   fed, nothing happens
//     5 .. 1   hungry: "*You are feeling hungry*" each time it drops
//     0        starving: every minute lose a little health (never below
//              half of max), hurt sound + animation, and the emote
//              "*You are starving*" / "*You see Name starving*".
//              Health won't regenerate above half, and skill gain is halved.
//
//  Staff are left out unless [HungerStaff is turned on.
//  Players: [Hunger shows their own hunger.
//  Admin test commands: [HungerTarget, [SetHunger, [HungerTick, [HungerSpeed,
//  [HungerStaff (see Initialize).
// =====================================================================
using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Misc
{
	public static class HungerSystem
	{
		/// <summary>Hunger of a full belly (stock maximum).</summary>
		public const int MaxHunger = 20;

		/// <summary>From full to starving takes this long, online.</summary>
		public static TimeSpan FullDuration = TimeSpan.FromHours( 24 );

		/// <summary>At or below this the player is told they are hungry.</summary>
		public static int HungryAt = 5;

		/// <summary>How often a starving player is hurt.</summary>
		public static TimeSpan StarveInterval = TimeSpan.FromMinutes( 1.0 );

		/// <summary>Health lost per starve tick, as a share of max health (at least 1).</summary>
		public static double StarveLossPercent = 0.02;

		/// <summary>Starving never takes a player below this share of max health.</summary>
		public static double StarveFloor = 0.5;

		/// <summary>Skill gain chance is multiplied by this while starving.</summary>
		public static double StarvingGainFactor = 0.5;

		/// <summary>Testing: time runs this many times faster ([HungerSpeed). Not saved.</summary>
		public static double Speed = 1.0;

		/// <summary>Testing: staff get hungry too ([HungerStaff). Not saved.</summary>
		public static bool AffectStaff = false;

		private static readonly TimeSpan TickRate = TimeSpan.FromSeconds( 5.0 );

		/// <summary>Online time banked toward the next hunger drop and the next starve tick.</summary>
		private class State
		{
			public double DecaySeconds;
			public double StarveSeconds;
		}

		private static Dictionary<Mobile, State> m_States = new Dictionary<Mobile, State>();

		/// <summary>Time for one point of hunger to drop: 24 h / 20 = 72 min.</summary>
		public static TimeSpan DecayInterval
		{
			get{ return TimeSpan.FromSeconds( FullDuration.TotalSeconds / MaxHunger ); }
		}

		public static void Initialize()
		{
			Timer.DelayCall( TickRate, TickRate, new TimerCallback( OnTick ) );

			EventSink.Login += new LoginEventHandler( OnLogin );

			CommandSystem.Register( "Hunger", AccessLevel.Player, new CommandEventHandler( PlayerHunger_OnCommand ) );
			CommandSystem.Register( "HungerTarget", AccessLevel.Administrator, new CommandEventHandler( Hunger_OnCommand ) );
			CommandSystem.Register( "SetHunger", AccessLevel.Administrator, new CommandEventHandler( SetHunger_OnCommand ) );
			CommandSystem.Register( "HungerTick", AccessLevel.Administrator, new CommandEventHandler( HungerTick_OnCommand ) );
			CommandSystem.Register( "HungerSpeed", AccessLevel.Administrator, new CommandEventHandler( HungerSpeed_OnCommand ) );
			CommandSystem.Register( "HungerStaff", AccessLevel.Administrator, new CommandEventHandler( HungerStaff_OnCommand ) );
		}

		#region Rules

		/// <summary>True for characters this system applies to.</summary>
		public static bool Affects( Mobile m )
		{
			if ( !( m is PlayerMobile ) || m.Deleted || !m.Alive )
				return false;

			if ( m.AccessLevel > AccessLevel.Player && !AffectStaff )
				return false;

			return true;
		}

		public static bool IsHungry( Mobile m )
		{
			return Affects( m ) && m.Hunger <= HungryAt;
		}

		public static bool IsStarving( Mobile m )
		{
			return Affects( m ) && m.Hunger <= 0;
		}

		/// <summary>The lowest health starving can take this player to.</summary>
		public static int Floor( Mobile m )
		{
			return (int)Math.Ceiling( m.HitsMax * StarveFloor );
		}

		/// <summary>Used by PlayerMobile.CanRegenHits: a starving player only regenerates up to half.</summary>
		public static bool CanRegenHits( Mobile m )
		{
			return !IsStarving( m ) || m.Hits < Floor( m );
		}

		/// <summary>Used by SkillCheck: halves the gain chance while starving.</summary>
		public static double ScaleGain( Mobile m, double chance )
		{
			return IsStarving( m ) ? chance * StarvingGainFactor : chance;
		}

		#endregion

		#region Ticking

		private static State GetState( Mobile m )
		{
			State state;

			if ( !m_States.TryGetValue( m, out state ) )
				m_States[m] = state = new State();

			return state;
		}

		private static void OnTick()
		{
			double seconds = TickRate.TotalSeconds * Speed;

			List<Mobile> online = new List<Mobile>();

			foreach ( NetState ns in NetState.Instances )
			{
				if ( ns.Mobile != null )
					online.Add( ns.Mobile );
			}

			foreach ( Mobile m in online )
			{
				if ( Affects( m ) )
					Advance( m, seconds );
			}

			// Forget deleted characters.
			if ( m_States.Count > 0 )
			{
				List<Mobile> gone = null;

				foreach ( Mobile m in m_States.Keys )
				{
					if ( m.Deleted )
					{
						if ( gone == null )
							gone = new List<Mobile>();

						gone.Add( m );
					}
				}

				if ( gone != null )
				{
					foreach ( Mobile m in gone )
						m_States.Remove( m );
				}
			}
		}

		private static void Advance( Mobile m, double seconds )
		{
			State state = GetState( m );

			if ( m.Hunger > 0 )
			{
				state.StarveSeconds = 0;
				state.DecaySeconds += seconds;

				double interval = DecayInterval.TotalSeconds;

				while ( state.DecaySeconds >= interval && m.Hunger > 0 )
				{
					state.DecaySeconds -= interval;
					DropHunger( m );
				}
			}
			else
			{
				state.DecaySeconds = 0;
				state.StarveSeconds += seconds;

				double interval = StarveInterval.TotalSeconds;

				if ( state.StarveSeconds >= interval )
				{
					state.StarveSeconds = 0;
					Starve( m );
				}
			}
		}

		/// <summary>One point of hunger goes, with a warning when it gets low.</summary>
		public static void DropHunger( Mobile m )
		{
			if ( m.Hunger <= 0 )
				return;

			m.Hunger -= 1;

			if ( m.Hunger <= 0 )
				Starve( m );
			else if ( m.Hunger <= HungryAt )
				SayHungry( m );
		}

		private static void SayHungry( Mobile m )
		{
			if ( m.Map == null || m.Map == Map.Internal )
				return;

			m.LocalOverheadMessage( MessageType.Emote, SkillEmotes.Hue, true, "*You are feeling hungry*" );
		}

		/// <summary>The starving tick: emote, hurt sound and animation, and a little health lost down to half.</summary>
		public static void Starve( Mobile m )
		{
			if ( !Affects( m ) )
				return;

			SkillEmotes.EmoteSplit( m, "You are starving", "You see {0} starving", m.Name );

			int floor = Floor( m );

			if ( m.Hits > floor )
			{
				int loss = Math.Max( 1, (int)Math.Round( m.HitsMax * StarveLossPercent ) );

				m.Hits = Math.Max( floor, m.Hits - loss );

				m.PlaySound( m.GetHurtSound() );

				if ( !m.Mounted ) // no "take a hit" animation exists for riders
					m.Animate( 20, 5, 1, true, false, 0 );
			}
		}

		private static void OnLogin( LoginEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( !Affects( m ) )
				return;

			if ( m.Hunger <= 0 )
				m.SendMessage( SkillEmotes.Hue, "You are starving! Eat something soon." );
			else if ( m.Hunger <= HungryAt )
				m.SendMessage( SkillEmotes.Hue, "You are feeling hungry." );
		}

		#endregion

		#region Commands

		public static string Describe( Mobile m )
		{
			if ( m.Hunger <= 0 )
				return "starving";

			if ( m.Hunger <= HungryAt )
				return "hungry";

			return "fed";
		}

		private static string Time( TimeSpan t )
		{
			if ( t.TotalHours >= 1 )
				return String.Format( "{0}h {1:D2}m", (int)t.TotalHours, t.Minutes );

			if ( t.TotalMinutes >= 1 )
				return String.Format( "{0}m {1:D2}s", (int)t.TotalMinutes, t.Seconds );

			return String.Format( "{0}s", Math.Max( 0, (int)t.TotalSeconds ) );
		}

		private static void Pick( Mobile from, string prompt, Action<Mobile> act )
		{
			from.SendMessage( prompt );
			from.Target = new PlayerTarget( act );
		}

		private class PlayerTarget : Target
		{
			private Action<Mobile> m_Act;

			public PlayerTarget( Action<Mobile> act ) : base( 15, false, TargetFlags.None )
			{
				m_Act = act;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				if ( targeted is PlayerMobile )
					m_Act( (Mobile)targeted );
				else
					from.SendMessage( "That is not a player." );
			}
		}

		/// <summary>Grey system text, the same as every other message.</summary>
		private const int PlayerHue = 0x3B2;

		[Usage( "Hunger" )]
		[Description( "Shows how hungry you are and how long until that changes." )]
		private static void PlayerHunger_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( !Affects( m ) )
			{
				m.SendMessage( PlayerHue, "You don't get hungry." );
				return;
			}

			State state = GetState( m );
			double speed = Math.Max( 0.0001, Speed );
			double interval = DecayInterval.TotalSeconds;
			double nextDrop = ( interval - state.DecaySeconds ) / speed;

			m.SendMessage( PlayerHue, "Hunger: {0}/{1} ({2})", m.Hunger, MaxHunger, Describe( m ) );

			if ( m.Hunger <= 0 )
			{
				m.SendMessage( PlayerHue, "You are starving. Eat something!" );
			}
			else if ( m.Hunger <= HungryAt )
			{
				double toStarve = nextDrop + ( m.Hunger - 1 ) * interval / speed;
				m.SendMessage( PlayerHue, "You will be starving in {0}. Eat something soon.", Time( TimeSpan.FromSeconds( toStarve ) ) );
			}
			else
			{
				double toHungry = nextDrop + ( m.Hunger - 1 - HungryAt ) * interval / speed;
				m.SendMessage( PlayerHue, "You will be hungry in {0}.", Time( TimeSpan.FromSeconds( toHungry ) ) );
			}
		}

		[Usage( "HungerTarget" )]
		[Description( "Target a player to see their hunger, state and how long until the next change." )]
		private static void Hunger_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			Pick( from, "Whose hunger do you want to see?", delegate( Mobile m )
			{
				State state = GetState( m );
				double speed = Math.Max( 0.0001, Speed );

				from.SendMessage( 0x35, "{0}: hunger {1}/{2} ({3}){4}", m.Name, m.Hunger, MaxHunger, Describe( m ), Affects( m ) ? "" : " - not affected (staff or dead)" );

				if ( m.Hunger > 0 )
				{
					double left = ( DecayInterval.TotalSeconds - state.DecaySeconds ) / speed;
					double toStarve = ( left + ( m.Hunger - 1 ) * DecayInterval.TotalSeconds / speed );

					from.SendMessage( 0x35, "Next drop in {0}, starving in {1}.", Time( TimeSpan.FromSeconds( left ) ), Time( TimeSpan.FromSeconds( toStarve ) ) );
				}
				else
				{
					double left = ( StarveInterval.TotalSeconds - state.StarveSeconds ) / speed;

					from.SendMessage( 0x35, "Next starve tick in {0}. Health {1}/{2}, won't go below {3}.", Time( TimeSpan.FromSeconds( left ) ), m.Hits, m.HitsMax, Floor( m ) );
				}

				from.SendMessage( 0x35, "Speed x{0}, staff affected: {1}.", Speed, AffectStaff ? "yes" : "no" );
			} );
		}

		[Usage( "SetHunger <0-20>" )]
		[Description( "Sets a player's hunger. 20 is full, 5 or less is hungry, 0 is starving." )]
		private static void SetHunger_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( e.Length != 1 )
			{
				from.SendMessage( "Usage: SetHunger <0-20>  (20 full, {0} or less hungry, 0 starving)", HungryAt );
				return;
			}

			int value = Math.Max( 0, Math.Min( MaxHunger, e.GetInt32( 0 ) ) );

			Pick( from, String.Format( "Set whose hunger to {0}?", value ), delegate( Mobile m )
			{
				m.Hunger = value;

				State state = GetState( m );
				state.DecaySeconds = 0;
				state.StarveSeconds = 0;

				from.SendMessage( 0x35, "{0}'s hunger is now {1} ({2}).", m.Name, value, Describe( m ) );
			} );
		}

		[Usage( "HungerTick" )]
		[Description( "Runs one hunger step on a player now: drops hunger by 1, or if starving, one starve tick." )]
		private static void HungerTick_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			Pick( from, "Run a hunger tick on whom?", delegate( Mobile m )
			{
				if ( !Affects( m ) )
				{
					from.SendMessage( "Hunger doesn't apply to them (staff or dead). Use [HungerStaff to include staff." );
					return;
				}

				if ( m.Hunger > 0 )
					DropHunger( m );
				else
					Starve( m );

				from.SendMessage( 0x35, "{0}: hunger {1} ({2}), health {3}/{4}.", m.Name, m.Hunger, Describe( m ), m.Hits, m.HitsMax );
			} );
		}

		[Usage( "HungerSpeed <multiplier>" )]
		[Description( "Testing: makes hunger run faster for everyone, e.g. 720 turns 24 hours into 2 minutes. 1 is normal." )]
		private static void HungerSpeed_OnCommand( CommandEventArgs e )
		{
			if ( e.Length != 1 )
			{
				e.Mobile.SendMessage( "Usage: HungerSpeed <multiplier>  (now x{0}; 1 is normal)", Speed );
				return;
			}

			double speed = e.GetDouble( 0 );

			if ( speed <= 0 )
			{
				e.Mobile.SendMessage( "The multiplier must be more than 0." );
				return;
			}

			Speed = speed;
			e.Mobile.SendMessage( 0x35, "Hunger now runs x{0}: full to starving in {1}, a starve tick every {2}. Resets to x1 on restart.",
				speed, Time( TimeSpan.FromSeconds( FullDuration.TotalSeconds / speed ) ), Time( TimeSpan.FromSeconds( StarveInterval.TotalSeconds / speed ) ) );
		}

		[Usage( "HungerStaff" )]
		[Description( "Testing: turns hunger on or off for staff characters." )]
		private static void HungerStaff_OnCommand( CommandEventArgs e )
		{
			AffectStaff = !AffectStaff;
			e.Mobile.SendMessage( 0x35, "Staff {0} get hungry now. Resets to off on restart.", AffectStaff ? "do" : "don't" );
		}

		#endregion
	}
}
