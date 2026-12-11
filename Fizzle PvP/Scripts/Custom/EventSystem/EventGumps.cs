using System;
using Server;
using Server.Events;
using Server.Mobiles;
using Server.Network;

namespace Server.Gumps
{
	/* Fizzle: the Event Master's gumps. A stone frame with a scrolling text
	 * panel and three buttons along the bottom: Join Game, Cancel, How to Play.
	 * How to Play opens its own page, with Back to return here.
	 */
	public static class EventGumpLayout
	{
		public const int Width = 500;
		public const int Height = 470;

		public const int FrameID = 2600;		// stone frame
		public const int TitleColor = 0x000000;	// black title and button labels
		public const int RunningColor = 0x3A7BD5;	// light blue: "Event running now"
		public const int NoEventColor = 0xD04040;	// light red: "There is no event running right now."

		/// <summary>Frame, centred title and the scrolling parchment text panel.</summary>
		public static void AddFrame( Gump g, string title, string body )
		{
			g.AddPage( 0 );

			g.AddBackground( 0, 0, Width, Height, FrameID );

			// Crossed swords over the title: the two facings of the viking sword
			// lean opposite ways, so drawn on top of each other they make an X.
			g.AddItem( 225, 18, 0x13B9 );
			g.AddItem( 225, 18, 0x13BA );

			g.AddHtml( 40, 72, Width - 80, 20, String.Format( "<CENTER><BASEFONT COLOR=#{0:X6}>{1}</BASEFONT></CENTER>", TitleColor, title ), false, false );

			g.AddHtml( 40, 100, Width - 80, 270, body, true, true );
		}

		public static void AddButton( Gump g, int x, int y, int normalID, int pressedID, int buttonID, string label )
		{
			g.AddButton( x, y, normalID, pressedID, buttonID, GumpButtonType.Reply, 0 );
			g.AddHtml( x + 40, y + 2, 110, 20, String.Format( "<BASEFONT COLOR=#{0:X6}>{1}</BASEFONT>", TitleColor, label ), false, false );
		}
	}

	public class EventMasterGump : Gump
	{
		private const int ButtonJoin = 1;
		private const int ButtonHowToPlay = 2;

		private Mobile m_From;
		private EventMaster m_Master;

		public EventMasterGump( Mobile from, EventMaster master ) : base( 100, 80 )
		{
			m_From = from;
			m_Master = master;

			EventGumpLayout.AddFrame( this, "The Event Games", BuildBody() );

			int y = EventGumpLayout.Height - 70;

			EventGumpLayout.AddButton( this, 45, y, 4005, 4007, ButtonJoin, "Join Game" );
			EventGumpLayout.AddButton( this, 200, y, 4017, 4019, 0, "Cancel" );
			EventGumpLayout.AddButton( this, 330, y, 4011, 4013, ButtonHowToPlay, "How to Play" );
		}

		private static string BuildBody()
		{
			string status;

			// Status line on its own, then a blank line: light blue while an event runs, light red when none does.
			if ( EventManager.Active )
				status = String.Format( "<BASEFONT COLOR=#{0:X6}>Event running now: {1}</BASEFONT><BR><BR>Press Join Game to take part.", EventGumpLayout.RunningColor, EventManager.CurrentEvent );
			else
				status = String.Format( "<BASEFONT COLOR=#{0:X6}>There is no event running right now.</BASEFONT><BR><BR>When one starts, the Event Masters dress in gold and it is announced to everyone online.", EventGumpLayout.NoEventColor );

			return status +
				"<BR><BR>If you are new to events, press How to Play below to learn the basic rules." +
				"<BR><BR>Once you join an event, you will not be able to leave until it is complete." +
				"<BR><BR>You will not lose any items playing in an event. Weapons, clothing and armor take no durability loss." +
				"<BR><BR>Magic items, such as weapons, armor, jewelry and wands, will not work during an event. They act as if they were plain store-bought items.";
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from == null || m_Master == null || m_Master.Deleted )
				return;

			switch ( info.ButtonID )
			{
				case ButtonJoin:
				{
					if ( !from.InRange( m_Master, EventMaster.UseRange ) )
					{
						from.SendLocalizedMessage( 500446 ); // That is too far away.
						break;
					}

					if ( !EventManager.Active )
						m_Master.SayTo( from, "There is no event running right now. Check back soon!" );
					else if ( EventManager.IsParticipant( from ) )
						m_Master.SayTo( from, "You have already joined {0}.", EventManager.CurrentEvent );
					else if ( EventManager.Join( from ) )
						m_Master.SayTo( from, "You have joined {0}. Good luck!", EventManager.CurrentEvent );

					break;
				}
				case ButtonHowToPlay:
				{
					from.SendGump( new EventHowToPlayGump( from, m_Master ) );
					break;
				}
			}
		}
	}

	public class EventHowToPlayGump : Gump
	{
		private const int ButtonBack = 1;

		private EventMaster m_Master;

		public EventHowToPlayGump( Mobile from, EventMaster master ) : base( 100, 80 )
		{
			m_Master = master;

			EventGumpLayout.AddFrame( this, "How to Play", BuildBody() );

			int y = EventGumpLayout.Height - 70;

			EventGumpLayout.AddButton( this, 45, y, 4014, 4016, ButtonBack, "Back" );
			EventGumpLayout.AddButton( this, 330, y, 4017, 4019, 0, "Close" );
		}

		private static string BuildBody()
		{
			return "Joining<BR>Speak to an Event Master while an event is running and press Join Game." +
				"<BR><BR>During the event<BR>Follow the rules of the game being played. You stay in the event until it ends." +
				"<BR><BR>Your gear<BR>Nothing you bring can be lost, and nothing takes durability damage. Magic item bonuses are switched off so everyone plays on even ground." +
				"<BR><BR>Games<BR>Event games are coming soon. Each game will have its own rules listed here.";
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from == null || info.ButtonID != ButtonBack || m_Master == null || m_Master.Deleted )
				return;

			from.SendGump( new EventMasterGump( from, m_Master ) );
		}
	}
}
