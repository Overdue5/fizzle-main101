using System;
using Server;
using Server.Items;
using Server.Network;

namespace Server.Items
{
	/// <summary>
	/// A stone that brings a ghost back to life where it stands.
	///
	///   [add resurrectionstone
	/// </summary>
	public class ResurrectionStone : Item
	{
		public override string DefaultName
		{
			get { return "a resurrection stone"; }
		}

		/// <summary>How close you have to stand to use it.</summary>
		public static int UseRange = 3;

		/// <summary>Said to a living player who double-clicks the stone.</summary>
		public static string AliveMessage = "You need to be dead to use the resurrection stone!";

		/// <summary>Glow shown above the stone when a ghost uses it.</summary>
		public static int GlowEffect = 0x375A;
		public static int GlowHeight = 10;

		[Constructable]
		public ResurrectionStone() : base( 0x1183 )
		{
			Movable = false;
			Hue = 168;
		}

		public ResurrectionStone( Serial serial ) : base( serial )
		{
		}

		/* A ghost never reaches OnDoubleClick.
		 *
		 * Mobile.Use sends anyone who fails CheckAlive to OnDoubleClickDead, whose
		 * whole job is to say "I am dead and cannot do that" -- which is exactly
		 * the state this stone exists to fix. Overriding it is what lets a corpse
		 * use the thing.
		 */
		public override void OnDoubleClickDead( Mobile from )
		{
			Use( from );
		}

		public override void OnDoubleClick( Mobile from )
		{
			Use( from );
		}

		private void Use( Mobile from )
		{
			if ( from == null || from.Deleted )
				return;

			if ( !from.InRange( GetWorldLocation(), UseRange ) )
			{
				from.LocalOverheadMessage( MessageType.Regular, 0x3B2, 1019045 ); // I can't reach that.
				return;
			}

			if ( from.Alive )
			{
				from.SendMessage( AliveMessage );
				return;
			}

			/* Mobile.Resurrect does the whole job -- region and CheckResurrect
			 * permission, closing the bank, clearing poison and war mode, the
			 * body swap and the hit points. Anything that refuses a resurrection
			 * here refuses it at a healer too.
			 */
			from.PlaySound( 0x214 );

			// Glow just above the stone, in the stone's colour. No effect on the player.
			Point3D glow = new Point3D( X, Y, Z + GlowHeight );
			Effects.SendLocationParticles( EffectItem.Create( glow, Map, EffectItem.DefaultDuration ), GlowEffect, 10, 30, Hue, 0, 5029, 0 );

			from.Resurrect();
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
