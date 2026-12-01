using System;
using Server.Targeting;
using Server.Network;
using Server.Misc;
using Server.Items;
using Server.Mobiles;

namespace Server.Spells.Third
{
	public class WallOfStoneSpell : MagerySpell
	{
		private static SpellInfo m_Info = new SpellInfo(
				"Wall of Stone", "In Sanct Ylem",
				227,
				9011,
				false,
				Reagent.Bloodmoss,
				Reagent.Garlic
			);

		public override SpellCircle Circle { get { return SpellCircle.Third; } }

		public WallOfStoneSpell( Mobile caster, Item scroll ) : base( caster, scroll, m_Info )
		{
		}

		public override void OnCast()
		{
			Caster.Target = new InternalTarget( this );
		}

		public void Target( IPoint3D p )
		{
			if ( !Caster.CanSee( p ) )
			{
				Caster.SendLocalizedMessage( 500237 ); // Target can not be seen.
			}
			else if ( FieldRules.CheckTown( p, Caster ) && CheckSequence() ) // Fizzle: fields allowed in town
			{
				SpellHelper.Turn( Caster, p );

				SpellHelper.GetSurfaceTop( ref p );

				int dx = Caster.Location.X - p.X;
				int dy = Caster.Location.Y - p.Y;
				int rx = (dx - dy) * 44;
				int ry = (dx + dy) * 44;

				bool eastToWest;

				if ( rx >= 0 && ry >= 0 )
				{
					eastToWest = false;
				}
				else if ( rx >= 0 )
				{
					eastToWest = true;
				}
				else if ( ry >= 0 )
				{
					eastToWest = true;
				}
				else
				{
					eastToWest = false;
				}

				Effects.PlaySound( p, Caster.Map, 0x1F6 );

				// Fizzle: 4 tiles long, all at once, placed on top of any old field
				foreach ( Point3D loc in FieldRules.GetLine( new Point3D( p ), eastToWest, Caster.Map, 22, true ) )
				{
					Item item = new InternalItem( loc, Caster.Map, Caster );

					FieldRules.CheckPlacedOn( loc, Caster.Map, Caster, 22 ); // Fizzle: walled a blue in town -> criminal

					Effects.SendLocationParticles( item, 0x376A, 9, 10, 5025 );

					//new InternalItem( loc, Caster.Map, Caster );
				}
			}

			FinishSequence();
		}

		[DispellableField]
		private class InternalItem : Item, IFieldTile
		{
			private Timer m_Timer;
			private DateTime m_End;
			private Mobile m_Caster;

			public override bool BlocksFit{ get{ return !FieldRules.IgnoreFieldFit; } } // Fizzle: new fields can go on top

			public InternalItem( Point3D loc, Map map, Mobile caster ) : base( 0x82 )
			{
				Visible = false;
				Movable = false;

				MoveToWorld( loc, map );

				m_Caster = caster;

				// Fizzle: no per-tile LOS; the top field wins
				Visible = true;
				FieldRules.ReplaceUnder( this );

				if ( Deleted )
					return;

				m_Timer = new InternalTimer( this, FieldRules.WallOfStoneDuration ); // Fizzle: 45 s
				m_Timer.Start();

				m_End = DateTime.Now + FieldRules.WallOfStoneDuration;
			}

			public InternalItem( Serial serial ) : base( serial )
			{
			}

			public override void Serialize( GenericWriter writer )
			{
				base.Serialize( writer );

				writer.Write( (int) 1 ); // version

				writer.WriteDeltaTime( m_End );
			}

			public override void Deserialize( GenericReader reader )
			{
				base.Deserialize( reader );

				int version = reader.ReadInt();

				switch ( version )
				{
					case 1:
					{
						m_End = reader.ReadDeltaTime();

						m_Timer = new InternalTimer( this, m_End - DateTime.Now );
						m_Timer.Start();

						break;
					}
					case 0:
					{
						TimeSpan duration = TimeSpan.FromSeconds( 10.0 );

						m_Timer = new InternalTimer( this, duration );
						m_Timer.Start();

						m_End = DateTime.Now + duration;

						break;
					}
				}
			}

			/// <summary>Solid to everyone. Set false to restore the stock behaviour.</summary>
			public static bool BlocksEveryone = true;

			public override bool OnMoveOver( Mobile m )
			{
				/* Stock only blocked players who were Enemy or Ally to the caster
				 * and let everyone else -- the caster, neutrals, and every
				 * creature -- walk straight in. Stepping onto a tile the client
				 * draws as impassable is what makes you appear stuck: the server
				 * accepts the move, the client refuses to render it, and you
				 * rubber-band. A wall should simply be a wall.
				 */
				if ( BlocksEveryone )
					return ( m != null && m.AccessLevel > AccessLevel.Player );

				int noto;

				if ( m is PlayerMobile )
				{
					noto = Notoriety.Compute( m_Caster, m );
					if ( noto == Notoriety.Enemy || noto == Notoriety.Ally )
						return false;
				}

				bool pass = base.OnMoveOver( m );

				if ( pass )
					FieldRules.CheckVictim( m_Caster, m ); // Fizzle: a blue stepped on it in town

				return pass;
			}

			public override void OnAfterDelete()
			{
				base.OnAfterDelete();

				if ( m_Timer != null )
					m_Timer.Stop();
			}

			private class InternalTimer : Timer
			{
				private InternalItem m_Item;

				public InternalTimer( InternalItem item, TimeSpan duration ) : base( duration )
				{
					Priority = TimerPriority.OneSecond;
					m_Item = item;
				}

				protected override void OnTick()
				{
					m_Item.Delete();
				}
			}
		}

		private class InternalTarget : Target
		{
			private WallOfStoneSpell m_Owner;

			public InternalTarget( WallOfStoneSpell owner ) : base( Server.Custom.Combat.CombatRange.SpellRange, true, TargetFlags.None )
			{
				m_Owner = owner;
			}

			protected override void OnTarget( Mobile from, object o )
			{
				if ( o is IPoint3D )
					m_Owner.Target( (IPoint3D)o );
			}

			protected override void OnTargetFinish( Mobile from )
			{
				m_Owner.FinishSequence();
			}
		}
	}
}