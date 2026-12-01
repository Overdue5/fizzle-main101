using System;
using System.Collections;
using Server;

namespace Server.Items
{
	public class InvisibilityPotion : BasePotion
	{		
		public override int LabelNumber{ get{ return 1072941; } } // Potion of Invisibility

		[Constructable]
		public InvisibilityPotion() : base( 0xF0A, PotionEffect.Invisibility )
		{
			Hue = 0x48D;
		}

		public InvisibilityPotion( Serial serial ) : base( serial )
		{
		}
		
		/// <summary>
		/// Fizzle: hides you the moment you drink it, the same as the custom
		/// InvisPotion. No 2 second wait and no 30 second limit -- you stay hidden
		/// until you reveal yourself.
		/// </summary>
		public override void Drink( Mobile from )
		{
			if ( from.Hidden )
			{
				from.SendMessage( "You are already hidden." );
				return;
			}

			PlayDrinkEffect( from );

			from.Hidden = true;
			from.Combatant = null;
			from.Warmode = false;
			InvisEffects.Play( from ); // everyone nearby sees and hears it
			InvisEffects.MarkInvisible( from );

			if ( !Engines.ConPVP.DuelContext.IsFreeConsume( from ) )
				Consume();
		}

		private static void Hide_Callback( object obj )
		{
			if ( obj is Mobile )
				Hide( (Mobile) obj );
		}
		
		public static void Hide( Mobile m )
		{
			Effects.SendLocationParticles( EffectItem.Create( new Point3D( m.X, m.Y, m.Z + 16 ), m.Map, EffectItem.DefaultDuration ), 0x376A, 10, 15, 5045 );
			m.PlaySound( 0x3C4 );
			
			m.Hidden = true;
		
			BuffInfo.RemoveBuff( m, BuffIcon.HidingAndOrStealth );
			BuffInfo.AddBuff( m, new BuffInfo( BuffIcon.Invisibility, 1075825 ) );	//Invisibility/Invisible
			
			RemoveTimer( m );
			
			Timer.DelayCall( TimeSpan.FromSeconds( 30 ), new TimerStateCallback( EndHide_Callback ), m );
		}
		
		private static void EndHide_Callback( object obj )
		{
			if ( obj is Mobile )
				EndHide( (Mobile) obj );
		}
		
		public static void EndHide( Mobile m )
		{
			m.RevealingAction();
			RemoveTimer( m );
		}
		
		private static Hashtable m_Table = new Hashtable();

		public static bool HasTimer( Mobile m )
		{
			return m_Table[ m ] != null;
		}

		public static void RemoveTimer( Mobile m )
		{
			Timer t = (Timer) m_Table[ m ];

			if ( t != null )
			{
				t.Stop();
				m_Table.Remove( m );
			}
		}
		
		public static void Iterrupt( Mobile m )
		{
			m.SendLocalizedMessage( 1073187 ); // The invisibility effect is interrupted.
			RemoveTimer( m );			
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();
		}
	}
}
