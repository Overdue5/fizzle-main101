using System;
using Server;
using Server.Items;

namespace Server.Items
{
	/// <summary>
	/// A stone that opens your bank box where it stands, with no banker to talk
	/// to and nothing to say.
	///
	///   [add bankstone
	/// </summary>
	public class BankStone : Item
	{
		public override string DefaultName
		{
			get { return "a bank stone"; }
		}

		/// <summary>How close you have to stand to use it.</summary>
		public static int UseRange = 3;

		[Constructable]
		public BankStone() : base( 0x1173 )
		{
			Movable = false;
			Hue = 144;
		}

		public BankStone( Serial serial ) : base( serial )
		{
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from == null || from.Deleted )
				return;

			if ( !from.InRange( GetWorldLocation(), UseRange ) )
			{
				from.LocalOverheadMessage( Server.Network.MessageType.Regular, 0x3B2, 1019045 ); // I can't reach that.
				return;
			}

			if ( !from.CheckAlive() )
				return;

			/* Mobile.BankBox builds the box on first use, so this works for a
			 * character who has never banked. Open() sends it to the client the
			 * same way a banker's "bank" would.
			 */
			BankBox box = from.BankBox;

			if ( box != null )
				box.Open();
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
