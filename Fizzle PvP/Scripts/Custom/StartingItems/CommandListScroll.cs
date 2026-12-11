using System;
using Server;
using Server.Gumps;

namespace Server.Items
{
	/// <summary>
	/// Fizzle: "a command list scroll". Blessed; double-click opens the same
	/// command list as .help / .commands / .cmd. Every new character starts with one.
	/// </summary>
	public class CommandListScroll : Item
	{
		public static int ScrollHue = 1392;

		[Constructable]
		public CommandListScroll() : base( 0xE34 )
		{
			Name = "a command list scroll";
			Hue = ScrollHue;
			Weight = 1.0;
			LootType = LootType.Blessed;
		}

		public CommandListScroll( Serial serial ) : base( serial )
		{
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( !from.InRange( GetWorldLocation(), 2 ) && !IsChildOf( from ) )
			{
				from.SendLocalizedMessage( 500446 ); // That is too far away.
				return;
			}

			CommandListGump.Open( from );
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

			// Scrolls made before the hue was added.
			if ( Hue == 0 )
				Hue = ScrollHue;
		}
	}
}
