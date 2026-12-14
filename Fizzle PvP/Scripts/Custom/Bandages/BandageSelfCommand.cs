using System;
using Server;
using Server.Commands;
using Server.Items;

namespace Server.Commands
{
	/// <summary>
	/// Fizzle: .bandageself -- uses a bandage from your backpack on yourself, with
	/// no target cursor. Same rules, timing and interrupts as double-clicking one.
	/// </summary>
	public class BandageSelfCommand
	{
		public static void Initialize()
		{
			CommandSystem.Register( "BandageSelf", AccessLevel.Player, new CommandEventHandler( BandageSelf_OnCommand ) );
		}

		[Usage( "BandageSelf" )]
		[Description( "Uses a bandage from your backpack on yourself, without a target cursor." )]
		public static void BandageSelf_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( !m.CheckAlive() )
				return;

			Container pack = m.Backpack;

			if ( pack == null )
				return;

			Bandage bandage = pack.FindItemByType( typeof( Bandage ), true ) as Bandage;

			if ( bandage == null )
			{
				m.SendMessage( "You have no bandages." );
				return;
			}

			bandage.UseOnSelf( m );
		}
	}
}
