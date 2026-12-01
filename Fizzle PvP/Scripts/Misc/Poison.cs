using System;
using Server;
using Server.Items;
using Server.Network;
using Server.Mobiles;
using Server.Spells;
using Server.Spells.Necromancy;
using Server.Spells.Ninjitsu;

namespace Server
{
	public class PoisonImpl : Poison
	{
		/* Every poison runs the same clock: ten ticks, three to four seconds apart.
		 *
		 * The interval argument below is only the opening gap -- PoisonTimer rolls
		 * a fresh one between MinInterval and MaxInterval after every tick, so no
		 * two poisons run to the same rhythm and nobody can count the beat to time
		 * a cure. Levels still differ in what they hit for, which is what the min,
		 * max and percent columns are.
		 */
		public static int Ticks = 10;

		public static double MinInterval = 3.0;
		public static double MaxInterval = 4.0;

		/// <summary>A fresh gap for the next tick.</summary>
		public static TimeSpan RollInterval()
		{
			return TimeSpan.FromSeconds( MinInterval + ( ( MaxInterval - MinInterval ) * Utility.RandomDouble() ) );
		}

		[CallPriority( 10 )]
		public static void Configure()
		{
			if ( Core.AOS )
			{
				Register( new PoisonImpl( "Lesser",		0,  4, 16,  7.5, 3.0, MinInterval, Ticks, 4 ) );
				Register( new PoisonImpl( "Regular",	1,  8, 18, 10.0, 3.0, MinInterval, Ticks, 3 ) );
				Register( new PoisonImpl( "Greater",	2, 12, 20, 15.0, 3.0, MinInterval, Ticks, 2 ) );
				Register( new PoisonImpl( "Deadly",		3, 16, 30, 30.0, 3.0, MinInterval, Ticks, 2 ) );
				Register( new PoisonImpl( "Lethal",		4, 20, 50, 35.0, 3.0, MinInterval, Ticks, 2 ) );
			}
			else
			{
				Register( new PoisonImpl( "Lesser",		0, 4, 26,  2.500, 3.5, MinInterval, Ticks, 2 ) );
				Register( new PoisonImpl( "Regular",	1, 5, 26,  3.125, 3.5, MinInterval, Ticks, 2 ) );
				Register( new PoisonImpl( "Greater",	2, 6, 26,  6.250, 3.5, MinInterval, Ticks, 2 ) );
				Register( new PoisonImpl( "Deadly",		3, 7, 26, 12.500, 3.5, MinInterval, Ticks, 2 ) );
				Register( new PoisonImpl( "Lethal",		4, 9, 26, 25.000, 3.5, MinInterval, Ticks, 2 ) );
			}
		}

		public static Poison IncreaseLevel( Poison oldPoison )
		{
			Poison newPoison = ( oldPoison == null ? null : GetPoison( oldPoison.Level + 1 ) );

			return ( newPoison == null ? oldPoison : newPoison );
		}

		// Info
		private string m_Name;
		private int m_Level;

		// Damage
		private int m_Minimum, m_Maximum;
		private double m_Scalar;

		// Timers
		private TimeSpan m_Delay;
		private TimeSpan m_Interval;
		private int m_Count, m_MessageInterval;

		public PoisonImpl( string name, int level, int min, int max, double percent, double delay, double interval, int count, int messageInterval )
		{
			m_Name = name;
			m_Level = level;
			m_Minimum = min;
			m_Maximum = max;
			m_Scalar = percent * 0.01;
			m_Delay = TimeSpan.FromSeconds( delay );
			m_Interval = TimeSpan.FromSeconds( interval );
			m_Count = count;
			m_MessageInterval = messageInterval;
		}

		public override string Name{ get{ return m_Name; } }
		public override int Level{ get{ return m_Level; } }

		/// <summary>
		/// Fizzle: the hurt animation and the mobile's own hurt sound, as a
		/// weapon hit plays them. Skipped for the dead and for anyone hidden,
		/// so a sound never gives away a hidden player.
		/// </summary>
		// Fizzle: human voice sounds used when a human is hurt by poison.
		// Female hurt sounds (decimal), picked by ear in game.
		public static int[] HumanFemaleHurt = new int[] { 804, 806, 809, 810, 790, 791 };

		// Male hurt sounds (decimal), picked by ear in game.
		public static int[] HumanMaleHurt = new int[] { 1078, 1080, 1084, 1087 };

		// Male sound that also leaves a puddle of puke, and the puddle's hue.
		public static int PukeSound = 1087;
		public static int PukeHue = 0x44;

