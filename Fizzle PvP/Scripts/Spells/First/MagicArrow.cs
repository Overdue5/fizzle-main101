using System;
using Server.Targeting;
using Server.Network;

namespace Server.Spells.First
{
	public class MagicArrowSpell : MagerySpell
	{
		private static SpellInfo m_Info = new SpellInfo(
				"Magic Arrow", "In Por Ylem",
				212,
				9041,
				Reagent.SulfurousAsh
			);

		public override SpellCircle Circle { get { return SpellCircle.First; } }

		public MagicArrowSpell( Mobile caster, Item scroll ) : base( caster, scroll, m_Info )
		{
		}

        public override bool DelayedDamageStacking { get { return !Core.AOS; } }

		public override void OnCast()
		{
			Caster.Target = new InternalTarget( this );
		}

		public override bool DelayedDamage{ get{ return true; } }

		/// <summary>
		/// Fizzle: target-first casting rejects items for harmful spells; let
		/// explosion potions through so Magic Arrow can detonate them.
		/// </summary>
		public override bool IsAcceptableTarget( Target inner, object targeted )
		{
			if ( targeted is Server.Items.BaseExplosionPotion )
				return true;

			return base.IsAcceptableTarget( inner, targeted );
		}

		public void Target( Mobile m )
		{
			if ( !Caster.CanSee( m ) )
			{
				Caster.SendLocalizedMessage( 500237 ); // Target can not be seen.
			}
			else if ( CheckHSequence( m ) )
			{
				Mobile source = Caster;

				SpellHelper.Turn( source, m );

				SpellHelper.CheckReflect( (int)this.Circle, ref source, ref m );

				double damage = GetConfiguredDamage( m );

				if ( damage < 0.0 && Core.AOS )
				{
					damage = GetNewAosDamage( 10, 1, 4, m );
				}
				else if ( damage < 0.0 )
				{
					damage = Utility.Random( 4, 4 );

					if ( CheckResisted( m ) )
					{
						damage *= 0.75;

						m.SendLocalizedMessage( 501783 ); // You feel yourself resisting magical energy.
					}

					damage *= GetDamageScalar( m );
				}

				source.MovingParticles( m, 0x36E4, 5, 0, false, false, 3006, 0, 0 );
				source.PlaySound( 0x1E5 );

				SpellHelper.Damage( this, m, damage, 0, 100, 0, 0, 0 );
			}

			FinishSequence();
		}

		/// <summary>
		/// Fizzle: Magic Arrow on an explosion potion detonates it (and frees a paralyzed caster).
		/// Only potions on the ground or in the caster's own pack can be targeted.
		/// </summary>
		public void Target( Server.Items.BaseExplosionPotion potion )
		{
			object root = potion.RootParent;

			if ( root != null && root != Caster )
			{
				Caster.SendMessage( "You can not detonate that." );
			}
			else if ( root == null && ( !Caster.CanSee( potion ) || !Caster.InLOS( potion ) ) )
			{
				Caster.SendLocalizedMessage( 500237 ); // Target can not be seen.
			}
			else if ( CheckSequence() )
			{
				IEntity to = ( root == null ) ? (IEntity)potion : (IEntity)Caster;

				Caster.MovingParticles( to, 0x36E4, 5, 0, false, false, 3006, 0, 0 );
				Caster.PlaySound( 0x1E5 );

				potion.ArrowDetonate( Caster );
			}

			FinishSequence();
		}

		private class InternalTarget : Target
		{
			private MagicArrowSpell m_Owner;

			public InternalTarget( MagicArrowSpell owner ) : base( Server.Custom.Combat.CombatRange.SpellRange, false, TargetFlags.Harmful )
			{
				m_Owner = owner;
			}

			protected override void OnTarget( Mobile from, object o )
			{
				if ( o is Mobile )
				{
					m_Owner.Target( (Mobile)o );
				}
				else if ( o is Server.Items.BaseExplosionPotion )
				{
					m_Owner.Target( (Server.Items.BaseExplosionPotion)o );
				}
			}

			protected override void OnTargetFinish( Mobile from )
			{
				m_Owner.FinishSequence();
			}
		}
	}
}