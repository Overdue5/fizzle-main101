using System;
using System.Collections;
using Server;
using Server.Network;
using Server.Targeting;
using Server.Spells;

namespace Server.Items
{
	public abstract class BaseExplosionPotion : BasePotion
	{
		public abstract int MinDamage { get; }
		public abstract int MaxDamage { get; }

		public override bool RequireFreeHand{ get{ return false; } }

		private static bool LeveledExplosion = false; // Should explosion potions explode other nearby potions?
		private static bool InstantExplosion = false; // Should explosion potions explode on impact?
		private static bool RelativeLocation = false; // Is the explosion target location relative for mobiles?
		private const int ExplosionRange = 2; // How long is the blast radius?

		/// <summary>Fizzle: wait after throwing an explosion potion before you can throw another.</summary>
		public static TimeSpan ThrowDelay = TimeSpan.FromSeconds( 5.0 );

		private static System.Collections.Generic.Dictionary<Mobile, DateTime> m_NextThrow = new System.Collections.Generic.Dictionary<Mobile, DateTime>();

		/// <summary>True (and tells the player) if they threw one too recently.</summary>
		public static bool CheckThrowDelay( Mobile from )
		{
			DateTime next;

			if ( from != null && m_NextThrow.TryGetValue( from, out next ) && DateTime.Now < next ) // applies to staff too
			{
				int secs = (int)Math.Ceiling( ( next - DateTime.Now ).TotalSeconds );
				from.SendMessage( "You must wait {0} second{1} before throwing another explosion potion.", secs, secs == 1 ? "" : "s" );
				return true;
			}

			return false;
		}

		private static void StartThrowDelay( Mobile from )
		{
			if ( from != null )
				m_NextThrow[from] = DateTime.Now + ThrowDelay;
		}

		public BaseExplosionPotion( PotionEffect effect ) : base( 0xF0D, effect )
		{
		}

