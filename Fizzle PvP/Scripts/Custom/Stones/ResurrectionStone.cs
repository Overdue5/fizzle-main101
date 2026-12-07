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

		/// <summary>Effect shown above the stone when a ghost uses it (0x37B9 = the parry flash).</summary>
		public static int GlowEffect = 0x37B9;
		public static int GlowHeight = 10;
		public static int GlowCount = 3;          // flashes, then it disappears
		public static double GlowInterval = 0.6;  // seconds between flashes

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

			// The parry flash (same as BaseShield / BaseWeapon parry: 0x37B9, speed 10, duration 16),
			// shown just above the stone GlowCount times, then gone. Nothing is shown on the player.
			Point3D glow = new Point3D( X, Y, Z + GlowHeight );
			Map map = Map;

			Timer.DelayCall( TimeSpan.Zero, TimeSpan.FromSeconds( GlowInterval ), GlowCount, delegate
			{
				if ( !Deleted && map != null && map != Map.Internal )
					Effects.SendLocationEffect( glow, map, GlowEffect, 16, 10 );
			} );

			// Resurrecting near your corpse normally sparkles and animates the body
			// rejoining you; the stone gathers the corpse without any of that.
			Corpse.SuppressRejoinEffect = true;

			try
			{
				from.Resurrect();
			}
			finally
			{
				Corpse.SuppressRejoinEffect = false;
			}

			// On the player: one sparkle (same as a healer res) and the rise-up animation,
			// corpse nearby or not.
			if ( from.Alive )
			{
				from.FixedEffect( 0x376A, 10, 16 );
				Corpse.PlayRiseAnimation( from );
			}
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
