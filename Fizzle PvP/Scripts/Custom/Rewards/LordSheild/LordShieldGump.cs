// =====================================================================
//  Lord Shield - reward choice gump + confirmation
//  Styled like the classic UO event gumps: grey stone frame, crest at
//  the top, a scrolling stone text box and icon buttons along the bottom.
// =====================================================================
using System;
using Server;
using Server.Items;
using Server.Network;

namespace Server.Gumps
{
    public class LordShieldChoiceGump : Gump
    {
        // Art, kept together so it is easy to swap if a piece looks wrong in your client.
        public const int FrameBackground = 9250; // grey stone frame
        public const int CrestImage      = 1417; // round stone crest at the top

        private const int Width  = 430;
        private const int Height = 400;

        private const int ButtonCancel = 0;
        private const int ButtonChaos  = 1;
        private const int ButtonOrder  = 2;

        private Mobile m_From;

        public LordShieldChoiceGump( Mobile from ) : base( 80, 40 )
        {
            m_From = from;

            Closable = true;
            Disposable = true;
            Dragable = true;
            Resizable = false;

            AddPage( 0 );

            // Frame, with room above it for the crest.
            AddBackground( 0, 40, Width, Height - 40, FrameBackground );

            // Crest, centred and overlapping the top edge, with the two shields on it.
            AddImage( ( Width / 2 ) - 43, 0, CrestImage );
            AddItem( ( Width / 2 ) - 38, 22, 0x1BC3 );
            AddItem( ( Width / 2 ) - 4, 22, 0x1BC4 );

            // Title.
            AddHtml( 20, 98, Width - 40, 20, Center( Color( "The Final Era: Lord's Shield", "#FFFFFF" ) ), false, false );

            // The text box (stone background with a scroll bar).
            AddHtml( 24, 122, Width - 48, 214, BuildText( from ), true, true );

            // Buttons along the bottom.
            AddButton( 30, 352, 4005, 4007, ButtonChaos, GumpButtonType.Reply, 0 );
            AddHtml( 64, 354, 110, 20, "Shield of Chaos", false, false );

            AddButton( 170, 352, 4005, 4007, ButtonOrder, GumpButtonType.Reply, 0 );
            AddHtml( 204, 354, 110, 20, "Shield of Order", false, false );

            AddButton( 315, 352, 4017, 4019, ButtonCancel, GumpButtonType.Reply, 0 );
            AddHtml( 349, 354, 60, 20, "Cancel", false, false );
        }

        private static string BuildText( Mobile from )
        {
            string title = from.Female ? "Lady" : "Lord";

            return String.Format(
                "Hail, {0} {1}! Thy deeds have earned thee a shield of legend.<BR><BR>" +
                "Choose ONE of the two shields below. This choice cannot be undone, and each character may claim only once.<BR><BR>" +
                "<B>Shield of Chaos</B> absorbs the souls of slain good creatures.<BR>" +
                "<B>Shield of Order</B> absorbs the souls of slain evil creatures.<BR><BR>" +
                "To feed thy shield, wield it, double-click it (or type [Absorb) and target a corpse within {2} tiles. " +
                "Only creatures of {3:N0} fame or more will do, and only ones thou hast helped to slay. The corpse crumbles once its soul is taken.<BR><BR>" +
                "The shield starts at AR {4} and grows to AR {5} over {6} levels. At level {7} it stays on thine arm while thou cast.<BR><BR>" +
                "The shield is blessed and bound to thee.<BR><BR>" +
                "Press Cancel to decide later. Type [LordShield to open this again.",
                title, from.Name, LordShieldSystem.AbsorbRange, LordShieldSystem.MinCreatureFame,
                LordShieldSystem.LevelArmor[0], LordShieldSystem.LevelArmor[LordShieldSystem.LevelArmor.Length - 1],
                LordShieldSystem.MaxLevel, LordShieldSystem.CastLevel );
        }

        public override void OnResponse( NetState sender, RelayInfo info )
        {
            Mobile from = sender.Mobile;

            if ( from == null || from != m_From )
                return;

            if ( info.ButtonID == ButtonChaos || info.ButtonID == ButtonOrder )
                from.SendGump( new LordShieldConfirmGump( from, info.ButtonID == ButtonChaos ) );
            else
                from.SendMessage( "Type [LordShield when thou art ready to choose." );
        }

        internal static string Center( string text ) { return String.Concat( "<CENTER>", text, "</CENTER>" ); }
        internal static string Color( string text, string color ) { return String.Concat( "<BASEFONT COLOR=", color, ">", text, "</BASEFONT>" ); }
    }

    public class LordShieldConfirmGump : Gump
    {
        private Mobile m_From;
        private bool m_Chaos;

        public LordShieldConfirmGump( Mobile from, bool chaos ) : base( 120, 120 )
        {
            m_From = from;
            m_Chaos = chaos;

            Closable = false;
            Dragable = true;

            AddPage( 0 );

            AddBackground( 0, 0, 360, 200, LordShieldChoiceGump.FrameBackground );

            AddHtml( 20, 16, 320, 20, LordShieldChoiceGump.Center( LordShieldChoiceGump.Color( chaos ? "Shield of Chaos" : "Shield of Order", "#FFFFFF" ) ), false, false );

            AddItem( 30, 60, chaos ? 0x1BC3 : 0x1BC4 );

            AddHtml( 90, 42, 246, 100, String.Format(
                "Pledge thyself to {0}?<BR><BR>This is permanent. Thou shalt receive only one shield.",
                chaos ? "Chaos" : "Order" ), true, false );

            AddButton( 40, 158, 4005, 4007, 1, GumpButtonType.Reply, 0 );
            AddHtml( 74, 160, 80, 20, "Pledge", false, false );

            AddButton( 220, 158, 4017, 4019, 0, GumpButtonType.Reply, 0 );
            AddHtml( 254, 160, 80, 20, "Go back", false, false );
        }

        public override void OnResponse( NetState sender, RelayInfo info )
        {
            Mobile from = sender.Mobile;

            if ( from == null || from != m_From )
                return;

            if ( info.ButtonID == 1 )
                LordShieldSystem.GiveShield( from, m_Chaos );
            else
                from.SendGump( new LordShieldChoiceGump( from ) );
        }
    }
}