		public BaseExplosionPotion( Serial serial ) : base( serial )
		{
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

		public virtual object FindParent( Mobile from )
		{
			Mobile m = this.HeldBy;

			if ( m != null && m.Holding == this )
				return m;

			object obj = this.RootParent;

			if ( obj != null )
				return obj;

			if ( Map == Map.Internal )
				return from;

			return this;
		}

		private Timer m_Timer;

		private ArrayList m_Users;

		public override void Drink( Mobile from )
		{
			if ( Core.AOS && (from.Paralyzed || from.Frozen || (from.Spell != null && from.Spell.IsCasting)) )
			{
				from.SendLocalizedMessage( 1062725 ); // You can not use a purple potion while paralyzed.
				return;
			}

			if ( CheckThrowDelay( from ) ) // Fizzle: 5 s between throws
				return;

			ThrowTarget targ = from.Target as ThrowTarget;
			this.Stackable = false; // Scavenged explosion potions won't stack with those ones in backpack, and still will explode.

			if ( targ != null && targ.Potion == this )
				return;

			from.RevealingAction();

			if ( m_Users == null )
				m_Users = new ArrayList();

			if ( !m_Users.Contains( from ) )
				m_Users.Add( from );

			from.Target = new ThrowTarget( this );

			if ( m_Timer == null )
			{
				from.SendLocalizedMessage( 500236 ); // You should throw it now!

				if( Core.ML )
					m_Timer = Timer.DelayCall( TimeSpan.FromSeconds( 1.0 ), TimeSpan.FromSeconds( 1.25 ), 5, new TimerStateCallback( Detonate_OnTick ), new object[]{ from, 3 } ); // 3.6 seconds explosion delay
				else
					m_Timer = Timer.DelayCall( TimeSpan.FromSeconds( 0.75 ), TimeSpan.FromSeconds( 1.0 ), 4, new TimerStateCallback( Detonate_OnTick ), new object[]{ from, 3 } ); // 2.6 seconds explosion delay
			}
		}

		private void Detonate_OnTick( object state )
		{
			if ( Deleted )
				return;

			object[] states = (object[])state;
			Mobile from = (Mobile)states[0];
			int timer = (int)states[1];

			object parent = FindParent( from );

			if ( timer == 0 )
			{
				Point3D loc;
				Map map;

				if ( parent is Item )
				{
					Item item = (Item)parent;

					loc = item.GetWorldLocation();
					map = item.Map;
				}
				else if ( parent is Mobile )
				{
					Mobile m = (Mobile)parent;

					loc = m.Location;
					map = m.Map;
				}
				else
				{
					return;
				}

				Explode( from, true, loc, map );
				m_Timer = null;
			}
			else
			{
				if ( parent is Item )
					((Item)parent).PublicOverheadMessage( MessageType.Regular, 0x22, false, timer.ToString() );
				else if ( parent is Mobile )
					((Mobile)parent).PublicOverheadMessage( MessageType.Regular, 0x22, false, timer.ToString() );

				states[1] = timer - 1;
			}
		}

		private void Reposition_OnTick( object state )
		{
			if ( Deleted )
				return;

			object[] states = (object[])state;
			Mobile from = (Mobile)states[0];
			IPoint3D p = (IPoint3D)states[1];
			Map map = (Map)states[2];

			Point3D loc = new Point3D( p );

			if ( InstantExplosion )
				Explode( from, true, loc, map );
			else
				MoveToWorld( loc, map );
		}

		private class ThrowTarget : Target
		{
			private BaseExplosionPotion m_Potion;

			public BaseExplosionPotion Potion
			{
				get{ return m_Potion; }
			}

			public ThrowTarget( BaseExplosionPotion potion ) : base( 12, true, TargetFlags.None )
			{
				m_Potion = potion;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				if ( m_Potion.Deleted || m_Potion.Map == Map.Internal )
					return;

				IPoint3D p = targeted as IPoint3D;

				if ( p == null )
					return;

				// Fizzle: a second armed potion can't be thrown inside the delay either.
				if ( CheckThrowDelay( from ) )
				{
					from.Target = new ThrowTarget( m_Potion );
					return;
				}

				Map map = from.Map;

				if ( map == null )
					return;

				SpellHelper.GetSurfaceTop( ref p );

				from.RevealingAction();

				IEntity to;

				to = new Entity( Serial.Zero, new Point3D( p ), map );

				if( p is Mobile )
				{
					if( !RelativeLocation ) // explosion location = current mob location. 
						p = ((Mobile)p).Location;
					else
						to = (Mobile)p;
				}

				StartThrowDelay( from ); // Fizzle

				Effects.SendMovingEffect( from, to, m_Potion.ItemID, 7, 0, false, false, m_Potion.Hue, 0 );

				if( m_Potion.Amount > 1 )
				{
					Mobile.LiftItemDupe( m_Potion, 1 );
				}

				m_Potion.Internalize();
				Timer.DelayCall( TimeSpan.FromSeconds( 1.0 ), new TimerStateCallback( m_Potion.Reposition_OnTick ), new object[]{ from, p, map } );
			}
		}

		/// <summary>
		/// Fizzle: the blast reveals every hidden player and NPC caught in it --
		/// Hiding, Stealth or Invisibility -- friend or foe, before any damage.
		/// Staff are not revealed (RevealingAction skips them).
		/// </summary>
		public void RevealHidden( Point3D loc, Map map )
		{
			if ( map == null )
				return;

			ArrayList hidden = new ArrayList();

			IPooledEnumerable eable = map.GetMobilesInRange( loc, ExplosionRange );

			foreach ( Mobile m in eable )
			{
				if ( m.Hidden && m.AccessLevel == AccessLevel.Player && m.Alive )
					hidden.Add( m );
			}

			eable.Free();

			foreach ( Mobile m in hidden )
			{
				m.RevealingAction();

				if ( m.Player && !m.Hidden )
					m.SendLocalizedMessage( 500814 ); // You have been revealed!
			}
		}

		/// <summary>
		/// Fizzle: Magic Arrow cast on an explosion potion (on the ground or in the
		/// caster's own pack) sets it off at once. This is the caster's way out of
		/// paralysis: Explode frees whoever set the potion off.
		/// </summary>
		public void ArrowDetonate( Mobile caster )
		{
			if ( Deleted || caster == null )
				return;

			Map map = ( RootParent is Mobile ) ? ((Mobile)RootParent).Map : Map;
			Point3D loc = GetWorldLocation();

			if ( map == null || map == Map.Internal )
				return;

			if ( m_Timer != null )
			{
				m_Timer.Stop();
				m_Timer = null;
			}

			Explode( caster, true, loc, map ); // Explode frees the paralyzed caster
		}

		public void Explode( Mobile from, bool direct, Point3D loc, Map map )
		{
			if ( Deleted )
				return;

			Consume();

			for ( int i = 0; m_Users != null && i < m_Users.Count; ++i )
			{
				Mobile m = (Mobile)m_Users[i];
				ThrowTarget targ = m.Target as ThrowTarget;

				if ( targ != null && targ.Potion == this )
					Target.Cancel( m );
			}

			if ( map == null )
				return;

			Effects.PlaySound(loc, map, 0x307);

			Effects.SendLocationEffect(loc, map, 0x36B0, 9, 10, 0, 0);

			RevealHidden( loc, map );

			int alchemyBonus = 0;

			if ( direct )
				alchemyBonus = (int)(from.Skills.Alchemy.Value / (Core.AOS ? 5 : 10));

			IPooledEnumerable eable = LeveledExplosion ? map.GetObjectsInRange( loc, ExplosionRange ) : map.GetMobilesInRange( loc, ExplosionRange );
			ArrayList toExplode = new ArrayList();

			int toDamage = 0;

			foreach ( object o in eable )
			{
				if ( o is Mobile && (from == null || (SpellHelper.ValidIndirectTarget( from, (Mobile)o ) && from.CanBeHarmful( (Mobile)o, false ))))
				{
					toExplode.Add( o );
					++toDamage;
				}
				else if ( o is BaseExplosionPotion && o != this )
				{
					toExplode.Add( o );
				}
			}

			eable.Free();

			int min = Scale( from, MinDamage );
			int max = Scale( from, MaxDamage );

			for ( int i = 0; i < toExplode.Count; ++i )
			{
				object o = toExplode[i];

				if ( o is Mobile )
				{
					Mobile m = (Mobile)o;

					if ( from != null )
						from.DoHarmful( m );

					int damage = Utility.RandomMinMax( min, max );
					
					damage += alchemyBonus;

					if ( !Core.AOS && damage > 40 )
						damage = 40;
					else if ( Core.AOS && toDamage > 2 )
						damage /= toDamage - 1;

					AOS.Damage( m, from, damage, 0, 100, 0, 0, 0 );
				}
				else if ( o is BaseExplosionPotion )
				{
					BaseExplosionPotion pot = (BaseExplosionPotion)o;

					pot.Explode( from, false, pot.GetWorldLocation(), pot.Map );
				}
			}

			/* Fizzle: setting off your own explosion potion -- thrown, left to
			 * blow in your pack, or Magic Arrowed -- breaks your paralysis,
			 * wherever the blast lands.
			 */
			if ( from != null && from.Paralyzed )
			{
				from.Paralyzed = false;
				from.SendMessage( "The blast breaks your paralysis!" );
			}
		}
	}
}