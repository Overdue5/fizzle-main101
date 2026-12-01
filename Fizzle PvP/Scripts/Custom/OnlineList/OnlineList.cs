// =====================================================================
//  Online List + player mail
//  [on / [online   list: online players A-Z, then offline players A-Z in
//                  grey. Click a gem to write a message.
//  [mail           every message you have received, newest first.
//  New mail shows as a small icon in the upper right of the screen
//  (when it arrives, and at login while any is unread). Click it to
//  read; close it to ignore the mail for now.
//  Mail and the record online count are kept in Saves/OnlineList/.
// =====================================================================
using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.OnlineList
{
	public static class OnlineListSystem
	{
		// -----------------------------------------------------------------
		//  CONFIG
		// -----------------------------------------------------------------

		/// <summary>Name shown at the top of the list.</summary>
		public static string ShardName = "Fizzle PvP";

		/// <summary>Shortest gap between two messages from the same player.</summary>
		public static TimeSpan MessageDelay = TimeSpan.FromSeconds( 3.0 );

		/// <summary>Longest subject line, in letters.</summary>
		public static int MaxSubject = 40;

		/// <summary>Longest message, in letters.</summary>
		public static int MaxLength = 1000;

		/// <summary>Most messages one player keeps. When full, the oldest read one is dropped; if all are unread, new mail is refused.</summary>
		public static int MaxStored = 50;

		/// <summary>Show offline players at the end of the list.</summary>
		public static bool ShowOffline = true;

		/// <summary>Sound the receiver hears when a message arrives.</summary>
		public static int ArriveSound = 0x55;

		/// <summary>Where the new-mail popup sits on screen: upper right of a standard game window.</summary>
		public static int NotifyX = 520;
		public static int NotifyY = 30;

		// -----------------------------------------------------------------
		//  STATE
		// -----------------------------------------------------------------

		private static Dictionary<int, List<PlayerMessage>> m_Mail = new Dictionary<int, List<PlayerMessage>>();
		private static Dictionary<Mobile, DateTime> m_NextSend = new Dictionary<Mobile, DateTime>();
		private static int m_Record;

		private static string SaveDir = Path.Combine( "Saves", "OnlineList" );
		private static string SavePath = Path.Combine( SaveDir, "Mail.bin" );

		public static int Record { get { return m_Record; } }

		public static void Configure()
		{
			EventSink.WorldLoad += new WorldLoadEventHandler( OnLoad );
			EventSink.WorldSave += new WorldSaveEventHandler( OnSave );
		}

		public static void Initialize()
		{
			CommandSystem.Register( "on", AccessLevel.Player, new CommandEventHandler( Online_OnCommand ) );
			CommandSystem.Register( "online", AccessLevel.Player, new CommandEventHandler( Online_OnCommand ) );
			CommandSystem.Register( "mail", AccessLevel.Player, new CommandEventHandler( Mail_OnCommand ) );

			EventSink.Login += new LoginEventHandler( OnLogin );
		}

		[Usage( "online" )]
		[Aliases( "on" )]
		[Description( "Lists everyone online (A-Z), then offline players in grey. Click a name's gem to send them a message." )]
		private static void Online_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			m.CloseGump( typeof( OnlineListGump ) );
			m.SendGump( new OnlineListGump( m, 0 ) );
		}

		[Usage( "mail" )]
		[Description( "Shows every message you have received, newest first." )]
		private static void Mail_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			m.CloseGump( typeof( MailListGump ) );
			m.SendGump( new MailListGump( m, 0 ) );
		}

		// -----------------------------------------------------------------
		//  WHO IS LISTED
		// -----------------------------------------------------------------

		/// <summary>Staff only show up for other staff.</summary>
		private static bool CanList( Mobile viewer, Mobile m )
		{
			if ( m == null || m.Deleted || !( m is PlayerMobile ) )
				return false;

			if ( m.AccessLevel > AccessLevel.Player && viewer.AccessLevel < m.AccessLevel )
				return false;

			return true;
		}

		public static bool IsOnline( Mobile m )
		{
			return m != null && m.NetState != null;
		}

		/// <summary>Online players A-Z at the top, then (if enabled) offline players A-Z, always after them.</summary>
		public static List<Mobile> BuildList( Mobile viewer, out int onlineCount )
		{
			List<Mobile> online = new List<Mobile>();
			List<Mobile> offline = new List<Mobile>();

			foreach ( Mobile m in World.Mobiles.Values )
			{
				if ( !CanList( viewer, m ) )
					continue;

				if ( IsOnline( m ) )
					online.Add( m );
				else if ( ShowOffline )
					offline.Add( m );
			}

			online.Sort( CompareNames );
			offline.Sort( CompareNames );

			onlineCount = online.Count;

			if ( onlineCount > m_Record )
				m_Record = onlineCount;

			online.AddRange( offline );
			return online;
		}

		private static int CompareNames( Mobile a, Mobile b )
		{
			return String.Compare( a.Name ?? "", b.Name ?? "", StringComparison.OrdinalIgnoreCase );
		}

		// -----------------------------------------------------------------
		//  SENDING
		// -----------------------------------------------------------------

		public static void Send( Mobile from, Mobile to, string subject, string text )
		{
			if ( from == null || to == null || to.Deleted )
				return;

			subject = ( subject ?? "" ).Trim();

			if ( subject.Length > MaxSubject )
				subject = subject.Substring( 0, MaxSubject );

			text = ( text ?? "" ).Trim();

			if ( text.Length == 0 )
			{
				from.SendMessage( 0x22, "Thy message is empty." );
				return;
			}

			if ( text.Length > MaxLength )
				text = text.Substring( 0, MaxLength );

			if ( to == from )
			{
				from.SendMessage( 0x22, "Thou canst not send a message to thyself." );
				return;
			}

			DateTime next;

			if ( from.AccessLevel == AccessLevel.Player && m_NextSend.TryGetValue( from, out next ) && DateTime.UtcNow < next )
			{
				from.SendMessage( 0x22, "Thou must wait a moment before sending another message." );
				return;
			}

			List<PlayerMessage> box = GetBox( to, true );

			if ( box.Count >= MaxStored && !DropOldestRead( box ) )
			{
				from.SendMessage( 0x22, "{0}'s mailbox is full. Try again later.", to.Name );
				return;
			}

			m_NextSend[from] = DateTime.UtcNow + MessageDelay;

			box.Add( new PlayerMessage( from, subject, text, DateTime.UtcNow, false ) );

			if ( IsOnline( to ) )
			{
				from.SendMessage( 0x35, "Thy message has been sent to {0}.", to.Name );
				to.PlaySound( ArriveSound );
				to.SendMessage( 0x35, "Thou hast new mail from {0}.", from.Name );
				ShowNotify( to );
			}
			else
			{
				from.SendMessage( 0x35, "{0} is offline. They will see thy message when they next log in.", to.Name );
			}
		}

		private static bool DropOldestRead( List<PlayerMessage> box )
		{
			for ( int i = 0; i < box.Count; ++i )
			{
				if ( box[i].Read )
				{
					box.RemoveAt( i );
					return true;
				}
			}

			return false;
		}

		// -----------------------------------------------------------------
		//  READING
		// -----------------------------------------------------------------

		/// <summary>Every message, newest first.</summary>
		public static List<PlayerMessage> GetMail( Mobile m )
		{
			List<PlayerMessage> list = new List<PlayerMessage>();
			List<PlayerMessage> box = GetBox( m, false );

			if ( box != null )
			{
				for ( int i = box.Count - 1; i >= 0; --i )
					list.Add( box[i] );
			}

			return list;
		}

		public static int Unread( Mobile m )
		{
			List<PlayerMessage> box = GetBox( m, false );
			int count = 0;

			if ( box != null )
			{
				for ( int i = 0; i < box.Count; ++i )
				{
					if ( !box[i].Read )
						++count;
				}
			}

			return count;
		}

		/// <summary>Oldest unread message, or null.</summary>
		public static PlayerMessage FirstUnread( Mobile m )
		{
			List<PlayerMessage> box = GetBox( m, false );

			if ( box != null )
			{
				for ( int i = 0; i < box.Count; ++i )
				{
					if ( !box[i].Read )
						return box[i];
				}
			}

			return null;
		}

		/// <summary>Newest unread message, or null -- named when the icon is closed.</summary>
		public static PlayerMessage LastUnread( Mobile m )
		{
			List<PlayerMessage> box = GetBox( m, false );

			if ( box != null )
			{
				for ( int i = box.Count - 1; i >= 0; --i )
				{
					if ( !box[i].Read )
						return box[i];
				}
			}

			return null;
		}

		/// <summary>Opens a message and marks it read.</summary>
		public static void Open( Mobile m, PlayerMessage msg, int listPage )
		{
			if ( m == null || msg == null )
				return;

			msg.Read = true;

			m.CloseGump( typeof( ReadMessageGump ) );
			m.SendGump( new ReadMessageGump( m, msg, listPage ) );
		}

		public static void Delete( Mobile m, PlayerMessage msg )
		{
			List<PlayerMessage> box = GetBox( m, false );

			if ( box == null )
				return;

			box.Remove( msg );

			if ( box.Count == 0 )
				m_Mail.Remove( m.Serial.Value );
		}

		/// <summary>The small new-mail popup, while anything is unread.</summary>
		public static void ShowNotify( Mobile m )
		{
			if ( !IsOnline( m ) || Unread( m ) == 0 )
				return;

			m.CloseGump( typeof( MailNotifyGump ) );
			m.SendGump( new MailNotifyGump( m ) );
		}

		private static List<PlayerMessage> GetBox( Mobile m, bool create )
		{
			List<PlayerMessage> box;

			if ( !m_Mail.TryGetValue( m.Serial.Value, out box ) && create )
			{
				box = new List<PlayerMessage>();
				m_Mail[m.Serial.Value] = box;
			}

			return box;
		}

		private static void OnLogin( LoginEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( m == null )
				return;

			int count = Unread( m );

			if ( count > 0 )
			{
				m.SendMessage( 0x35, "Thou hast {0} unread message{1}. Type {2}mail to see all thy mail.", count, count == 1 ? "" : "s", Server.Commands.CommandSystem.Prefix );
				Timer.DelayCall( TimeSpan.FromSeconds( 4.0 ), new TimerStateCallback( DelayedNotify ), m );
			}

			// Keep the record current even if nobody opens the list.
			int online = 0;

			foreach ( NetState ns in NetState.Instances )
			{
				if ( ns.Mobile != null && ns.Mobile.AccessLevel == AccessLevel.Player )
					++online;
			}

			if ( online > m_Record )
				m_Record = online;
		}

		private static void DelayedNotify( object state )
		{
			ShowNotify( state as Mobile );
		}

		// -----------------------------------------------------------------
		//  SAVE / LOAD
		// -----------------------------------------------------------------

		private static void OnSave( WorldSaveEventArgs e )
		{
			try
			{
				if ( !Directory.Exists( SaveDir ) )
					Directory.CreateDirectory( SaveDir );

				using ( FileStream fs = new FileStream( SavePath, FileMode.Create, FileAccess.Write ) )
				{
					BinaryWriter w = new BinaryWriter( fs );

					w.Write( (int)2 ); // version 2: subject; version 1: read flag
					w.Write( m_Record );
					w.Write( m_Mail.Count );

					foreach ( KeyValuePair<int, List<PlayerMessage>> kv in m_Mail )
					{
						w.Write( kv.Key );
						w.Write( kv.Value.Count );

						for ( int i = 0; i < kv.Value.Count; ++i )
						{
							PlayerMessage msg = kv.Value[i];

							w.Write( msg.FromSerial );
							w.Write( msg.FromName ?? "" );
							w.Write( msg.Subject ?? "" );
							w.Write( msg.Text ?? "" );
							w.Write( msg.Sent.Ticks );
							w.Write( msg.Read );
						}
					}

					w.Flush();
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "OnlineList: failed to save mail: {0}", ex.Message );
			}
		}

		private static void OnLoad()
		{
			m_Mail.Clear();

			if ( !File.Exists( SavePath ) )
				return;

			try
			{
				using ( FileStream fs = new FileStream( SavePath, FileMode.Open, FileAccess.Read ) )
				{
					BinaryReader r = new BinaryReader( fs );

					int version = r.ReadInt32();

					m_Record = r.ReadInt32();

					int boxes = r.ReadInt32();

					for ( int b = 0; b < boxes; ++b )
					{
						int serial = r.ReadInt32();
						int count = r.ReadInt32();

						List<PlayerMessage> box = new List<PlayerMessage>();

						for ( int i = 0; i < count; ++i )
						{
							int from = r.ReadInt32();
							string name = r.ReadString();
							string subject = ( version >= 2 ) ? r.ReadString() : "";
							string text = r.ReadString();
							DateTime sent = new DateTime( r.ReadInt64(), DateTimeKind.Utc );
							bool read = ( version >= 1 ) ? r.ReadBoolean() : false;

							box.Add( new PlayerMessage( from, name, subject, text, sent, read ) );
						}

						// Drop mail for characters that no longer exist.
						if ( box.Count > 0 && World.FindMobile( serial ) != null )
							m_Mail[serial] = box;
					}
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "OnlineList: failed to load mail: {0}", ex.Message );
			}
		}

		/// <summary>"5 minutes", "2 hours", "3 days".</summary>
		public static string Ago( DateTime sent )
		{
			TimeSpan t = DateTime.UtcNow - sent;

			if ( t.TotalMinutes < 1 )
				return "just now";

			if ( t.TotalHours < 1 )
				return String.Format( "{0} min ago", (int)t.TotalMinutes );

			if ( t.TotalDays < 1 )
				return String.Format( "{0} hr{1} ago", (int)t.TotalHours, (int)t.TotalHours == 1 ? "" : "s" );

			return String.Format( "{0} day{1} ago", (int)t.TotalDays, (int)t.TotalDays == 1 ? "" : "s" );
		}
	}

	public class PlayerMessage
	{
		public readonly int FromSerial;
		public readonly string FromName;
		public readonly string Subject;
		public readonly string Text;
		public readonly DateTime Sent;
		public bool Read;

		public PlayerMessage( Mobile from, string subject, string text, DateTime sent, bool read ) : this( from.Serial.Value, from.Name, subject, text, sent, read )
		{
		}

		public PlayerMessage( int fromSerial, string fromName, string subject, string text, DateTime sent, bool read )
		{
			FromSerial = fromSerial;
			FromName = fromName;
			Subject = subject;
			Text = text;
			Sent = sent;
			Read = read;
		}

		public Mobile From { get { return World.FindMobile( FromSerial ); } }

		/// <summary>The subject, or the start of the message when there is none.</summary>
		public string Heading( int max )
		{
			string text = ( Subject != null && Subject.Length > 0 ) ? Subject : ( Text ?? "" );
			text = text.Replace( '\n', ' ' ).Replace( '\r', ' ' );
			return text.Length > max ? String.Concat( text.Substring( 0, max - 2 ), "..." ) : text;
		}
	}

	// =================================================================
	//  Shared look -- the same art as the travel stone gump.
	// =================================================================
	public static class OnlineListArt
	{
		public const int PageArt	= 3500;		// light grey page with ornate corners
		public const int GemOff		= 1209;		// small blue gem button
		public const int GemOn		= 1210;
		public const int NextArt	= 4005;		// arrow, next page / send / reply
		public const int NextArtOn	= 4007;
		public const int PrevArt	= 4014;		// arrow, previous page / back
		public const int PrevArtOn	= 4016;
		public const int CloseArt	= 4017;		// X
		public const int CloseArtOn	= 4019;

		/* Label hues. The client shows a label one hue higher than the number
		 * given, so these are one less than the hue you see.
		 */
		public const int HueText	= 1152;		// shows as 1153, white -- online names, headings
		public const int HueOffline	= 0x3B1;	// shows as 0x3B2, grey -- hints, guild tags, previews
		public const int HueOfflineName	= 0;	// shows as 1, black -- offline names on the list
		public const int HueRecord	= 55;		// shows as 56 -- record line
		public const int HueUnread	= 55;		// shows as 56 -- unread mail

		public const int CharWidth	= 7;

		/// <summary>Approximate pixel width of a line in the label font.</summary>
		public static int Measure( string text )
		{
			int width = 0;

			for ( int i = 0; i < text.Length; ++i )
			{
				char c = text[i];

				if ( c == ' ' || c == 'i' || c == 'l' || c == '\'' || c == '.' || c == ',' || c == ':' || c == '!' )
					width += 4;
				else if ( c == 'm' || c == 'w' || c == 'M' || c == 'W' )
					width += 10;
				else if ( Char.IsUpper( c ) )
					width += 9;
				else
					width += 7;
			}

			return width;
		}
	}

	// =================================================================
	//  The list
	// =================================================================
	public class OnlineListGump : Gump
	{
		private const int Width = 420;
		private const int Height = 620;

		// The emblem in its own small framed square on the top edge, like the travel stone's globe.
		private const int IconArt = 5504;
		private const int IconSize = 60;	// roughly, for centring
		private const int CrestSize = 84;	// the square behind the emblem
		private const int PageTop = 44;		// main page starts below the square's top

		private const int PerPage = 15;		// one column, a line between each player

		// Framed boxes (same art as the page), like the travel stone: one for the names, one for the footer.
		private const int BoxX = 20;
		private const int BoxWidth = Width - 40;
		private const int ListY = CrestSize + 52;
		private const int ListH = PerPage * 26 + 20;
		private const int FooterY = ListY + ListH + 6;
		private const int FooterH = 64;

		private const int RowX = BoxX + 16;
		private const int RowsY = ListY + 12;
		private const int Row = 26;
		private const int GuildX = BoxX + 230;		// guild tag column

		// Thin line between players: a 1 px strip of dark tile.
		private const int LineArt = 2624;

		private const int ButtonPrev = 1;
		private const int ButtonNext = 2;
		private const int ButtonEntryBase = 100;

		private Mobile m_Viewer;
		private List<Mobile> m_List;
		private int m_Page;

		public OnlineListGump( Mobile viewer, int page ) : base( 60, 40 )
		{
			m_Viewer = viewer;

			int onlineCount;
			m_List = OnlineListSystem.BuildList( viewer, out onlineCount );

			int pages = Math.Max( 1, ( m_List.Count + PerPage - 1 ) / PerPage );

			if ( page < 0 )
				page = 0;
			else if ( page >= pages )
				page = pages - 1;

			m_Page = page;

			AddPage( 0 );

			AddBackground( 0, PageTop, Width, Height - PageTop, OnlineListArt.PageArt );

			// Emblem in a small framed square, sitting on the top edge.
			AddBackground( ( Width - CrestSize ) / 2, 0, CrestSize, CrestSize, OnlineListArt.PageArt );
			AddImage( ( Width - IconSize ) / 2, ( CrestSize - IconSize ) / 2, IconArt );

			Centered( CrestSize + 10, String.Format( "{0} Online List", OnlineListSystem.ShardName ), OnlineListArt.HueText );
			Centered( CrestSize + 30, String.Format( "{0} Player{1} Online", onlineCount, onlineCount == 1 ? "" : "s" ), OnlineListArt.HueText );

			AddBackground( BoxX, ListY, BoxWidth, ListH, OnlineListArt.PageArt );

			int start = m_Page * PerPage;
			int end = Math.Min( start + PerPage, m_List.Count );

			for ( int i = start; i < end; ++i )
			{
				Mobile m = m_List[i];

				int slot = i - start;
				int y = RowsY + ( slot * Row );

				bool online = OnlineListSystem.IsOnline( m );

				AddButton( RowX, y + 2, OnlineListArt.GemOff, OnlineListArt.GemOn, ButtonEntryBase + i, GumpButtonType.Reply, 0 );
				AddLabelCropped( RowX + 22, y, GuildX - RowX - 30, 20, online ? NameHue( viewer, m ) : OnlineListArt.HueOfflineName, m.Name ?? "(no name)" );
				AddLabelCropped( GuildX, y, BoxX + BoxWidth - GuildX - 16, 20, OnlineListArt.HueOffline, GuildText( m ) );

				// Line under each player but the last on the page.
				if ( i < end - 1 )
					AddImageTiled( BoxX + 12, y + Row - 4, BoxWidth - 24, 1, LineArt );
			}

			AddBackground( BoxX, FooterY, BoxWidth, FooterH, OnlineListArt.PageArt );

			/* Two centred lines with even space above, between and below them:
			 * the page line, with the arrows level with it at the box's ends,
			 * and the record line under it.
			 */
			int pageLine = FooterY + 14;
			int recordLine = pageLine + 22;

			// Nudged left: the letter estimate puts this line a little right of true centre.
			Centered( pageLine, String.Format( "Page {0} of {1}", m_Page + 1, pages ), OnlineListArt.HueText, PageLineNudge );

			if ( m_Page > 0 )
				AddButton( BoxX + 14, pageLine - 3, OnlineListArt.PrevArt, OnlineListArt.PrevArtOn, ButtonPrev, GumpButtonType.Reply, 0 );

			if ( m_Page < pages - 1 )
				AddButton( BoxX + BoxWidth - 48, pageLine - 3, OnlineListArt.NextArt, OnlineListArt.NextArtOn, ButtonNext, GumpButtonType.Reply, 0 );

			Centered( recordLine, String.Format( "{0} Record Online Players", OnlineListSystem.Record ), OnlineListArt.HueRecord );
		}

		/// <summary>Pixels the "Page 1 of 1" line is moved left (negative) or right to sit on true centre.</summary>
		private const int PageLineNudge = -8;

		/// <summary>
		/// The name in its notoriety colour, as you would see it overhead: blue
		/// for innocent, grey for criminal, dark red for murderers, and so on.
		/// Label hues show one higher than given, so one is taken off.
		/// </summary>
		private static int NameHue( Mobile viewer, Mobile m )
		{
			int noto = Notoriety.Compute( viewer, m );

			if ( noto < 0 || noto >= Notoriety.Hues.Length )
				return OnlineListArt.HueText;

			int hue = Notoriety.Hues[noto];

			return hue > 0 ? hue - 1 : OnlineListArt.HueText;
		}

		/// <summary>"Guild: [ABC]", or "Guild: [none]".</summary>
		private static string GuildText( Mobile m )
		{
			Server.Guilds.BaseGuild g = m.Guild;
			string abbr = ( g != null && !g.Disbanded && g.Abbreviation != null && g.Abbreviation.Length > 0 ) ? g.Abbreviation : "none";

			return String.Concat( "Guild: [", abbr, "]" );
		}

		private void Centered( int y, string text, int hue )
		{
			Centered( y, text, hue, 0 );
		}

		private void Centered( int y, string text, int hue, int nudge )
		{
			AddLabel( ( ( Width - OnlineListArt.Measure( text ) ) / 2 ) + nudge, y, hue, text );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from == null || from != m_Viewer )
				return;

			int id = info.ButtonID;

			if ( id == ButtonPrev )
			{
				from.SendGump( new OnlineListGump( from, m_Page - 1 ) );
			}
			else if ( id == ButtonNext )
			{
				from.SendGump( new OnlineListGump( from, m_Page + 1 ) );
			}
			else if ( id >= ButtonEntryBase )
			{
				int index = id - ButtonEntryBase;

				if ( index < 0 || index >= m_List.Count || m_List[index].Deleted )
					return;

				Mobile to = m_List[index];

				if ( to == from )
				{
					from.SendMessage( 0x22, "Thou canst not send a message to thyself." );
					from.SendGump( new OnlineListGump( from, m_Page ) );
					return;
				}

				from.SendGump( new WriteMessageGump( from, to, m_Page ) );
			}
		}
	}

	// =================================================================
	//  Writing a message: four pages of typing, flipped with the arrows
	//  on the right (UO typing boxes cannot scroll, so the "slider" turns
	//  pages instead -- what was typed on every page is kept).
	// =================================================================
	public class WriteMessageGump : Gump
	{
		private const int Width = 400;
		private const int Height = 320;

		private const int SubjectY = 64;
		private const int SubjectEntry = 10;

		private const int Pages = 4;
		private const int PageLetters = 250;	// Pages x PageLetters = 1,000

		private const int BoxX = 24;
		private const int BoxY = 96;
		private const int BoxW = Width - 48 - 24;	// leaves room for the slider
		private const int BoxH = 140;

		private const int SliderX = BoxX + BoxW + 6;
		private const int ArrowUp = 250, ArrowUpOn = 251;
		private const int ArrowDown = 252, ArrowDownOn = 253;
		private const int Track = 256;			// scroll bar track
		private const int Thumb = 254;			// scroll bar handle
		private const int ArrowSize = 16;
		private const int ThumbSize = 16;

		private const int ButtonBack = 0;
		private const int ButtonSend = 1;

		private Mobile m_From;
		private Mobile m_To;
		private int m_ListPage;

		private string m_Subject;

		public WriteMessageGump( Mobile from, Mobile to, int listPage ) : this( from, to, listPage, "" )
		{
		}

		public WriteMessageGump( Mobile from, Mobile to, int listPage, string subject ) : base( 80, 80 )
		{
			m_Subject = subject ?? "";
			m_From = from;
			m_To = to;
			m_ListPage = listPage;

			AddPage( 0 );

			AddBackground( 0, 0, Width, Height, OnlineListArt.PageArt );

			bool online = OnlineListSystem.IsOnline( to );

			Centered( 18, "Send a Message", OnlineListArt.HueText );
			Centered( 38, String.Format( "To: {0} ({1})", to.Name, online ? "online" : "offline" ), online ? OnlineListArt.HueText : OnlineListArt.HueOffline );

			// Subject line.
			AddLabel( BoxX, SubjectY + 3, OnlineListArt.HueText, "Subject:" );
			AddBackground( BoxX + 64, SubjectY, BoxW + 30 - 64, 26, 3000 );
			AddTextEntry( BoxX + 72, SubjectY + 3, BoxW + 30 - 80, 20, 0, SubjectEntry, m_Subject, OnlineListSystem.MaxSubject );

			AddBackground( BoxX, BoxY, BoxW + 30, BoxH, 3000 );

			Centered( BoxY + BoxH + 6, String.Format( "Up to {0:N0} letters", OnlineListSystem.MaxLength ), OnlineListArt.HueOffline );

			int buttons = Height - 44;

			AddButton( 40, buttons, OnlineListArt.NextArt, OnlineListArt.NextArtOn, ButtonSend, GumpButtonType.Reply, 0 );
			AddLabel( 74, buttons + 2, OnlineListArt.HueText, "Send" );

			AddButton( Width - 120, buttons, OnlineListArt.PrevArt, OnlineListArt.PrevArtOn, ButtonBack, GumpButtonType.Reply, 0 );
			AddLabel( Width - 86, buttons + 2, OnlineListArt.HueText, "Back" );

			int trackTop = BoxY + 4 + ArrowSize;
			int trackH = BoxH - 8 - ( ArrowSize * 2 );

			for ( int p = 1; p <= Pages; ++p )
			{
				AddPage( p );

				AddTextEntry( BoxX + 8, BoxY + 8, BoxW - 8, BoxH - 16, 0, p - 1, "", PageLetters );

				// The slider: up arrow, track with the handle at this page's spot, down arrow.
				if ( p > 1 )
					AddButton( SliderX, BoxY + 4, ArrowUp, ArrowUpOn, 0, GumpButtonType.Page, p - 1 );
				else
					AddImage( SliderX, BoxY + 4, ArrowUp );

				AddImageTiled( SliderX, trackTop, 15, trackH, Track );
				AddImage( SliderX, trackTop + ( ( trackH - ThumbSize ) * ( p - 1 ) / ( Pages - 1 ) ), Thumb );

				if ( p < Pages )
					AddButton( SliderX, BoxY + BoxH - 4 - ArrowSize, ArrowDown, ArrowDownOn, 0, GumpButtonType.Page, p + 1 );
				else
					AddImage( SliderX, BoxY + BoxH - 4 - ArrowSize, ArrowDown );

				AddLabel( SliderX - 6, BoxY + BoxH + 6, OnlineListArt.HueOffline, String.Format( "{0}/{1}", p, Pages ) );
			}
		}

		private void Centered( int y, string text, int hue )
		{
			AddLabel( ( Width - OnlineListArt.Measure( text ) ) / 2, y, hue, text );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from == null || from != m_From )
				return;

			if ( info.ButtonID != ButtonSend )
			{
				from.SendGump( new OnlineListGump( from, m_ListPage ) );
				return;
			}

			/* The pages, in order. If the previous page was typed full, the next
			 * carries straight on (it may be mid-word); otherwise join with a space.
			 */
			string text = "";
			bool prevFull = false;

			for ( int i = 0; i < Pages; ++i )
			{
				TextRelay entry = info.GetTextEntry( i );

				if ( entry == null || entry.Text == null || entry.Text.Trim().Length == 0 )
				{
					prevFull = false;
					continue;
				}

				string part = entry.Text;

				if ( text.Length > 0 && !prevFull && !text.EndsWith( " " ) && !part.StartsWith( " " ) )
					text += " ";

				text += part;
				prevFull = ( part.Length >= PageLetters );
			}

			text = text.Trim();

			if ( text.Length == 0 )
			{
				from.SendMessage( 0x22, "Thy message is empty." );
				TextRelay keep = info.GetTextEntry( SubjectEntry );
				from.SendGump( new WriteMessageGump( from, m_To, m_ListPage, keep != null ? keep.Text : m_Subject ) );
				return;
			}

			TextRelay subjectEntry = info.GetTextEntry( SubjectEntry );

			OnlineListSystem.Send( from, m_To, subjectEntry != null ? subjectEntry.Text : "", text );
		}
	}

	// =================================================================
	//  New mail: a small popup in the upper right, in the travel stone
	//  style. Read opens the message; Ignore (or closing it) leaves it
	//  unread and says so in chat.
	// =================================================================
	public class MailNotifyGump : Gump
	{
		public const int IconArt = 4036;	// mail bag, used in the [mail header

		private const int Width = 270;
		private const int Height = 150;

		private const int BoxX = 14;
		private const int BoxY = 38;
		private const int BoxW = Width - 28;
		private const int BoxH = 56;

		private const int ButtonIgnore = 0;
		private const int ButtonRead = 1;

		private Mobile m_Owner;
		private PlayerMessage m_Message;

		public MailNotifyGump( Mobile owner ) : base( OnlineListSystem.NotifyX, OnlineListSystem.NotifyY )
		{
			m_Owner = owner;
			m_Message = OnlineListSystem.FirstUnread( owner );

			Closable = true;
			Dragable = true;

			AddPage( 0 );

			AddBackground( 0, 0, Width, Height, OnlineListArt.PageArt );

			int unread = OnlineListSystem.Unread( owner );

			Centered( 13, unread > 1 ? String.Format( "New Mail ({0})", unread ) : "New Mail", OnlineListArt.HueText );

			// Who it is from and how it starts, in a framed box.
			AddBackground( BoxX, BoxY, BoxW, BoxH, OnlineListArt.PageArt );

			if ( m_Message != null )
			{
				AddLabelCropped( BoxX + 14, BoxY + 9, BoxW - 28, 20, OnlineListArt.HueUnread, String.Concat( "From: ", m_Message.FromName ) );
				AddLabelCropped( BoxX + 14, BoxY + 29, BoxW - 28, 20, OnlineListArt.HueOffline, m_Message.Heading( 30 ) );
			}

			int buttons = Height - 44;

			AddButton( 24, buttons, OnlineListArt.NextArt, OnlineListArt.NextArtOn, ButtonRead, GumpButtonType.Reply, 0 );
			AddLabel( 58, buttons + 2, OnlineListArt.HueText, "Read" );

			AddButton( Width - 110, buttons, OnlineListArt.CloseArt, OnlineListArt.CloseArtOn, ButtonIgnore, GumpButtonType.Reply, 0 );
			AddLabel( Width - 76, buttons + 2, OnlineListArt.HueText, "Ignore" );
		}

		private static string Preview( string text )
		{
			text = ( text ?? "" ).Replace( '\n', ' ' ).Replace( '\r', ' ' );
			return text.Length > 30 ? String.Concat( text.Substring( 0, 28 ), "..." ) : text;
		}

		private void Centered( int y, string text, int hue )
		{
			AddLabel( ( Width - OnlineListArt.Measure( text ) ) / 2, y, hue, text );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from == null || from != m_Owner )
				return;

			if ( info.ButtonID == ButtonRead )
			{
				PlayerMessage msg = ( m_Message != null && !m_Message.Read ) ? m_Message : OnlineListSystem.FirstUnread( from );

				if ( msg != null )
					OnlineListSystem.Open( from, msg, 0 );
				else
					from.SendGump( new MailListGump( from, 0 ) );
			}
			else
			{
				// Ignore button or closed: the mail stays unread in [mail.
				PlayerMessage msg = m_Message != null ? m_Message : OnlineListSystem.LastUnread( from );

				if ( msg != null )
					from.SendMessage( 0x3B2, "You ignore {0}'s mail.", msg.FromName );
			}
		}
	}

	// =================================================================
	//  [mail -- every message, newest first. Unread names in hue 56.
	// =================================================================
	public class MailListGump : Gump
	{
		private const int Width = 440;
		private const int Height = 470;

		private const int CrestSize = 84;
		private const int PageTop = 44;
		private const int IconSize = 28;	// the 4036 mail icon is small -- about 28 px square
		private const int IconNudgeX = -4;	// measured from a screenshot: moves the bag onto the frame's true centre
		private const int IconNudgeY = -3;

		private const int PerPage = 10;
		private const int Row = 24;

		private const int BoxX = 20;
		private const int BoxWidth = Width - 40;
		private const int ListY = CrestSize + 52;
		private const int ListH = PerPage * Row + 24;
		private const int FooterY = ListY + ListH + 6;
		private const int FooterH = 40;

		private const int ButtonPrev = 1;
		private const int ButtonNext = 2;
		private const int ButtonEntryBase = 100;

		private Mobile m_Owner;
		private List<PlayerMessage> m_Mail;
		private int m_Page;

		public MailListGump( Mobile owner, int page ) : base( 60, 40 )
		{
			m_Owner = owner;
			m_Mail = OnlineListSystem.GetMail( owner );

			int pages = Math.Max( 1, ( m_Mail.Count + PerPage - 1 ) / PerPage );

			if ( page < 0 )
				page = 0;
			else if ( page >= pages )
				page = pages - 1;

			m_Page = page;

			AddPage( 0 );

			AddBackground( 0, PageTop, Width, Height - PageTop, OnlineListArt.PageArt );

			// Mail icon in a small framed square on the top edge.
			AddBackground( ( Width - CrestSize ) / 2, 0, CrestSize, CrestSize, OnlineListArt.PageArt );
			AddImage( ( ( Width - IconSize ) / 2 ) + IconNudgeX, ( ( CrestSize - IconSize ) / 2 ) + IconNudgeY, MailNotifyGump.IconArt );

			int unread = OnlineListSystem.Unread( owner );

			Centered( CrestSize + 10, "Thy Mail", OnlineListArt.HueText );
			Centered( CrestSize + 30, String.Format( "{0} unread of {1}", unread, m_Mail.Count ), OnlineListArt.HueText );

			AddBackground( BoxX, ListY, BoxWidth, ListH, OnlineListArt.PageArt );

			if ( m_Mail.Count == 0 )
			{
				Centered( ListY + 14, "Thou hast no mail.", OnlineListArt.HueOffline );
			}
			else
			{
				int start = m_Page * PerPage;
				int end = Math.Min( start + PerPage, m_Mail.Count );

				for ( int i = start; i < end; ++i )
				{
					PlayerMessage msg = m_Mail[i];
					int y = ListY + 12 + ( ( i - start ) * Row );

					AddButton( BoxX + 14, y + 2, OnlineListArt.GemOff, OnlineListArt.GemOn, ButtonEntryBase + i, GumpButtonType.Reply, 0 );
					AddLabelCropped( BoxX + 36, y, 110, 20, msg.Read ? OnlineListArt.HueText : OnlineListArt.HueUnread, msg.FromName );
					AddLabelCropped( BoxX + 150, y, 150, 20, OnlineListArt.HueOffline, msg.Heading( 24 ) );
					AddLabelCropped( BoxX + 306, y, 84, 20, OnlineListArt.HueOffline, OnlineListSystem.Ago( msg.Sent ) );
				}
			}

			AddBackground( BoxX, FooterY, BoxWidth, FooterH, OnlineListArt.PageArt );

			int line = FooterY + 11;

			Centered( line, String.Format( "Page {0} of {1}", m_Page + 1, pages ), OnlineListArt.HueText );

			if ( m_Page > 0 )
				AddButton( BoxX + 14, line - 3, OnlineListArt.PrevArt, OnlineListArt.PrevArtOn, ButtonPrev, GumpButtonType.Reply, 0 );

			if ( m_Page < pages - 1 )
				AddButton( BoxX + BoxWidth - 48, line - 3, OnlineListArt.NextArt, OnlineListArt.NextArtOn, ButtonNext, GumpButtonType.Reply, 0 );
		}

		private static string Preview( string text )
		{
			text = ( text ?? "" ).Replace( '\n', ' ' ).Replace( '\r', ' ' );
			return text.Length > 24 ? String.Concat( text.Substring( 0, 22 ), "..." ) : text;
		}

		private void Centered( int y, string text, int hue )
		{
			AddLabel( ( Width - OnlineListArt.Measure( text ) ) / 2, y, hue, text );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from == null || from != m_Owner )
				return;

			int id = info.ButtonID;

			if ( id == ButtonPrev )
				from.SendGump( new MailListGump( from, m_Page - 1 ) );
			else if ( id == ButtonNext )
				from.SendGump( new MailListGump( from, m_Page + 1 ) );
			else if ( id >= ButtonEntryBase )
			{
				int index = id - ButtonEntryBase;

				if ( index >= 0 && index < m_Mail.Count )
					OnlineListSystem.Open( from, m_Mail[index], m_Page );
			}
		}
	}

	// =================================================================
	//  Reading a message (scroll bar for long ones).
	// =================================================================
	public class ReadMessageGump : Gump
	{
		private const int Width = 400;
		private const int Height = 290;

		private const int ButtonClose = 0;
		private const int ButtonReply = 1;
		private const int ButtonDelete = 2;
		private const int ButtonMail = 3;

		private Mobile m_Reader;
		private PlayerMessage m_Message;
		private int m_ListPage;

		public ReadMessageGump( Mobile reader, PlayerMessage msg, int listPage ) : base( 100, 100 )
		{
			m_Reader = reader;
			m_Message = msg;
			m_ListPage = listPage;

			AddPage( 0 );

			AddBackground( 0, 0, Width, Height, OnlineListArt.PageArt );

			Centered( 18, String.Format( "Message from {0}", msg.FromName ), OnlineListArt.HueText );
			string subject = ( msg.Subject != null && msg.Subject.Length > 0 ) ? msg.Subject : "(no subject)";
			Centered( 38, String.Format( "{0}  -  {1}", subject, OnlineListSystem.Ago( msg.Sent ) ), OnlineListArt.HueOffline );

			// The message on a stone box with a scroll bar.
			AddHtml( 24, 62, Width - 48, 150, Utility.FixHtml( msg.Text ), true, true );

			int buttons = Height - 54;

			Mobile from = msg.From;

			if ( from != null && !from.Deleted )
			{
				AddButton( 24, buttons, OnlineListArt.NextArt, OnlineListArt.NextArtOn, ButtonReply, GumpButtonType.Reply, 0 );
				AddLabel( 58, buttons + 2, OnlineListArt.HueText, "Reply" );
			}

			AddButton( 150, buttons, OnlineListArt.NextArt, OnlineListArt.NextArtOn, ButtonMail, GumpButtonType.Reply, 0 );
			AddLabel( 184, buttons + 2, OnlineListArt.HueText, "All Mail" );

			AddButton( Width - 110, buttons, OnlineListArt.CloseArt, OnlineListArt.CloseArtOn, ButtonDelete, GumpButtonType.Reply, 0 );
			AddLabel( Width - 76, buttons + 2, OnlineListArt.HueText, "Delete" );
		}

		private void Centered( int y, string text, int hue )
		{
			AddLabel( ( Width - OnlineListArt.Measure( text ) ) / 2, y, hue, text );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from == null || from != m_Reader )
				return;

			switch ( info.ButtonID )
			{
				case ButtonReply:
				{
					Mobile to = m_Message.From;

					if ( to != null && !to.Deleted )
					{
						string re = m_Message.Subject ?? "";

						if ( !re.StartsWith( "Re: " ) )
							re = String.Concat( "Re: ", re.Length > 0 ? re : "your mail" );

						if ( re.Length > OnlineListSystem.MaxSubject )
							re = re.Substring( 0, OnlineListSystem.MaxSubject );

						from.SendGump( new WriteMessageGump( from, to, 0, re ) );
					}

					break;
				}
				case ButtonDelete:
				{
					OnlineListSystem.Delete( from, m_Message );
					from.SendMessage( 0x3B2, "Message deleted." );
					from.SendGump( new MailListGump( from, m_ListPage ) );
					break;
				}
				case ButtonMail:
				{
					from.SendGump( new MailListGump( from, m_ListPage ) );
					break;
				}
			}

			// Anything still unread brings the icon back.
			OnlineListSystem.ShowNotify( from );
		}
	}
}