		public static void PlayPoisonHurt( Mobile m )
		{
			if ( m == null || m.Deleted || !m.Alive || m.Hidden || m.Map == null || m.Map == Map.Internal )
				return;

			int sound = m.GetHurtSound();

			// Humans have no hurt sound of their own: use the human hurt voice
			// sounds, female or male to match the body.
			if ( sound <= 0 && m.Body.IsHuman )
				sound = m.Female ? Utility.RandomList( HumanFemaleHurt ) : Utility.RandomList( HumanMaleHurt );

			if ( sound > 0 )
				m.PlaySound( sound );

			// The male retching sound leaves a green puddle of puke (fades like blood).
			if ( sound == PukeSound && !m.Female )
			{
				Blood puke = new Blood();
				puke.Name = "puke";
				puke.Hue = PukeHue;
				puke.MoveToWorld( m.Location, m.Map );
			}

			if ( m.Mounted )
				return;

			int action, frames;

			switch ( m.Body.Type )
			{
				case BodyType.Sea:
				case BodyType.Animal:	action = 7;  frames = 5; break;
				case BodyType.Monster:	action = 10; frames = 4; break;
				case BodyType.Human:	action = 20; frames = 5; break;
				default: return;
			}

			m.Animate( action, frames, 1, true, false, 0 );
		}

		public class PoisonTimer : Timer
		{
			private PoisonImpl m_Poison;
			private Mobile m_Mobile;
			private Mobile m_From;
			private int m_LastDamage;
			private int m_Index;

			public Mobile From{ get{ return m_From; } set{ m_From = value; } }

			public PoisonTimer( Mobile m, PoisonImpl p ) : base( p.m_Delay, p.m_Interval )
			{
				m_From = m;
				m_Mobile = m;
				m_Poison = p;
			}

			protected override void OnTick()
			{
				if ( (Core.AOS && m_Poison.Level < 4 && TransformationSpellHelper.UnderTransformation( m_Mobile, typeof( VampiricEmbraceSpell ) )) ||
					(m_Poison.Level < 3 && OrangePetals.UnderEffect( m_Mobile )) ||
					AnimalForm.UnderTransformation( m_Mobile, typeof( Unicorn ) ) )
				{
					if ( m_Mobile.CurePoison( m_Mobile ) )
					{
						m_Mobile.LocalOverheadMessage( MessageType.Emote, 0x3F, true,
							"* You feel yourself resisting the effects of the poison *" );

						m_Mobile.NonlocalOverheadMessage( MessageType.Emote, 0x3F, true,
							String.Format( "* {0} seems resistant to the poison *", m_Mobile.Name ) );

						Stop();
						return;
					}
				}

				if ( m_Index++ == m_Poison.m_Count )
				{
					m_Mobile.SendLocalizedMessage( 502136 ); // The poison seems to have worn off.
					m_Mobile.Poison = null;

					Stop();
					return;
				}

				// Re-roll the gap so the next tick lands somewhere in the window
				// rather than on a metronome.
				Interval = RollInterval();

				int damage;

				if ( !Core.AOS && m_LastDamage != 0 && Utility.RandomBool() )
				{
					damage = m_LastDamage;
				}
				else
				{
					damage = 1 + (int)(m_Mobile.Hits * m_Poison.m_Scalar);

					if ( damage < m_Poison.m_Minimum )
						damage = m_Poison.m_Minimum;
					else if ( damage > m_Poison.m_Maximum )
						damage = m_Poison.m_Maximum;

					m_LastDamage = damage;
				}

				if ( m_From != null )
					m_From.DoHarmful( m_Mobile, true );

				IHonorTarget honorTarget = m_Mobile as IHonorTarget;
				if ( honorTarget != null && honorTarget.ReceivedHonorContext != null )
					honorTarget.ReceivedHonorContext.OnTargetPoisoned();

				// Fizzle: poison ticks never break paralysis.
				PlayerMobile.SuppressParalysisBreak = true;
				try { AOS.Damage( m_Mobile, m_From, damage, 0, 0, 0, 100, 0 ); }
				finally { PlayerMobile.SuppressParalysisBreak = false; }

				// Fizzle: flinch and cry out on every poison tick, like a weapon hit.
				PlayPoisonHurt( m_Mobile );

				if ( 0.60 <= Utility.RandomDouble() ) // OSI: randomly revealed between first and third damage tick, guessing 60% chance
						m_Mobile.RevealingAction();

				if ( (m_Index % m_Poison.m_MessageInterval) == 0 )
					m_Mobile.OnPoisoned( m_From, m_Poison, m_Poison );
			}
		}

		public override Timer ConstructTimer( Mobile m )
		{
			return new PoisonTimer( m, this );
		}
	}
}