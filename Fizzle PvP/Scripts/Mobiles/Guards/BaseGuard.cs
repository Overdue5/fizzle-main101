using System;
using System.Collections;
using System.Collections.Generic;
using Server.Misc;
using Server.Items;
using Server.Mobiles;

namespace Server.Mobiles
{
	public abstract class BaseGuard : Mobile
	{
		public static void Spawn( Mobile caller, Mobile target )
		{
			Spawn( caller, target, 1, false );
		}

		public static void Spawn( Mobile caller, Mobile target, int amount, bool onlyAdditional )
		{
			if ( target == null || target.Deleted )
				return;

			foreach ( Mobile m in target.GetMobilesInRange( 15 ) )
			{
				if ( m is BaseGuard )
				{
					BaseGuard g = (BaseGuard)m;

					if ( g.Focus == null ) // idling
					{
						g.Focus = target;

						--amount;
					}
					else if ( g.Focus == target && !onlyAdditional )
					{
						--amount;
					}
				}
			}

			while ( amount-- > 0 )
				caller.Region.MakeGuard( target );
		}

		public BaseGuard( Mobile target )
		{
			m_All.Add( this );

			if ( target != null )
			{
				// Fizzle: appear a few tiles off and run in (GuardRun); stock spawned on the target.
				Location = GuardRun.PickSpawnPoint( target );
				Map = target.Map;

				Effects.SendLocationParticles( EffectItem.Create( Location, Map, EffectItem.DefaultDuration ), 0x3728, 10, 10, 5023 );
			}
		}

		public BaseGuard( Serial serial ) : base( serial )
		{
			m_All.Add( this );
		}

		public override bool OnBeforeDeath()
		{
			Effects.SendLocationParticles( EffectItem.Create( Location, Map, EffectItem.DefaultDuration ), 0x3728, 10, 10, 2023 );

			PlaySound( 0x1FE );

			Delete();

			return false;
		}

		public abstract Mobile Focus{ get; set; }

		/* Fizzle: guards talk in the normal grey every NPC uses (BaseCreature's
		 * NormalSpeechHue), not a random dyed hue. Font is the standard one.
		 */
		public override int SpeechHue
		{
			get { return BaseCreature.ForceNormalSpeechHue ? BaseCreature.NormalSpeechHue : base.SpeechHue; }
			set { base.SpeechHue = value; }
		}

		/// <summary>Fizzle: every guard in the world, so a chase can be found however far it ran.</summary>
		private static List<BaseGuard> m_All = new List<BaseGuard>();

		/// <summary>Fizzle: a live guard already chasing this target, if any.</summary>
		public static BaseGuard FindChasing( Mobile target )
		{
			if ( target == null )
				return null;

			for ( int i = m_All.Count - 1; i >= 0; --i )
			{
				BaseGuard g = m_All[i];

				if ( g.Deleted )
					m_All.RemoveAt( i );
				else if ( g.Focus == target )
					return g;
			}

			return null;
		}

		public override void OnAfterDelete()
		{
			m_All.Remove( this );
			base.OnAfterDelete();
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