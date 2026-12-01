using System;
using Server.Targeting;
using Server.Items;
using Server.Network;
using Server.Multis;

namespace Server.SkillHandlers
{
	public class Hiding
	{
		private static bool m_CombatOverride;

		public static bool CombatOverride
		{
			get{ return m_CombatOverride; }
			set{ m_CombatOverride = value; }
		}

		public static void Initialize()
		{
			SkillInfo.Table[21].Callback = new SkillUseCallback( OnUse );
		}

		/// <summary>Fizzle: how far away a fight still counts as being in combat.</summary>
		public const int CombatRange = 18;

		/// <summary>
		/// Fizzle: you are in combat if you have a living combat target within
		/// 18 tiles, or anyone within 18 tiles has you as their target. Used by
		/// Hiding and Stealth, which can't be used in combat. CombatOverride
		/// turns it off.
		/// </summary>
		public static bool InCombat( Mobile m )
		{
			if ( m_CombatOverride || m == null || m.Map == null )
				return false;

			Mobile c = m.Combatant;

			if ( c != null && !c.Deleted && c.Alive && c.Map == m.Map && m.InRange( c, CombatRange ) )
				return true;

			foreach ( Mobile check in m.GetMobilesInRange( CombatRange ) )
			{
				if ( check != m && check.Combatant == m && check.Alive )
					return true;
			}

			return false;
		}

		/// <summary>Fizzle: tells the player they can't do that in combat.</summary>
		public static void SendInCombat( Mobile m )
		{
			m.LocalOverheadMessage( MessageType.Regular, 0x3B2, true, "You are preoccupied with thoughts of battle." ); // grey
		}

		/// <summary>Fizzle: how long after clicking Hiding the attempt happens.</summary>
		public static readonly TimeSpan HideDelay = TimeSpan.FromSeconds( 2.0 );

		/// <summary>
		/// Fizzle: clicking Hiding starts a 2 second timer; the hide attempt
		/// (combat check and skill roll) happens when it runs out. The 10 second
		/// skill timer still starts from the click.
		/// </summary>
		public static TimeSpan OnUse( Mobile m )
		{
			if ( m.Spell != null )
			{
				m.SendLocalizedMessage( 501238 ); // You are busy doing something else and cannot hide.
				return TimeSpan.FromSeconds( 1.0 );
			}

			if ( InCombat( m ) )
			{
				SendInCombat( m );
				return TimeSpan.FromSeconds( 1.0 );
			}

			Timer.DelayCall( HideDelay, delegate { Attempt( m ); } );

			return TimeSpan.FromSeconds( 10.0 );
		}

		private static TimeSpan Attempt( Mobile m )
		{
			if ( m == null || m.Deleted || !m.Alive || m.Map == null || m.Map == Map.Internal )
				return TimeSpan.Zero;

			if ( m.Spell != null )
			{
				m.SendLocalizedMessage( 501238 ); // You are busy doing something else and cannot hide.
				return TimeSpan.FromSeconds( 1.0 );
			}

			// Fizzle: a fight that started during the 2 second wait also stops it.
			if ( InCombat( m ) )
			{
				SendInCombat( m );
				return TimeSpan.FromSeconds( 1.0 );
			}

			if ( Core.ML && m.Target != null )
			{
				Targeting.Target.Cancel( m );
			}

			double bonus = 0.0;

			BaseHouse house = BaseHouse.FindHouseAt( m );

			if ( house != null && house.IsFriend( m ) )
			{
				bonus = 100.0;
			}
			else if ( !Core.AOS )
			{
				if ( house == null )
					house = BaseHouse.FindHouseAt( new Point3D( m.X - 1, m.Y, 127 ), m.Map, 16 );

				if ( house == null )
					house = BaseHouse.FindHouseAt( new Point3D( m.X + 1, m.Y, 127 ), m.Map, 16 );

				if ( house == null )
					house = BaseHouse.FindHouseAt( new Point3D( m.X, m.Y - 1, 127 ), m.Map, 16 );

				if ( house == null )
					house = BaseHouse.FindHouseAt( new Point3D( m.X, m.Y + 1, 127 ), m.Map, 16 );

				if ( house != null )
					bonus = 50.0;
			}

			//int range = 18 - (int)(m.Skills[SkillName.Hiding].Value / 10);
			int range = Math.Min( (int)((100 - m.Skills[SkillName.Hiding].Value)/2) + 8, 18 );	//Cap of 18 not OSI-exact, intentional difference

			bool badCombat = ( !m_CombatOverride && m.Combatant != null && m.InRange( m.Combatant.Location, range ) && m.Combatant.InLOS( m ) );
			bool ok = ( !badCombat /*&& m.CheckSkill( SkillName.Hiding, 0.0 - bonus, 100.0 - bonus )*/ );

			if ( ok )
			{
				if ( !m_CombatOverride )
				{
					foreach ( Mobile check in m.GetMobilesInRange( range ) )
					{
						if ( check.InLOS( m ) && check.Combatant == m )
						{
							badCombat = true;
							ok = false;
							break;
						}
					}
				}

				ok = ( !badCombat && m.CheckSkill( SkillName.Hiding, 0.0 - bonus, 100.0 - bonus ) );
			}

			if ( badCombat )
			{
				m.RevealingAction();

				m.LocalOverheadMessage( MessageType.Regular, 0x22, 501237 ); // You can't seem to hide right now.

				return TimeSpan.FromSeconds( 1.0 );
			}
			else 
			{
				if ( ok )
				{
					m.Hidden = true;
					m.Warmode = false;
					m.LocalOverheadMessage( MessageType.Regular, 0x1F4, 501240 ); // You have hidden yourself well.
				}
				else
				{
					m.RevealingAction();

					m.LocalOverheadMessage( MessageType.Regular, 0x22, 501241 ); // You can't seem to hide here.
				}

				return TimeSpan.FromSeconds( 10.0 );
			}
		}
	}
}