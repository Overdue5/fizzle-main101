using System;
using Server;

namespace Server.Items
{
	/* Fizzle: tourney scrolls -- the reward for the 1v1 event.
	 *   1st place 15, 2nd 8, 3rd 5, everyone else who joined 1 (OneVsOne.PlaceRewards).
	 * A plain stackable item: not blessed, can be traded, dropped and looted.
	 * [add tourneyscroll [amount]
	 */
	public class TourneyScroll : Item
	{
		public const int ScrollHue = 1950;

		[Constructable]
		public TourneyScroll() : this( 1 )
		{
		}

		[Constructable]
		public TourneyScroll( int amount ) : base( 0xEF3 )	// blank scroll art
		{
			Name = "tourney scroll";
			Hue = ScrollHue;
			Stackable = true;
			Weight = 0.1;
			Amount = Math.Max( 1, amount );
		}

		public TourneyScroll( Serial serial ) : base( serial )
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

			if ( ItemID == 0x1F4C )
				ItemID = 0xEF3;	// scrolls made before they used the blank scroll art
		}
	}
}
