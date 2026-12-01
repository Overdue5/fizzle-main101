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
				from.SendLocalizedMessage( 1049658 ); // You are already alive!
				return;
			}

			/* Mobile.Resurrect does the whole job -- region and CheckResurrect
			 * permission, closing the bank, clearing poison and war mode, the
			 * body swap and the hit points. Anything that refuses a resurrection
			 * here refuses it at a healer too.
			 */
			from.PlaySound( 0x214 );
			from.FixedEffect( 0x376A, 10, 16 );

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
