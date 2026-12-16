using System;
using Server;

namespace Server.Items
{
	/* Fizzle: veteran dye tubs. Each dyes clothing one fixed colour and can't be
	 * re-dyed (like the stock black dye tub).
	 *   [add veteranblackdyetub   pure black (hue 1: hue 0 would mean "no colour")
	 *   [add veteransnowdyetub    hue 1150
	 *   [add veteranicedyetub     hue 1152
	 *   [add veteranfiredyetub    hue 2773
	 */
	public abstract class VeteranDyeTub : DyeTub
	{
		public VeteranDyeTub( int hue, string name )
		{
			Hue = DyedHue = hue;	// set while still redyable, then lock it
			Redyable = false;
			Name = name;
		}

		public VeteranDyeTub( Serial serial ) : base( serial )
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
	}

	public class VeteranBlackDyeTub : VeteranDyeTub
	{
		public const int TubHue = 0x0001;	// pure black

		[Constructable]
		public VeteranBlackDyeTub() : base( TubHue, "veteran black dye tub" )
		{
		}

		public VeteranBlackDyeTub( Serial serial ) : base( serial )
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
	}

	public class VeteranSnowDyeTub : VeteranDyeTub
	{
		public const int TubHue = 1150;

		[Constructable]
		public VeteranSnowDyeTub() : base( TubHue, "veteran snow dye tub" )
		{
		}

		public VeteranSnowDyeTub( Serial serial ) : base( serial )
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
	}

	public class VeteranIceDyeTub : VeteranDyeTub
	{
		public const int TubHue = 1152;

		[Constructable]
		public VeteranIceDyeTub() : base( TubHue, "veteran ice dye tub" )
		{
		}

		public VeteranIceDyeTub( Serial serial ) : base( serial )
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
	}

	public class VeteranFireDyeTub : VeteranDyeTub
	{
		public const int TubHue = 2773;

		[Constructable]
		public VeteranFireDyeTub() : base( TubHue, "veteran fire dye tub" )
		{
		}

		public VeteranFireDyeTub( Serial serial ) : base( serial )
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
	}
}
