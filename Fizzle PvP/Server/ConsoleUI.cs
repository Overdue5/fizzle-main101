/***************************************************************************
 *                                ConsoleUI.cs
 *
 *   Styled startup console for Fizzle PvP: gradient logo, neofetch-style
 *   info panel, and a colorizer that timestamps and highlights log lines.
 *
 ***************************************************************************/

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Server
{
	public static class ConsoleUI
	{
		public const string ShardName = "Fizzle PvP";
		public const string ShardTagline = "Ultima Online  ·  The Second Age  ·  PvP Shard";

		private static TextWriter m_Raw;
		private static bool m_Enabled;
		private static bool m_TrueColor;

		public static bool Enabled { get { return m_Enabled; } }

		// ---------------------------------------------------------------- setup

		[DllImport( "kernel32.dll", SetLastError = true )]
		private static extern IntPtr GetStdHandle( int nStdHandle );

		[DllImport( "kernel32.dll", SetLastError = true )]
		private static extern bool GetConsoleMode( IntPtr hConsoleHandle, out uint lpMode );

		[DllImport( "kernel32.dll", SetLastError = true )]
		private static extern bool SetConsoleMode( IntPtr hConsoleHandle, uint dwMode );

		private const int STD_OUTPUT_HANDLE = -11;
		private const uint ENABLE_VIRTUAL_TERMINAL_PROCESSING = 0x0004;

		/// <summary>
		/// Call before Console.Out is captured. Returns the writer that should be
		/// used as the console stream (a colorizer when styling is available).
		/// </summary>
		public static TextWriter Initialize()
		{
			try
			{
				if ( Console.IsOutputRedirected )
					return Console.Out;

				try { Console.OutputEncoding = new UTF8Encoding( false ); } catch { }

				m_TrueColor = EnableVirtualTerminal();
				m_Raw = Console.Out;
				m_Enabled = true;

				return new ConsoleColorizer( m_Raw );
			}
			catch
			{
				m_Enabled = false;
				return Console.Out;
			}
		}

		private static bool EnableVirtualTerminal()
		{
			try
			{
				if ( Environment.OSVersion.Platform == PlatformID.Unix || Environment.OSVersion.Platform == PlatformID.MacOSX )
					return true;

				IntPtr handle = GetStdHandle( STD_OUTPUT_HANDLE );

				uint mode;
				if ( !GetConsoleMode( handle, out mode ) )
					return false;

				if ( ( mode & ENABLE_VIRTUAL_TERMINAL_PROCESSING ) != 0 )
					return true;

				return SetConsoleMode( handle, mode | ENABLE_VIRTUAL_TERMINAL_PROCESSING );
			}
			catch
			{
				return false;
			}
		}

		// --------------------------------------------------------------- colors

		public struct Rgb
		{
			public byte R, G, B;
			public Rgb( int r, int g, int b ) { R = (byte)r; G = (byte)g; B = (byte)b; }

			public Rgb Scale( double f )
			{
				return new Rgb( (int)( R * f ), (int)( G * f ), (int)( B * f ) );
			}

			public static Rgb Lerp( Rgb a, Rgb b, double t )
			{
				if ( t < 0 ) t = 0; else if ( t > 1 ) t = 1;
				return new Rgb( (int)( a.R + ( b.R - a.R ) * t ), (int)( a.G + ( b.G - a.G ) * t ), (int)( a.B + ( b.B - a.B ) * t ) );
			}
		}

		// Theme
		private static readonly Rgb Ember   = new Rgb( 255, 122,  24 );
		private static readonly Rgb Arcane  = new Rgb( 214,  52, 255 );
		private static readonly Rgb Frost   = new Rgb(  64, 156, 255 );
		private static readonly Rgb Gold    = new Rgb( 255, 204,  64 );
		private static readonly Rgb Steel   = new Rgb( 210, 222, 236 );
		private static readonly Rgb SteelDk = new Rgb( 140, 140, 140 );
		private static readonly Rgb Leather = new Rgb( 150,  92,  52 );
		private static readonly Rgb Rose    = new Rgb( 255,  96, 140 );
		private static readonly Rgb MoonGlow= new Rgb( 150, 190, 255 );
		private static readonly Rgb Moon    = new Rgb( 226, 234, 255 );
		private static readonly Rgb SunCore = new Rgb( 255, 226, 110 );
		private static readonly Rgb SunEdge = new Rgb( 255, 140,  40 );
		private static readonly Rgb Star    = new Rgb( 255, 244, 200 );
		private static readonly Rgb StarDim = new Rgb( 150, 160, 200 );
		private static readonly Rgb StoneHi = new Rgb( 190, 196, 214 );
		private static readonly Rgb StoneLo = new Rgb( 112, 118, 140 );
		private static readonly Rgb Wall    = new Rgb(  92,  96, 118 );
		private static readonly Rgb Window  = new Rgb( 255, 196,  72 );
		private static readonly Rgb Banner  = new Rgb( 220,  40,  64 );
		private static readonly Rgb Grass   = new Rgb(  58, 112,  72 );
		private static readonly Rgb Path    = new Rgb( 150, 116,  80 );
		private static readonly Rgb Ruby    = new Rgb( 235,  48,  72 );
		private static readonly Rgb Key     = new Rgb( 200, 200, 200 );
		private static readonly Rgb Value   = new Rgb( 245, 245, 245 );
		private static readonly Rgb Dim     = new Rgb(  96,  96,  96 );
		private static readonly Rgb Accent  = new Rgb( 255, 255, 255 );
		private static readonly Rgb Good    = new Rgb(  96, 230, 128 );

		private static readonly Rgb[] m_Palette16 = new Rgb[]
		{
			new Rgb(0,0,0), new Rgb(0,0,128), new Rgb(0,128,0), new Rgb(0,128,128),
			new Rgb(128,0,0), new Rgb(128,0,128), new Rgb(128,128,0), new Rgb(192,192,192),
			new Rgb(128,128,128), new Rgb(0,0,255), new Rgb(0,255,0), new Rgb(0,255,255),
			new Rgb(255,0,0), new Rgb(255,0,255), new Rgb(255,255,0), new Rgb(255,255,255)
		};

		private static ConsoleColor Nearest( Rgb c )
		{
			int best = 7, bestDist = int.MaxValue;

			for ( int i = 1; i < m_Palette16.Length; ++i )
			{
				int dr = c.R - m_Palette16[i].R, dg = c.G - m_Palette16[i].G, db = c.B - m_Palette16[i].B;
				int d = dr * dr + dg * dg + db * db;

				if ( d < bestDist ) { bestDist = d; best = i; }
			}

			return (ConsoleColor)best;
		}

		// ---------------------------------------------------------------- rows

		private class Row
		{
			public List<KeyValuePair<string, Rgb>> Segs = new List<KeyValuePair<string, Rgb>>();
			public int Length;

			public Row Add( string text, Rgb color )
			{
				Segs.Add( new KeyValuePair<string, Rgb>( text, color ) );
				Length += text.Length;
				return this;
			}

			public Row Pad( int width )
			{
				if ( Length < width )
					Add( new string( ' ', width - Length ), Dim );
				return this;
			}

			public Row Append( Row other )
			{
				foreach ( KeyValuePair<string, Rgb> kvp in other.Segs )
					Add( kvp.Key, kvp.Value );
				return this;
			}
		}

		private static void Write( string text, Rgb c )
		{
			if ( m_TrueColor )
			{
				m_Raw.Write( "\x1b[38;2;{0};{1};{2}m{3}", c.R, c.G, c.B, text );
			}
			else
			{
				ConsoleColor old = Console.ForegroundColor;
				Console.ForegroundColor = Nearest( c );
				m_Raw.Write( text );
				m_Raw.Flush();
				Console.ForegroundColor = old;
			}
		}

		private static void ResetColor()
		{
			if ( m_TrueColor )
				m_Raw.Write( "\x1b[0m" );
		}

		private static void WriteRow( Row r )
		{
			foreach ( KeyValuePair<string, Rgb> kvp in r.Segs )
				Write( kvp.Key, kvp.Value );

			ResetColor();
			m_Raw.WriteLine();
		}

		// ---------------------------------------------------------------- logo

		// "Sphere Style" in blackletter between two Celtic crosses, drawn in
		// Braille dots. Monochrome: bright white fading to silver.
		internal static string[] m_TitleArt, m_CastleArt;
		internal static bool TestMode;
		internal static object[] TestLayout;

		internal static Rgb TitleColor( int row, int rows )
		{
			return Rgb.Lerp( new Rgb( 255, 255, 255 ), new Rgb( 150, 150, 150 ), (double)row / Math.Max( 1, rows - 1 ) );
		}

		internal static Rgb InkColor { get { return Ink; } }
		internal static Rgb InkDimColor { get { return InkDim; } }

		private static List<Row> BuildLogo()
		{
			string[] title = m_TitleArt = new string[]
			{
				"  ⠐⢶⣶⠖                                                                                      ⠲⣶⡶⠂  ",
				"   ⢸⣿          ⢀⣠⣴⣦⣄⣀⣀       ⢀ ⣠⠤                         ⣠⣤⣦⣤⣀⣀⡀           ⢀ ⣠⠄             ⣿⡇   ",
				"⣷⣤⡜⠁⡀⠙⣤⣴⡇    ⢀⡖⠉ ⠈⠉⠛⠛⠁ ⢠⣂  ⡀  ⢻⣿ ⣀    ⣀  ⢀⡀ ⢀   ⢀⡀     ⢀⡴⠋  ⠉⠛⠛⠋   ⣠⠎ ⣴⣀ ⢀⡀  ⢿⡟   ⢀⡀     ⢸⣦⣤⠋⢀⠈⢣⣤⣾",
				"⠟⠉⠱⢄⣀⠴⠉⠙⠇    ⣿ ⠠⣀⣤⣶⣿⠷⢦⡀⠘⢿⡷⠚⣿⣆ ⢸⣿⠘⢿⣦ ⣰⠏⢻⣧ ⠚⣿⡖⣿⠆⣠⡎⢻⣧     ⣼⡇ ⣀⣠⣴⣾⡿⠶⡄⠐⢺⣿⠛⠂⠙⣿⡆⠻⣷⡄ ⢸⡇ ⢀⡞⠙⣿⡄    ⠸⠋⠉⠦⣀⡠⠎⠉⠻",
				"   ⢸⣿        ⣿⣆ ⠉⠛⠉   ⡇ ⢸⡇ ⠸⣿ ⢸⣿ ⢸⣿ ⣿⡄⠚⠉  ⣿⡇  ⣿⡆⠒⠉     ⢻⣧⡀⠈⠛⠋⠁  ⢸ ⢸⣿   ⣿⡇ ⢻⣿ ⢸⡇ ⢸⣧⠐⠋⠁        ⣿⡇   ",
				"   ⢸⣿        ⠈⠿⣿⣶⣤⣤⣤⣴⠞⠁⠴⢾⣷⣄⡸⠋ ⣼⣿⡀⢸⡟ ⢻⣷⣀⣀ ⢠⣿⣧⠄ ⢻⣷⣄⣀     ⠈⠻⣿⣶⣦⣤⣤⣤⡶⠃ ⣸⣿⣄ ⢀⣿⣇ ⣸⠇ ⣼⣧⡠⠸⣿⣄⣀         ⣿⡇   ",
				"   ⢸⣿          ⠈⠉⠙⠋⠉⠁   ⢸⡏⠉   ⠈⠉⡠⠋   ⠉⠋   ⠈⠉   ⠉⠋         ⠉⠙⠛⠉⠁    ⠙⠃  ⠈⢁⡴⠃   ⠙  ⠈⠛⠁         ⣿⡇   ",
				"   ⢸⣿                   ⠈⠃     ⠊                                       ⠐⠁                    ⣿⡇   ",
				"  ⠠⠾⠿⠦                                                                                      ⠴⠿⠷⠄  ",
			};

			List<Row> rows = new List<Row>();

			for ( int i = 0; i < title.Length; ++i )
				rows.Add( new Row().Add( title[i], TitleColor( i, title.Length ) ) );

			return rows;
		}

		// -------------------------------------------------------------- castle
		// Braille-dot drawing (2x4 dots per character): castle, sun, crescent
		// moon and stars. Monochrome: white scene, grey ground.

		private static readonly Rgb Ink    = new Rgb( 240, 240, 240 );
		private static readonly Rgb InkDim = new Rgb( 140, 140, 140 );

		private static List<Row> BuildArt()
		{
			string[] art = m_CastleArt = new string[]
			{
				"     ⡀ ⢸  ⡀      ⡀                                  ",
				"  ⠻⣦ ⠹ ⠸ ⠸⠁⢠⡾⠃  ⠒⡗⠂   ⠈   ⣶⣶⣶⠖  ⠁       ⢀⠔⢀       ⠁ ",
				" ⠠⣄⡀⠁⢀⣤⣴⣤⣄ ⠁⣀⡤            ⡏⠉⠁          ⠐⢁⠴⡿         ",
				"⣀⣀⣀⡀⢀⣿⣿⣿⣿⣿⢇ ⣀⣀⣀⣀    ⢀    ⡠⡮⡀       ⠺⠂ ⢀⠁⣸⣿⣿         ",
				"  ⣀⡀ ⢿⣿⣿⢟⢕⠅ ⣀⡀          ⡤⡫⡮⡫⡄          ⠄⢸⣯⣽⣷⣄       ",
				" ⠈⠁⣀⠄ ⠉⠑⠁⠁ ⢄⡀⠉         ⡨⡮⡫⡮⡫⡮⡀ ⠁    ⡀  ⠐⢄⠙⢟⣻⣿⣿⣿⠞⠁   ",
				"  ⠾⠋ ⡼ ⢸ ⠸⡄⠈⠻⠆⠂       ⠈⢿⣾⣿⣾⣿⢞⠏     ⠈⠋    ⠑ ⠄⢈ ⠄⠐⠁   ",
				"       ⢸   ⠐⠤⠔   ⡀     ⢸⣿⠁ ⢹⢕⠄     ⡀  ⢀             ",
				"  ⠐      ⠑⠒⠁    ⡮⡫⡆⡀⢀⡀⢀⣸⣿⣤⣤⣼⢕⡀⢀⡀  ⡮⡫⡆               ",
				"            ⡀  ⡨⡮⡫⡮⡋⠸⣷⣾⣿⣿⣿⣿⣿⣷⣷⣾⠷ ⡨⡮⡫⡮⡂         ⠠⢼⠤  ",
				"           ⠒⡗⠂⢬⣫⣮⣫⣮⣫⠆⣿⡿⠻⣿⡿⠻⣿⡿⠻⣗⠅⢬⣫⣮⣫⣮⣫⠆         ⠈   ",
				" ⢀            ⠈⣿⣿⣿⣟⠍ ⣿⡇ ⣿⡇ ⣿⡇ ⣗⠅⠈⣿⣿⣿⣟⠍              ",
				"       ⢰⣆⣰⣆⣰⣆⡀ ⣿⡏⠈⣗⠅ ⣿⣿⣿⣿⣿⣿⣿⣿⣿⣗⠅ ⣿⡏⠈⣗⠅ ⣶⣀⣶⣀⣶⣀    ⠐  ",
				"       ⠈⣿⣿⣿⣿⢝⠁ ⣿⣷⣶⣗⠅ ⣿⣿⣿⣿⣿⣿⣿⣿⣿⣗⠅ ⣿⣷⣶⣗⠅ ⢹⣿⣿⣿⣟⠍       ",
				"  ⢀     ⣿⡟⠙⣿⢕  ⣿⡟⠙⣗⠅ ⣿⣿⣿⣿⣿⣿⣿⣿⣿⣗⠅ ⣿⡟⠙⣗⠅ ⢸⣿⠋⢻⣗⠅       ",
				" ⢀⣻⣃    ⣿⣧⣤⣿⢕⢶⡀⣿⣷⣶⣗⠵⡀⣿⣿⣿⣿⣿⣿⣿⣿⣿⣗⠵⡀⣿⣷⣶⣗⠵⣀⢾⣿⣤⣼⣗⠅   ⢐⣗  ",
				" ⣘⣻⣛⡀   ⣻⣻⣻⣻⢑⢸⡃⢻⣻⣻⢓⠁⡃⣻⣻⣻⠛⡟⢺⠛⣿⣻⣓⠁⡃⣻⢻⣻⣓⠁⣻⢸⣻⣻⣻⣓⠁   ⣛⣟⡃ ",
				"⢀⣻⣿⣿⣳⡷  ⣻⣻⣻⣻⢑⢸⡃⣸⣻⣻⣐⠁⡃⣻⣻⡋⣉⣏⣹⣉⡏⣻⣓⠁⡃⣻⣸⣻⣓ ⣻⢸⣻⣻⣻⣓⠁ ⠠⣾⣻⣿⣛⡀",
				"⣚⣿⣿⣿⣿⡿⠇ ⣻⣻⣻⣻⢑⢸⡃⣻⣻⣻⣓⠁⡃⣻⣻⡃⠤⡧⢼⠤⡇⣻⣓⠁⡃⣻⣻⣻⣓⠁⣻⢸⣻⣻⣻⣓⠁ ⢾⣿⣿⣿⣿⣃",
				"⡛⢛⢻⡻⢿⡿⡿⢀⣻⣻⣻⣻⣑⢸⡃⣻⣻⣻⣓⢁⡃⣻⣻⡃⠒⡗⢺⠒⡇⣻⣓⢁⡃⣻⣻⣻⣓⢁⣻⣸⣻⣻⣻⣓⠁⡰⢿⡿⡿⣟⠛⡛",
				"⠉⠉⠭⠭⠉⠉⠭⠭⠉⠉⠭⠭⠉⠉⠭⠭⠉⠉⠭⠭⠉⠉⠭⢸⡇⣿⢸⡇⣿⠈⠭⠭⠉⠉⠭⠭⠉⠉⠭⠭⠉⠉⠭⠭⠉⠉⠭⠭⠉⠉⠭⠭",
				"⣤⡤⣭⡭⣤⡤⣭⡭⣤⡤⣭⡭⣤⡤⣭⡭⣤⡤⣭⡭⣤⡤⣭⡸⣇⡿⣸⡇⣿⡠⣭⡭⣤⡤⣭⡭⣤⡤⣭⡭⣤⡤⣭⡭⣤⡤⣭⡭⣤⡤⣭⡭",
				"⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔",
				"⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔⢁⠔",
			};

			List<Row> rows = new List<Row>();

			for ( int r = 0; r < art.Length; ++r )
				rows.Add( new Row().Add( art[r], r >= art.Length - 4 ? InkDim : Ink ) );

			return rows;
		}

		// --------------------------------------------------------------- panel

		private const int PanelWidth = 50;

		private static Row Field( string key, string value )
		{
			if ( value == null )
				value = "";

			int room = PanelWidth - key.Length - 6;

			if ( value.Length > room )
				value = "..." + value.Substring( value.Length - ( room - 3 ) );

			int dots = PanelWidth - 2 - key.Length - 2 - value.Length - 1;

			return new Row()
				.Add( ". ", Dim )
				.Add( key, Key )
				.Add( ": ", Dim )
				.Add( new string( '.', Math.Max( 1, dots ) ), Dim )
				.Add( " " + value, Value );
		}

		private static Row Header( string text, Rgb color )
		{
			int fill = PanelWidth - text.Length - 3;
			return new Row().Add( "- ", Dim ).Add( text, color ).Add( " " + new string( '─', Math.Max( 1, fill ) ), Dim );
		}

		private static string FormatUptime( long ms )
		{
			TimeSpan ts = TimeSpan.FromMilliseconds( ms );
			List<string> parts = new List<string>();

			if ( ts.Days > 0 )    parts.Add( ts.Days + ( ts.Days == 1 ? " day" : " days" ) );
			if ( ts.Hours > 0 )   parts.Add( ts.Hours + ( ts.Hours == 1 ? " hour" : " hours" ) );
			parts.Add( ts.Minutes + ( ts.Minutes == 1 ? " min" : " mins" ) );

			return String.Join( ", ", parts.ToArray() );
		}

		private static string FormatOS()
		{
			try
			{
				if ( OperatingSystem.IsWindows() )
				{
					Version v = Environment.OSVersion.Version;
					string name = v.Build >= 22000 ? "Windows 11" : ( v.Major >= 10 ? "Windows 10" : "Windows" );
					return String.Format( "{0} (build {1})", name, v.Build );
				}

				return RuntimeInformation.OSDescription;
			}
			catch
			{
				return Environment.OSVersion.ToString();
			}
		}

		private static string FormatMemory()
		{
			try
			{
				long bytes = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
				return String.Format( "{0:F1} GB", bytes / ( 1024.0 * 1024.0 * 1024.0 ) );
			}
			catch
			{
				return "Unknown";
			}
		}

		private static List<Row> BuildPanel( Version coreVersion, string arguments )
		{
			List<Row> rows = new List<Row>();

			string user = Environment.UserName.ToLowerInvariant();
			string host = Environment.MachineName.ToLowerInvariant();
			int headerFill = PanelWidth - user.Length - host.Length - 2;

			rows.Add( new Row().Add( user, Accent ).Add( "@", Value ).Add( host, Accent ).Add( " " + new string( '─', Math.Max( 1, headerFill ) ), Dim ) );

			rows.Add( Field( "Shard", ShardName ) );
			rows.Add( Field( "Era", "The Second Age (T2A)" ) );
			rows.Add( Field( "Core", String.Format( "RunUO {0}.{1} (build {2}.{3})", coreVersion.Major, coreVersion.Minor, coreVersion.Build, coreVersion.Revision ) ) );
			rows.Add( Field( "Runtime", RuntimeInformation.FrameworkDescription ) );
			rows.Add( Field( "OS", FormatOS() ) );
			rows.Add( Field( "Host", Environment.MachineName ) );
			rows.Add( Field( "Uptime", FormatUptime( Environment.TickCount64 ) ) );
			rows.Add( new Row() );

			rows.Add( Header( "Hardware", Accent ) );
			rows.Add( Field( "CPU", String.Format( "{0} cores ({1})", Environment.ProcessorCount, Core.Is64Bit ? "64-bit" : "32-bit" ) ) );
			rows.Add( Field( "Memory", FormatMemory() ) );
			rows.Add( Field( "GC Mode", System.Runtime.GCSettings.IsServerGC ? "Server" : "Workstation" ) );
			rows.Add( new Row() );

			rows.Add( Header( "Session", Accent ) );
			rows.Add( Field( "Started", DateTime.Now.ToString( "yyyy-MM-dd  HH:mm:ss" ) ) );
			rows.Add( Field( "Process ID", Environment.ProcessId.ToString() ) );
			rows.Add( Field( "Arguments", arguments.Length > 0 ? arguments : "none" ) );
			rows.Add( Field( "Directory", Core.BaseDirectory ) );

			return rows;
		}

		private static Row BuildSwatches()
		{
			Rgb[] swatch = new Rgb[] { new Rgb( 40, 40, 40 ), new Rgb( 70, 70, 70 ), new Rgb( 100, 100, 100 ), new Rgb( 130, 130, 130 ), new Rgb( 160, 160, 160 ), new Rgb( 190, 190, 190 ), new Rgb( 220, 220, 220 ), new Rgb( 255, 255, 255 ) };
			Row row = new Row();

			foreach ( Rgb c in swatch )
				row.Add( "███", c );

			return row;
		}

		// ---------------------------------------------------------------- show

		public static void ShowBanner( Version coreVersion, string arguments )
		{
			if ( !m_Enabled )
				return;

			try
			{
				try { Console.Title = ShardName + "  —  RunUO T2A Server"; } catch { }
				try { Console.Clear(); } catch { }

				List<Row> body = new List<Row>();

				// Logo + tagline
				List<Row> logo = BuildLogo();
				int logoBodyIndex = body.Count;

				foreach ( Row r in logo )
					body.Add( r );

				body.Add( new Row() );
				body.Add( new Row().Add( "      ", Dim ).Add( ShardTagline, SteelDk ) );
				body.Add( new Row() );

				// Castle on the left, info panel on the right
				List<Row> art = BuildArt();
				List<Row> panel = BuildPanel( coreVersion, arguments );

				int artWidth = 0;
				foreach ( Row r in art )
					artWidth = Math.Max( artWidth, r.Length );

				int lines = Math.Max( art.Count, panel.Count + 2 );
				int artOffset = Math.Max( 0, ( lines - art.Count ) / 2 );
				int artBodyIndex = body.Count + artOffset;

				for ( int i = 0; i < lines; ++i )
				{
					Row line = new Row();
					int ai = i - artOffset;

					if ( ai >= 0 && ai < art.Count )
						line.Append( art[ai] );

					line.Pad( artWidth + 3 );

					if ( i < panel.Count )
						line.Append( panel[i] );
					else if ( i == panel.Count + 1 )
						line.Append( BuildSwatches() );

					body.Add( line );
				}

				int inner = 0;
				foreach ( Row r in body )
					inner = Math.Max( inner, r.Length );

				int consoleWidth = 120;
				try { consoleWidth = Console.WindowWidth; } catch { }

				bool boxed = consoleWidth >= inner + 7;

				// Assemble every line exactly as it is written, so the animator
				// knows where each piece of art sits.
				List<Row> output = new List<Row>();
				output.Add( new Row() );

				if ( boxed )
				{
					output.Add( new Row().Add( " ╭" + new string( '─', inner + 4 ) + "╮", Dim ) );
					output.Add( new Row().Add( " │" + new string( ' ', inner + 4 ) + "│", Dim ) );
				}

				int bodyStart = output.Count;
				int col = boxed ? 4 : 2;

				foreach ( Row r in body )
				{
					if ( boxed )
					{
						Row framed = new Row().Add( " │  ", Dim );
						framed.Append( r );
						framed.Pad( inner + 6 );
						framed.Add( "│", Dim );
						output.Add( framed );
					}
					else
					{
						output.Add( new Row().Add( "  ", Dim ).Append( r ) );
					}
				}

				if ( boxed )
				{
					output.Add( new Row().Add( " │" + new string( ' ', inner + 4 ) + "│", Dim ) );
					output.Add( new Row().Add( " ╰" + new string( '─', inner + 4 ) + "╯", Dim ) );
				}

				output.Add( new Row() );

				int widest = 0;

				foreach ( Row r in output )
				{
					WriteRow( r );
					widest = Math.Max( widest, r.Length );
				}

				m_Raw.Flush();

				// Start the animation only when nothing wrapped, so line positions are exact.
				if ( m_TrueColor && widest < consoleWidth && ( OperatingSystem.IsWindows() || TestMode ) )
				{
					List<string> text = new List<string>();
					foreach ( Row r in output )
					{
						StringBuilder sb = new StringBuilder();
						foreach ( KeyValuePair<string, Rgb> kvp in r.Segs )
							sb.Append( kvp.Key );
						text.Add( sb.ToString() );
					}

					TestLayout = new object[] { text, bodyStart + logoBodyIndex, col, bodyStart + artBodyIndex };
					BannerAnimator.Start( m_Raw, text, m_TitleArt, bodyStart + logoBodyIndex, col, m_CastleArt, bodyStart + artBodyIndex, col );
				}
			}
			catch
			{
				ResetColor();
			}
		}
	}

	/// <summary>
	/// Animates the banner after it has been printed: twinkling stars, a
	/// shooting star across the sky, and a light sweep with a sparkle on the
	/// crosses. Before every frame it checks that the banner is still on the
	/// screen exactly where it expects (by reading the console buffer), and
	/// stops for good if it is not, so it can never draw over log output.
	/// </summary>
	public static class BannerAnimator
	{
		[StructLayout( LayoutKind.Sequential )]
		private struct COORD { public short X, Y; public COORD( int x, int y ) { X = (short)x; Y = (short)y; } }

		[DllImport( "kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode )]
		private static extern bool ReadConsoleOutputCharacterW( IntPtr hConsoleOutput, [Out] char[] lpCharacter, uint nLength, COORD dwReadCoord, out uint lpNumberOfCharsRead );

		[DllImport( "kernel32.dll", SetLastError = true )]
		private static extern IntPtr GetStdHandle( int nStdHandle );

		private static readonly int[] BitX = { 0, 0, 0, 1, 1, 1, 0, 1 };
		private static readonly int[] BitY = { 0, 1, 2, 0, 1, 2, 3, 3 };

		// Star positions in castle-dot coordinates: x, y, size (0 dot, 1 plus, 2 big plus)
		private static readonly int[,] Stars =
		{
			{34,5,2},{41,15,0},{64,4,0},{71,13,1},{28,25,0},{77,31,0},{97,38,2},{5,33,0},{62,20,0},
			{38,36,1},{100,4,0},{4,5,0},{24,41,2},{99,49,0},{3,47,0},{72,24,1},{45,4,0},{58,30,0}
		};

		private class Layer
		{
			public string[] Text;
			public bool[,] Dots;  // [x, y]
			public int W, H;      // in dots
			public int Line, Col; // where it sits in the banner
			public char[,] LastChar;
			public ConsoleUI.Rgb[,] LastColor;

			public Layer( string[] text, int line, int col )
			{
				Text = text; Line = line; Col = col;
				int cols = 0;
				foreach ( string s in text ) cols = Math.Max( cols, s.Length );
				W = cols * 2; H = text.Length * 4;
				Dots = new bool[W, H];
				LastChar = new char[cols, text.Length];
				LastColor = new ConsoleUI.Rgb[cols, text.Length];

				for ( int r = 0; r < text.Length; ++r )
					for ( int c = 0; c < text[r].Length; ++c )
					{
						LastChar[c, r] = text[r][c];
						int ch = text[r][c];
						if ( ch < 0x2800 || ch > 0x28FF ) continue;
						for ( int b = 0; b < 8; ++b )
							if ( ( ( ch - 0x2800 ) & ( 1 << b ) ) != 0 )
								Dots[c * 2 + BitX[b], r * 4 + BitY[b]] = true;
					}
			}
		}

		private static TextWriter m_Raw;
		private static List<string> m_Lines;
		private static Layer m_Title, m_Castle;
		private static ConsoleUI.Rgb[] m_TitleRowColor;
		private static int m_Top = -1;
		private static IntPtr m_Handle;
		private static Random m_Rng = new Random();

		public static void Start( TextWriter raw, List<string> lines, string[] title, int titleLine, int titleCol, string[] castle, int castleLine, int castleCol )
		{
			try
			{
				m_Raw = raw;
				m_Lines = lines;
				m_Handle = GetStdHandle( -11 );
				m_Title = new Layer( title, titleLine, titleCol );
				m_Castle = new Layer( castle, castleLine, castleCol );

				m_TitleRowColor = new ConsoleUI.Rgb[title.Length];
				for ( int i = 0; i < title.Length; ++i )
					m_TitleRowColor[i] = ConsoleUI.TitleColor( i, title.Length );

				// The cursor sits on the line after the banner.
				m_Top = Console.CursorTop - lines.Count;

				Thread t = new Thread( Run );
				t.IsBackground = true;
				t.Name = "Banner Animation";
				t.Start();
			}
			catch
			{
			}
		}

		private static bool LineMatches( int bufferRow, int index )
		{
			if ( bufferRow < 0 )
				return false;

			string expect = m_Lines[index].TrimEnd();
			if ( expect.Length == 0 )
				return false;

			char[] buf = new char[expect.Length];
			uint read;

			if ( !ReadConsoleOutputCharacterW( m_Handle, buf, (uint)buf.Length, new COORD( 0, bufferRow ), out read ) )
				return false;

			return read == buf.Length && new string( buf ) == expect;
		}

		// Finds where the banner currently is. Output only ever pushes it up.
		private static bool Locate()
		{
			int anchor = m_Lines.Count - 2; // bottom border (or last body line)

			for ( int shift = 0; shift < 400; ++shift )
			{
				int top = m_Top - shift;

				if ( top + anchor < 0 )
					return false;

				if ( LineMatches( top + anchor, anchor ) && LineMatches( top + m_Castle.Line + m_Castle.Text.Length - 1, m_Castle.Line + m_Castle.Text.Length - 1 ) )
				{
					m_Top = top;
					return true;
				}
			}

			return false;
		}

		private static double nextMeteor = 2.5, meteorStart = -100, mx = 0, my = 0, mdx = 0, mdy = 0;

		private static bool m_Dirty;

		internal static List<KeyValuePair<int, string>> BuildFrame( double t )
		{
				bool force = m_Dirty;
				m_Dirty = false;

				List<KeyValuePair<int, string>> frame = new List<KeyValuePair<int, string>>();

				if ( t >= nextMeteor )
				{
					meteorStart = t;
					bool leftward = m_Rng.Next( 2 ) == 0;
					mx = leftward ? 60 + m_Rng.Next( 40 ) : 4 + m_Rng.Next( 40 );
					my = 1 + m_Rng.Next( 6 );
					double speed = 70 + m_Rng.Next( 25 );
					double ang = ( 18 + m_Rng.Next( 14 ) ) * Math.PI / 180.0;
					mdx = ( leftward ? -1 : 1 ) * Math.Cos( ang ) * speed;
					mdy = Math.Sin( ang ) * speed;
					nextMeteor = t + 6 + m_Rng.NextDouble() * 7;
				}



				try
				{
					// ---------------- castle sky
					bool[,] d = (bool[,])m_Castle.Dots.Clone();
					double[,] glow = new double[m_Castle.W, m_Castle.H];

					for ( int i = 0; i < Stars.GetLength( 0 ); ++i )
					{
						int sx = Stars[i, 0], sy = Stars[i, 1], size = Stars[i, 2];
						double b = 0.5 + 0.5 * Math.Sin( t * ( 1.3 + ( i * 0.37 ) % 2.2 ) + i * 1.7 );

						for ( int k = 1; k <= 2; ++k )
						{
							Set( d, m_Castle, sx + k, sy, false ); Set( d, m_Castle, sx - k, sy, false );
							Set( d, m_Castle, sx, sy + k, false ); Set( d, m_Castle, sx, sy - k, false );
						}

						Set( d, m_Castle, sx, sy, true );
						Glow( glow, m_Castle, sx, sy, 0.25 + 0.75 * b );

						int arms = size == 0 ? 0 : ( b > 0.8 ? size : ( b > 0.45 ? 1 : 0 ) );

						for ( int k = 1; k <= arms; ++k )
						{
							Set( d, m_Castle, sx + k, sy, true ); Set( d, m_Castle, sx - k, sy, true );
							Set( d, m_Castle, sx, sy + k, true ); Set( d, m_Castle, sx, sy - k, true );
							double g = ( 0.25 + 0.75 * b ) * ( k == 1 ? 0.9 : 0.6 );
							Glow( glow, m_Castle, sx + k, sy, g ); Glow( glow, m_Castle, sx - k, sy, g );
							Glow( glow, m_Castle, sx, sy + k, g ); Glow( glow, m_Castle, sx, sy - k, g );
						}
					}

					double age = t - meteorStart;

					if ( age >= 0 && age < 1.4 )
					{
						double hx = mx + mdx * age, hy = my + mdy * age;
						double len = Math.Sqrt( mdx * mdx + mdy * mdy );
						double fade = age > 1.0 ? ( 1.4 - age ) / 0.4 : 1.0;

						for ( int k = 0; k < 22; ++k )
						{
							int px = (int)Math.Round( hx - mdx / len * k );
							int py = (int)Math.Round( hy - mdy / len * k );

							if ( py > 40 || px < 0 || py < 0 || px >= m_Castle.W || m_Castle.Dots[px, py] )
								continue;

							if ( k > 9 && k % 2 == 1 )
								continue; // sparkly tail

							Set( d, m_Castle, px, py, true );
							Glow( glow, m_Castle, px, py, fade * ( 1.0 - k / 23.0 ) );
						}
					}

					Emit( frame, m_Castle, d, glow, delegate( int r ) { return r >= m_Castle.Text.Length - 4 ? ConsoleUI.InkDimColor : ConsoleUI.InkColor; }, force );

					// ---------------- crosses: light sweep + sparkle
					bool[,] td = (bool[,])m_Title.Dots.Clone();
					double[,] tg = new double[m_Title.W, m_Title.H];
					double cyc = t % 4.0;

					int[] crossX = { 0, m_Title.W - 17 };

					foreach ( int cx0 in crossX )
					{
						if ( cyc < 1.0 )
						{
							double band = -8 + cyc * 60; // diagonal position across the cross

							for ( int y = 0; y < m_Title.H; ++y )
								for ( int x = cx0; x < cx0 + 17 && x < m_Title.W; ++x )
								{
									double dist = Math.Abs( ( x - cx0 ) + y * 0.6 - band );
									if ( dist < 5 && m_Title.Dots[x, y] )
										Glow( tg, m_Title, x, y, 1.0 - dist / 5 );
								}
						}

						if ( cyc > 0.35 && cyc < 1.15 )
						{
							double p = ( cyc - 0.35 ) / 0.8;
							int r = (int)Math.Round( Math.Sin( p * Math.PI ) * 3 );
							int gx = cx0 + 14, gy = 3;

							for ( int k = 1; k <= r; ++k )
							{
								Spark( td, tg, gx + k, gy ); Spark( td, tg, gx - k, gy );
								Spark( td, tg, gx, gy + k ); Spark( td, tg, gx, gy - k );
							}

							if ( r >= 3 )
							{
								Spark( td, tg, gx + 1, gy + 1 ); Spark( td, tg, gx - 1, gy - 1 );
								Spark( td, tg, gx + 1, gy - 1 ); Spark( td, tg, gx - 1, gy + 1 );
							}

							if ( r >= 1 )
								Spark( td, tg, gx, gy );
						}
					}

					Emit( frame, m_Title, td, tg, delegate( int r ) { return m_TitleRowColor[r]; }, force );
				}
				catch
				{
					return null;
				}

				return frame;

		}

		/// <summary>Test hook: set up layers without touching the console.</summary>
		internal static void InitForTest( List<string> lines, string[] title, int titleLine, int titleCol, string[] castle, int castleLine, int castleCol )
		{
			m_Lines = lines;
			m_Title = new Layer( title, titleLine, titleCol );
			m_Castle = new Layer( castle, castleLine, castleCol );
			m_TitleRowColor = new ConsoleUI.Rgb[title.Length];
			for ( int i = 0; i < title.Length; ++i )
				m_TitleRowColor[i] = ConsoleUI.TitleColor( i, title.Length );
		}

		private static void Run()
		{
			DateTime start = DateTime.UtcNow;

			while ( true )
			{
				Thread.Sleep( 70 );
				double t = ( DateTime.UtcNow - start ).TotalSeconds;

				List<KeyValuePair<int, string>> frame = BuildFrame( t );

				if ( frame == null )
					return;

				if ( frame.Count == 0 )
					continue;

				// ---------------- draw (holding the console lock so logs never interleave)
				lock ( Console.Out )
				{
					try
					{
						if ( !Locate() )
							return;

						int left = Console.CursorLeft, top = Console.CursorTop;
						int winTop = Console.WindowTop, winH = Console.WindowHeight;

						// If the user scrolled away from the bottom, pause rather than yank the view back.
						if ( top < winTop || top >= winTop + winH )
						{
							m_Dirty = true; // redraw everything once the view is back
							continue;
						}

						ConsoleColor fg = Console.ForegroundColor;
						StringBuilder sb = new StringBuilder();

						foreach ( KeyValuePair<int, string> kv in frame )
						{
							// key packs line index and column; value is the colored text
							int line = kv.Key >> 12, col = kv.Key & 0xFFF;
							int row = m_Top + line;

							// only touch cells that are on screen right now
							if ( row < winTop || row >= winTop + winH )
								continue;

							sb.AppendFormat( "\x1b[{0};{1}H{2}", row - winTop + 1, col + 1, kv.Value );
						}

						if ( sb.Length > 0 )
						{
							// One atomic write: begin synchronized update, hide + save the cursor,
							// draw the changed cells, then restore the cursor and show it again.
							m_Raw.Write( "\x1b[?2026h\x1b[?25l\x1b7" + sb.ToString() + "\x1b[0m\x1b8\x1b[?25h\x1b[?2026l" );
							m_Raw.Flush();
						}

						if ( Console.CursorLeft != left || Console.CursorTop != top )
							Console.SetCursorPosition( left, top );

						Console.ForegroundColor = fg;
					}
					catch
					{
						return;
					}
				}
			}
		}

		private delegate ConsoleUI.Rgb BaseColor( int row );

		private static void Set( bool[,] d, Layer l, int x, int y, bool on )
		{
			if ( x >= 0 && y >= 0 && x < l.W && y < l.H )
				d[x, y] = on;
		}

		private static void Glow( double[,] g, Layer l, int x, int y, double v )
		{
			if ( x >= 0 && y >= 0 && x < l.W && y < l.H && v > g[x, y] )
				g[x, y] = v;
		}

		private static void Spark( bool[,] d, double[,] g, int x, int y )
		{
			if ( x >= 0 && y >= 0 && x < d.GetLength( 0 ) && y < d.GetLength( 1 ) )
			{
				d[x, y] = true;
				g[x, y] = 1.0;
			}
		}

		private static void Emit( List<KeyValuePair<int, string>> frame, Layer l, bool[,] d, double[,] glow, BaseColor baseColor, bool force )
		{
			int rows = l.Text.Length, cols = l.W / 2;

			for ( int r = 0; r < rows; ++r )
				for ( int c = 0; c < cols; ++c )
				{
					int bits = 0;
					double g = -1;

					for ( int b = 0; b < 8; ++b )
					{
						int x = c * 2 + BitX[b], y = r * 4 + BitY[b];
						if ( d[x, y] ) bits |= 1 << b;
						if ( glow[x, y] > 0 && glow[x, y] > g ) g = glow[x, y];
					}

					char ch = bits == 0 ? ' ' : (char)( 0x2800 + bits );
					ConsoleUI.Rgb baseC = baseColor( r );
					ConsoleUI.Rgb color = baseC;

					if ( g >= 0 )
					{
						double q = Math.Round( g * 6 ) / 6.0; // quantize to cut redraws
						ConsoleUI.Rgb dim = new ConsoleUI.Rgb( 70, 70, 70 );
						color = q <= 0.5 ? ConsoleUI.Rgb.Lerp( dim, baseC, q * 2 ) : ConsoleUI.Rgb.Lerp( baseC, new ConsoleUI.Rgb( 255, 255, 255 ), ( q - 0.5 ) * 2 );
					}

					if ( !force && ch == l.LastChar[c, r] && Same( color, l.LastColor[c, r] ) )
						continue;

					l.LastChar[c, r] = ch;
					l.LastColor[c, r] = color;

					frame.Add( new KeyValuePair<int, string>( ( ( l.Line + r ) << 12 ) | ( l.Col + c ),
						String.Format( "\x1b[38;2;{0};{1};{2}m{3}", color.R, color.G, color.B, ch ) ) );
				}
		}

		private static bool Same( ConsoleUI.Rgb a, ConsoleUI.Rgb b )
		{
			return a.R == b.R && a.G == b.G && a.B == b.B;
		}
	}

	/// <summary>
	/// Wraps the real console stream. Adds a dim timestamp at the start of each
	/// line, colors "Prefix:" tags, and highlights done / failed / warning words.
	/// Only lines printed in the default color are recolored, so anything a
	/// script already colored (red errors etc.) is left alone.
	/// </summary>
	public class ConsoleColorizer : TextWriter
	{
		private TextWriter m_Inner;
		private bool m_LineStart = true;
		private StringBuilder m_Word = new StringBuilder();
		private ConsoleColor m_Default;

		public ConsoleColorizer( TextWriter inner )
		{
			m_Inner = inner;

			try { m_Default = Console.ForegroundColor; }
			catch { m_Default = ConsoleColor.Gray; }
		}

		public override Encoding Encoding { get { return m_Inner.Encoding; } }

		public override void Write( char value ) { Process( value.ToString() ); }

		public override void Write( string value )
		{
			if ( value != null )
				Process( value );
		}

		public override void Write( char[] buffer, int index, int count )
		{
			if ( buffer != null )
				Process( new string( buffer, index, count ) );
		}

		public override void WriteLine() { Process( Environment.NewLine ); }

		public override void WriteLine( string value ) { Process( ( value ?? "" ) + Environment.NewLine ); }

		public override void Flush()
		{
			FlushWord();
			m_Inner.Flush();
		}

		private bool IsDefaultColor
		{
			get
			{
				try { return Console.ForegroundColor == m_Default; }
				catch { return false; }
			}
		}

		private void Colored( string text, ConsoleColor color )
		{
			ConsoleColor old;

			try { old = Console.ForegroundColor; }
			catch { m_Inner.Write( text ); return; }

			try
			{
				m_Inner.Flush();
				Console.ForegroundColor = color;
				m_Inner.Write( text );
				m_Inner.Flush();
			}
			finally
			{
				try { Console.ForegroundColor = old; } catch { }
			}
		}

		private void Process( string s )
		{
			int i = 0;

			while ( i < s.Length )
			{
				char c = s[i];

				if ( m_LineStart && c != '\r' && c != '\n' )
				{
					m_LineStart = false;
					Colored( DateTime.Now.ToString( "HH:mm:ss" ) + " │ ", ConsoleColor.DarkGray );

					int prefix = MatchPrefix( s, i );

					if ( prefix > 0 )
					{
						string tag = s.Substring( i, prefix );

						if ( IsDefaultColor )
							Colored( tag, TagColor( tag ) );
						else
							m_Inner.Write( tag );

						i += prefix;
						continue;
					}
				}

				if ( c == '\n' )
				{
					FlushWord();
					m_Inner.Write( c );
					m_LineStart = true;
				}
				else if ( Char.IsLetter( c ) )
				{
					m_Word.Append( c );
				}
				else
				{
					FlushWord();
					m_Inner.Write( c );
				}

				++i;
			}

			FlushWord();
		}

		private static ConsoleColor TagColor( string tag )
		{
			string t = tag.TrimEnd( ':' ).ToLowerInvariant();

			if ( t == "warning" || t == "warn" )
				return ConsoleColor.Yellow;

			if ( t == "error" || t == "crash" || t == "exception" )
				return ConsoleColor.Red;

			return ConsoleColor.White;
		}

		private static int MatchPrefix( string s, int start )
		{
			if ( start >= s.Length || !Char.IsLetter( s[start] ) )
				return 0;

			int spaces = 0;

			for ( int i = start; i < s.Length && i - start <= 24; ++i )
			{
				char c = s[i];

				if ( c == ':' )
				{
					bool endsOk = ( i + 1 >= s.Length ) || s[i + 1] == ' ' || s[i + 1] == '\r' || s[i + 1] == '\n';

					if ( endsOk && s[i - 1] != ' ' )
						return i - start + 1;

					return 0;
				}

				if ( c == ' ' )
				{
					if ( ++spaces > 2 )
						return 0;
				}
				else if ( !Char.IsLetterOrDigit( c ) && c != '-' && c != '_' && c != '.' )
				{
					return 0;
				}
			}

			return 0;
		}

		private void FlushWord()
		{
			if ( m_Word.Length == 0 )
				return;

			string word = m_Word.ToString();
			m_Word.Length = 0;

			ConsoleColor? color = null;

			switch ( word.ToLowerInvariant() )
			{
				case "done":
				case "ok":
				case "success":
				case "loaded":
					color = ConsoleColor.Green; break;
				case "failed":
				case "fail":
				case "error":
				case "exception":
				case "crash":
					color = ConsoleColor.Red; break;
				case "warning":
				case "warn":
					color = ConsoleColor.Yellow; break;
			}

			if ( color.HasValue && IsDefaultColor )
				Colored( word, color.Value );
			else
				m_Inner.Write( word );
		}
	}
}
