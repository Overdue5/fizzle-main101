using System;
using Server;
using Server.Events;
using Server.Mobiles;
using Server.Network;

namespace Server.Gumps
{
	/* Fizzle: the Event Master's gumps. A stone frame with a scrolling text
	 * panel and three buttons along the bottom: Join Game, Spectate and How to
	 * Play (right-click to close).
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
		private const int ButtonSpectate = 3;

		private Mobile m_From;
		private EventMaster m_Master;

		public EventMasterGump( Mobile from, EventMaster master ) : base( 100, 80 )
		{
			m_From = from;
			m_Master = master;

			EventGumpLayout.AddFrame( this, "The Event Games", BuildBody() );

			int y = EventGumpLayout.Height - 70;

			EventGumpLayout.AddButton( this, 30, y, 4005, 4007, ButtonJoin, "Join Game" );
			EventGumpLayout.AddButton( this, 185, y, 4008, 4010, ButtonSpectate, "Spectate" );
			EventGumpLayout.AddButton( this, 340, y, 4011, 4013, ButtonHowToPlay, "How to Play" );
		}

		private static string BuildBody()
		{
			string status;

			// Status line on its own, then a blank line: light blue while an event runs, light red when none does.
			if ( !EventManager.Active )
				status = String.Format( "<BASEFONT COLOR=#{0:X6}>There is no event running right now.</BASEFONT><BR><BR>When one starts, the Event Masters dress in gold and it is announced to everyone online.", EventGumpLayout.NoEventColor );
			else if ( OneVsOne.JoinOpen )
				status = String.Format( "<BASEFONT COLOR=#{0:X6}>Event running now: {1}</BASEFONT><BR><BR>Joining closes in {2} ({3} joined so far). Press Join Game to fight, or Spectate to watch.", EventGumpLayout.RunningColor, EventManager.CurrentEvent, OneVsOne.FormatTime( OneVsOne.JoinTimeLeft ), OneVsOne.JoinerCount );
			else
				status = String.Format( "<BASEFONT COLOR=#{0:X6}>Event running now: {1}</BASEFONT><BR><BR>The fights have started and joining is closed. Press Spectate to watch.", EventGumpLayout.RunningColor, EventManager.CurrentEvent );

			return status +
				"<BR><BR>If you are new to events, press How to Play below to learn the rules." +
				"<BR><BR>Once you join an event, you will not be able to leave until it is complete." +
				"<BR><BR>You will not lose any items playing in an event. Everything you carry and wear is stored when you join, and given back as soon as you are knocked out (or when the event ends). You fight with the event gear instead.";
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from == null || m_Master == null || m_Master.Deleted )
				return;

			switch ( info.ButtonID )
			{
				case ButtonJoin:
				case ButtonSpectate:
				{
					if ( !from.InRange( m_Master, EventMaster.UseRange ) )
					{
						from.SendLocalizedMessage( 500446 ); // That is too far away.
						break;
					}

					if ( !EventManager.Active )
					{
						m_Master.SayTo( from, "There is no event running right now. Check back soon!" );
						break;
					}

					string problem = ( info.ButtonID == ButtonJoin ) ? OneVsOne.TryJoin( from ) : OneVsOne.TrySpectate( from );

					if ( problem != null )
						m_Master.SayTo( from, problem );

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
			return "The 1v1 Event<BR>One on one fights on horseback until only one player is left standing." +
				String.Format( "<BR><BR>Joining<BR>When an event starts you have {0} minutes to speak to an Event Master and press Join Game. After that, joining closes and you can only spectate. Spectate takes you to the spectate room to watch.", (int)OneVsOne.JoinTime.TotalMinutes ) +
				"<BR><BR>Your gear<BR>Everything you carry and wear is stored safely when you join. Every fighter gets the same gear: full plate armor of defense, 100 of each reagent, 25 each of Flamestrike, Lightning, Greater Heal and Energy Bolt scrolls, a full spellbook, 13 power weapons including a bow and crossbows with ammo, 2 shields, 50 bandages, and potions (25 total mana, 25 greater heal, 5 deadly poison, 5 invisibility, 25 lesser explosion, 10 refresh)." +
				"<BR><BR>The fights<BR>When joining closes, two players are picked at random and put in the arena on a horse. You can't dismount in the arena. You are frozen for 10 seconds with a countdown over your head, then fight! The winner gets fresh gear and waits for the next fight. The loser gets all their own items back straight away and goes to the spectate room. Leaving or logging out during a fight loses it." +
				"<BR><BR>The end<BR>The last player standing is the champion. Then everyone who is left goes to the spectate room and gets all their own items back. Nothing is lost.";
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
