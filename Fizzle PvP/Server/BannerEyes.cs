/***************************************************************************
 *                               BannerEyes.cs
 *
 *   ASCII-art portrait for the startup banner: red eyes under black bangs.
 *   Drawn from a small embedded ink map (run-length encoded), so the eyes
 *   can blink and the hair can sway in the wind. Each character cell is
 *   picked by matching its ink against a set of glyph shapes.
 *
 ***************************************************************************/

using System;
using System.Collections.Generic;

namespace Server
{
	internal static class BannerEyes
	{
		public const int Cols = 58, Rows = 14;

		// Each character cell is 6x12 samples (about square samples, since
		// console cells are twice as tall as they are wide).
		private const int SX = 6, SY = 12, GW = Cols * SX, GH = Rows * SY;

		private const byte White = 0, Ink = 1, Red = 2, Glint = 3, Pupil = 4;

		private class Eye
		{
			public int X0, X1;         // columns with an opening (samples)
			public int[] Top, U, L;    // lash band top, opening top, opening bottom (index x - X0)
			public double Cx, Cy, R;   // iris circle
		}

		private static byte[,] m_Src;      // [x, y]
		private static bool[,] m_Still;    // eye area: never sways
		private static Eye[] m_Eyes;
		private static Glyph[] m_Glyphs;

		// ---------------------------------------------------------------- setup

		public static bool Init()
		{
			if ( m_Src != null )
				return true;

			try
			{
				byte[,] src = Decode();
				m_Src = src;
				m_Still = new bool[GW, GH];

				// Eye outlines, measured from the drawing (in samples): iris circle,
				// then (x, y) points along the opening's top and the lower lid.
				m_Eyes = new Eye[]
				{
					MakeEye( 78, 96, 22,
						new int[] { 30,93, 40,91, 50,91, 56,90, 62,87, 77,84, 90,87, 100,93, 110,101, 120,108, 128,112 },
						new int[] { 30,93, 35,100, 45,108, 55,113, 62,117, 77,122, 90,120, 105,118, 118,115, 128,112 } ),
					MakeEye( 273, 95, 19,
						new int[] { 232,103, 240,93, 250,86, 262,81, 273,82, 285,90, 295,92, 305,91, 316,94, 320,96 },
						new int[] { 232,103, 242,112, 252,115, 265,118, 280,118, 288,116, 295,112, 305,106, 316,99, 320,96 } ),
				};
				m_Glyphs = BuildGlyphs();
				return true;
			}
			catch
			{
				m_Src = null;
				return false;
			}
		}

		private static byte[,] Decode()
		{
			byte[,] g = new byte[GW, GH];
			int pos = 0, i = 0;

			while ( i < Data.Length )
			{
				byte cls = (byte)( Data[i++] - 'a' );
				int n = 0;

				while ( i < Data.Length && Data[i] >= '0' && Data[i] <= '9' )
					n = n * 10 + ( Data[i++] - '0' );

				if ( n == 0 )
					n = 1;

				for ( int k = 0; k < n && pos < GW * GH; ++k, ++pos )
					g[pos % GW, pos / GW] = cls;
			}

			return g;
		}

		private static int[] Trace( int x0, int x1, int[] pts )
		{
			int[] ys = new int[x1 - x0 + 1];

			for ( int x = x0; x <= x1; ++x )
			{
				int k = 0;
				while ( k + 3 < pts.Length && pts[k + 2] < x ) k += 2;

				int ax = pts[k], ay = pts[k + 1], bx = pts[Math.Min( k + 2, pts.Length - 2 )], by = pts[Math.Min( k + 3, pts.Length - 1 )];
				ys[x - x0] = bx == ax ? ay : (int)Math.Round( ay + ( by - ay ) * (double)( x - ax ) / ( bx - ax ) );
			}

			return ys;
		}

		private static Eye MakeEye( double cx, double cy, double r, int[] upper, int[] lower )
		{
			Eye e = new Eye();
			e.Cx = cx; e.Cy = cy; e.R = r;
			e.X0 = upper[0];
			e.X1 = upper[upper.Length - 2];
			e.U = Trace( e.X0, e.X1, upper );
			e.L = Trace( e.X0, e.X1, lower );
			e.Top = new int[e.U.Length];

			int zTop = int.MaxValue, zBot = 0;

			for ( int i = 0; i < e.U.Length; ++i )
			{
				e.L[i] = Math.Max( e.L[i], e.U[i] );

				// the lash band: ink running up from the opening, at most 12 deep
				int x = e.X0 + i, t = e.U[i];
				while ( t > 0 && e.U[i] - t < 12 && m_Src[x, t - 1] == Ink ) --t;
				e.Top[i] = t;

				zTop = Math.Min( zTop, t );
				zBot = Math.Max( zBot, e.L[i] );

				// inside the opening and the iris circle: black is pupil, white is glint
				for ( int y = e.U[i]; y <= e.L[i] && y < GH; ++y )
				{
					double dx = x - cx, dy = y - cy;

					if ( dx * dx + dy * dy > ( r + 1.5 ) * ( r + 1.5 ) )
						continue;

					if ( m_Src[x, y] == Ink ) m_Src[x, y] = Pupil;
					else if ( m_Src[x, y] == White && dx * dx + dy * dy < r * r * 0.5 ) m_Src[x, y] = Glint;
				}
			}

			// The eye, its lashes and the lower lid never sway with the hair.
			for ( int y = Math.Max( 0, zTop - 6 ); y < Math.Min( GH, zBot + 5 ); ++y )
				for ( int x = Math.Max( 0, e.X0 - 6 ); x <= Math.Min( GW - 1, e.X1 + 6 ); ++x )
					m_Still[x, y] = true;

			return e;
		}
		// --------------------------------------------------------------- glyphs

		private class Glyph
		{
			public char Ch;
			public double[] Z = new double[12];   // 3 x 4 zones, row-major
		}

		private static Glyph[] BuildGlyphs()
		{
			// '#' = ink, '+' = half ink, '.' = empty; 3 columns x 4 rows.
			string[] defs =
			{
				" ", "... ... ... ...",
				".", "... ... ... .#.",
				",", "... ... .+. +#.",
				"_", "... ... ... ###",
				"-", "... +++ +++ ...",
				"=", "... ### ### ...",
				"'", ".#. .+. ... ...",
				"`", "#+. ... ... ...",
				"\"", "#.# +.+ ... ...",
				"^", ".#. #.# ... ...",
				"~", "... +.. #+# ..+",
				"|", ".#. .#. .#. .#.",
				":", "... .#. ... .#.",
				";", "... .#. ... .#+",
				"!", ".#. .#. .+. .#.",
				"/", "..# .+# .#+ #..",
				"\\", "#.. #+. +#. ..#",
				"(", ".#. #.. #.. .#.",
				")", ".#. ..# ..# .#.",
				"<", "... .## #.. .##",
				">", "... ##. ..# ##.",
				"v", "... #.# #.# .#.",
				"o", "... .#. #.# .#.",
				"+", "... .#. ### .#.",
				"T", "### .#. .#. .#.",
				"7", "### ..# .#. .#.",
				"L", "#.. #.. #.. ###",
				"J", "..# ..# ..# ##.",
				"[", "##. #.. #.. ##.",
				"]", ".## ..# ..# .##",
				"d", "..# .## #.# .##",
				"b", "#.. ##. #.# ##.",
				"q", "... .## #.# .##",
				"p", "... ##. #.# ##.",
				"n", "... ##. #.# #.#",
				"u", "... #.# #.# .##",
				"V", "#.# #.# #.# .#.",
				"Y", "#.# .#. .#. .#.",
				"A", ".#. #.# ### #.#",
				"M", "#.# ### #+# #.#",
				"W", "#.# #+# ### #.#",
				"%", "#.+ .+# #+. +.#",
				"#", "+#+ ### ### +#+",
				"@", "### ### ### ###",
			};

			Glyph[] glyphs = new Glyph[defs.Length / 2];

			for ( int i = 0; i < glyphs.Length; ++i )
			{
				Glyph g = new Glyph();
				g.Ch = defs[i * 2][0];
				string p = defs[i * 2 + 1].Replace( " ", "" );

				for ( int z = 0; z < 12; ++z )
					g.Z[z] = p[z] == '#' ? 1.0 : ( p[z] == '+' ? 0.5 : 0.0 );

				glyphs[i] = g;
			}

			return glyphs;
		}

		private static char Match( double[] z )
		{
			char best = ' ';
			double bestErr = double.MaxValue;

			foreach ( Glyph g in m_Glyphs )
			{
				double err = 0;

				for ( int i = 0; i < 12; ++i )
				{
					double d = z[i] - g.Z[i];
					err += d * d;
				}

				if ( err < bestErr - 1e-9 )
				{
					bestErr = err;
					best = g.Ch;
				}
			}

			return best;
		}

		// --------------------------------------------------------------- render

		/// <summary>Blink amount (0 open .. 1 shut) for a blink that started `age` seconds ago.</summary>
		public static double BlinkCurve( double age )
		{
			if ( age < 0 || age >= 0.40 ) return 0;
			if ( age < 0.12 ) return age / 0.12;
			if ( age < 0.18 ) return 1;
			return 1 - ( age - 0.18 ) / 0.22;
		}

		/// <summary>
		/// Renders one frame. chars[col, row] gets the character, colors[col, row]
		/// the color as 0xRRGGBB. wind scales the hair sway (0 = still).
		/// </summary>
		public static void Render( double t, double blink, double wind, char[,] chars, int[,] colors )
		{
			byte[,] buf = new byte[GW, GH];

			// ---- hair: sways sideways, more toward the tips (bottom)
			double gust = wind * ( 2.4 + 1.6 * Math.Sin( t * 0.55 ) + 0.6 * Math.Sin( t * 1.7 + 1.0 ) );

			for ( int y = 0; y < GH; ++y )
			{
				double w = Math.Pow( (double)y / GH, 1.2 );

				for ( int x = 0; x < GW; ++x )
				{
					if ( m_Still[x, y] )
					{
						buf[x, y] = m_Src[x, y];
						continue;
					}

					double dx = gust * w * Math.Sin( t * 2.1 - y * 0.045 + x * 0.018 );
					int sx = (int)Math.Round( x - dx );

					buf[x, y] = ( sx >= 0 && sx < GW && !m_Still[sx, y] && m_Src[sx, y] == Ink ) ? Ink : White;
				}
			}

			// ---- blink: the upper lash line slides down over the eye
			if ( blink > 0 )
			{
				foreach ( Eye e in m_Eyes )
				{
					for ( int i = 0; i < e.U.Length; ++i )
					{
						int x = e.X0 + i;
						int s = (int)Math.Round( blink * ( e.L[i] - e.U[i] ) );

						if ( s <= 0 )
							continue;

						for ( int y = e.Top[i]; y < e.U[i] + s && y < GH; ++y )
							buf[x, y] = y < e.Top[i] + s ? White : m_Src[x, y - s];

						// keep the moving lid line bold even where the lashes are thin
						for ( int y = Math.Max( 0, e.U[i] + s - 4 ); y < e.U[i] + s && y < GH; ++y )
							buf[x, y] = Ink;
					}
				}
			}

			// ---- cells
			double pulse = 0.5 + 0.5 * Math.Sin( t * 2.4 );
			double[] zInk = new double[12], zRed = new double[12];

			for ( int r = 0; r < Rows; ++r )
				for ( int c = 0; c < Cols; ++c )
				{
					Array.Clear( zInk, 0, 12 );
					Array.Clear( zRed, 0, 12 );
					int nInk = 0, nRed = 0, nPupil = 0, nGlint = 0, nStill = 0;

					for ( int sy = 0; sy < SY; ++sy )
						for ( int sx = 0; sx < SX; ++sx )
						{
							int x = c * SX + sx, y = r * SY + sy;
							int z = ( sy / 3 ) * 3 + sx / 2;
							byte k = buf[x, y];

							if ( m_Still[x, y] ) ++nStill;

							switch ( k )
							{
								case Ink: zInk[z] += 1 / 6.0; ++nInk; break;
								case Red: zRed[z] += 1 / 6.0; ++nRed; break;
								case Pupil: zRed[z] += 1 / 6.0; ++nPupil; break;
								case Glint: ++nGlint; break;
							}
						}

					int total = SX * SY;
					char ch;
					int color;

					if ( nRed + nPupil + nGlint > total / 5 )
					{
						// Iris: red ring, dark pupil, white glint.
						if ( nGlint >= 10 && nGlint >= nRed )
						{
							ch = nGlint > 24 ? 'O' : 'o';
							color = 0xFFFFFF;
						}
						else
						{
							// solid red disc, darker toward the pupil; glows softly
							ch = Match( zRed );

							double dark = (double)nPupil / Math.Max( 1, nRed + nPupil );
							color = ( Clamp( 200 + 55 * pulse - 110 * dark ) << 16 ) | ( Clamp( 24 + 22 * pulse - 24 * dark ) << 8 ) | Clamp( 36 + 10 * pulse - 26 * dark );
						}
					}
					else
					{
						ch = Match( zInk );

						if ( nStill > total / 2 )
						{
							color = 0xF2F2F2; // eye lines and lashes
						}
						else
						{
							// hair: kept darker than the eyes so they stand out;
							// grey at the crown fading to slate at the tips
							double f = (double)r / ( Rows - 1 );
							int v = (int)( 150 - 62 * f );
							color = ( v << 16 ) | ( v << 8 ) | Clamp( v + 16 );
						}
					}

					chars[c, r] = ch;
					colors[c, r] = color;
				}
		}

		private static int Clamp( double v )
		{
			return v < 0 ? 0 : ( v > 255 ? 255 : (int)v );
		}

		/// <summary>Plain text of a frame, one string per row (for the first print).</summary>
		public static string[] Text( char[,] chars )
		{
			string[] rows = new string[Rows];

			for ( int r = 0; r < Rows; ++r )
			{
				char[] line = new char[Cols];
				for ( int c = 0; c < Cols; ++c ) line[c] = chars[c, r];
				rows[r] = new string( line );
			}

			return rows;
		}

		// ----------------------------------------------------------------- data
		// 348 x 168 samples, row-major, run-length encoded:
		// a = skin, b = ink, c = red; a letter followed by its run length.

		private const string Data =
			"a5b8ab28a6b26a2b13a2b19a5b5a3b8a3b60a2b10a7b48a6ba9ba2b2aba4b8a6ba49b8ab28a6b27a2b12a2b20a4b6a2b" +
			"9a2b61a2b10a8b48a5ba10bab2a2ba4b8a5b2a47b9ab28a5b27a2b13a2b19a5b6a2b8a3b61a2b10a8b48a6ba12b2ab2a" +
			"3b8a6ba46b9ab28a6b26a2b13a3b19a5b5a3b8a3b61a2b10a8b48a6ba10bab2a2b2a2b9a6ba44b9ab29a5b27a2b13a2b" +
			"19a5b6a2b9a3b61a2b10a8b49a6ba10bab2a2ba3b8a7ba42b9a2b28a5b27a2b13a3b18a6b6a2b8a4b61a2b10a9b48a6b" +
			"a13ba2b2a2b9a7ba41b8a2b29a5b27ab14a3b18a6b6a2b8a3b62a2b10a9b48a20b2a2b2a2b8a8ba40b7a2b29a5b27a2b" +
			"13a3b18a6b7ab8a4b62a2b10a9b49a6ba13ba3ba2b9a8ba39b6a3b29a4b28ab14a3b18a6b6a2b8a4b62a2b10a10b48a2" +
			"0b2a3ba2b8a9ba38b5a3b29a4b28a2b13a4b17a7b6a2b8a4b62a2b10a10b49a20b2a2ba2b9a8b2a37b4a3b30a4b28ab1" +
			"4a4b17a6b7ab8a4b63a2b10a10b49a21ba3ba2b8a9b2a36b3a4b29a4b28a2b13a4b17a7b7ab8a4b63a2b10a11b49a21b" +
			"a2b2ab9a9b2a35b2a4b30a3b29ab13a5b16a8b7ab8a4b63a3b9a11b49a22ba2b2ab8a9b3a34ba4b30a4b28a2b13a5b16" +
			"a8b15a5b63a3b9a11b50a22ba2ba2b8a9b3a38b30a3b29ab13a6b15a8b7ab8a4b64a3b9a12b49a22ba2b2ab9a9b3a36b" +
			"30a3b29a2b12a7b14a9b16a4b64a3b9a12b50a22ba2b2ab8a9b4a34b31a2b29a2b13a6b15a9b15a5b65a2b9a13b49a23" +
			"ba2ba2b8a9b4a33b30a3b29a2b12a7b14a10b15a5b65a2b9a13b50a23ba2bab8a9b5a31b31a2b29a2b12a8b13a10b16a" +
			"4b66a2b10a12b47ab2a24bab2ab8a9b5a29b31a2b30a2b12a8b13a10b16a4b66a2b10a13b50a24bab11a9b5a28b31a2b" +
			"29a2b12a9b12a11b15a5b66a2b10a13b47ab2a27bab8a9b7a25b31a2b30a2b12a9b11a12b15a4b67a2b10a13b51a26b2" +
			"ab8a9b7a24b31ab30a2b12a9b12a11b16a4b67a2b10a14b47ab2a27b11a8b8a23b30ab31a2b11a10b11a12b16a4b67a2" +
			"b10a14b48ab2a27b10a9b8a22b30ab30a2b12a10b10a13b15a5b67a2b10a15b47ab2a27b11a8b10a20b29ab30a3b11a1" +
			"1b10a13b15a4b68a2b10a15b47a2b2a27b11a8b10a19b60a2b11a12b9a14b15a4b68a2b10a15b48ab2a27b11a8b11a18" +
			"b59a3b11a11b10a14b15a4b45ab22a2b11a15b47a2ba28b11a8b11a17b59a2b11a12b9a14b15a4b46ab22a2b11a15b48" +
			"ab2a28b11a8b11a16b27ab30a3b10a13b9a14b15a4b46ab22a2b11a16b47a2ba29b10a8b13a14b57a3b11a13b9a14b15" +
			"a4b46ab22a2b11a16b48ab2a29b10a8b13a13b57a3b10a14b8a15b15a4b46ab22a2b11a17b47a2ba30b10a8b13a12b56" +
			"a3b10a14b9a15b15a3b47ab22a2b11a17b48ab2a30b10a7b14a11b56a3b10a14b8a15b15a4b47a2b22ab12a16b48a2ba" +
			"30b10a8b15a9b55a3b10a15b8a15b15a4b6ab40a2b22ab12a17b6ab34ab6aba31b10a7b16a8b54a4b9a16b8a15b15a4b" +
			"6ab40a2b22ab12a17b6ab35ab5a2ba31b10a7b16a7b53a4b9a17b7a16b15a3b6a2b8ab24ab5a3b22a2b11a18b6ab34a2" +
			"b5aba32b9a8b16a6b52a5b9a17b4ab2a16b15a3b6a2b8ab24ab5a3b22a2b11a18b6ab34a3b4a2ba32b9a7b18a4b52a4b" +
			"9a17b5ab2a16b15a3b5a3b8ab24ab5a3b22a2b11a19b6ab34a3b4aba32b10a7b18a3b51a5b8a18b5ab2a15b16a3b5a3b" +
			"8ab24ab5a4b21a2b12a18b6a2b34a3b3a11b3a21b10a6b19a2b50a5b8a19b5aba16b16a3b5a3b8ab24ab5a4b21a2b12a" +
			"19b5a2b34a4b3aba3b4a2b7a7b5a5b9a7b19ab49a5b8a20b4a2ba16b16a3b4a4b8ab23a2b5a4b21a2b12a19b6a2b34a4" +
			"b32a6b9a7b67a5b8a21b4ab2a16b16a2b5a5b31a2b5a4b22a2b12a19b5a3b34a2b8ab24a7b9a7b66a4b9a21b4ab2a16b" +
			"16a2b5a5b31a2b5a5b21a2b5ab6a20b5a3b63a2b6a5b9a6b65ab13a20b4a2ba17b16a2b4a6b31a2b5a5b21a2b12a20b5" +
			"a4b58a2b5a10b10a6b63a3b13a2b5a12b4a2ba17b16a2b4a6b8ab22a2b5a5b21a2b6ab5a21b5a4b64a11b10a5b83ab7a" +
			"7b4a2ba17b16a2b4a6b8ab22a3b4a5b21a2b6ab6a20b5a5b53a4ba17b10a5b61a3b26a2b2a3b3a3ba17b13ab2a2b4a6b" +
			"8ab22a3b4a6b20a3b5a2b5a21b5a5b43a3b3a26b9a6b58a4b37a3ba16b14ab2a2b4a6b8ab21a4b4a6b21a2b5a2b5a21b" +
			"5a6b39aba33b10a5b57a5b38a2ba16b14ab2a2b3a7b8ab21a4b4a6b21a2b5a3b5a21b5a6b34a2b2a36b10a5b55a7b18a" +
			"b22a15b14a2b2ab3a7b8a2b20a4b5a5b21a3b5a2b5a22b4a3b9ab20a4b2a41b11a5b44ab8a7b46a11b14a2b2ab3a7b9a" +
			"b20a4b5a6b20a3b5a3b4a22b35a2b3a45b11a4b44ab7a8b7a4b5ab32a8b14a3bab3a8b8ab20a4b5a6b20a3b5a3b5a21b" +
			"33a53b11a4b42ab7a8b6a9b3a2b33a6b13a5b3a8b8ab20a5b4a6b21a3b4a4b4a22b10ab18a57b11a4b40a2b7a7b7a17b" +
			"31aba4b11a6b3a8b8a2b19a5b4a6b21a3b4a4b5a19b18a3b6a61b12a3b39a2b7a7b7a21b3ab26ab2a3b9a6b3a8b8a2b1" +
			"9a5b4a7b20a3b5a4b4a15bab18abab2a68b11a4b37a2b7a8b6a24b3a2b4ab23a2b8a6b3a8b9ab19a5b4a7b20a3b5a4b5" +
			"a13b13abab6aba71b11a3b36a3b6a8b6a27b6ab2a2b21a2b7a6b3a8b9a2b18a5b4a7b21a3b4a5b4a13bababa2bab5ab5" +
			"aba74b11a3b34a4b5a8b6a32b3a2b2a3b17ab2a2b5a7b2a9b8a2b19a5b3a8b20a3b4a6b4a13babab2ab3ab4a81b11a3b" +
			"32a4b5a8b6a33b2a2ba2ba4b2ab14aba2b4a7b2a9b8a2b19a5b3a8b16ab3a3b5a5b4a12ba7ba3b2a84b11a2b31a5b4a9" +
			"b5a34ba13bab3ab3ab5a5b4a6b2a9b9a2b18a5b4a7b16ab3a4b4a6b4a10ba13ba84b12a2b29a5b4a9b5a35ba9ba4b2ab" +
			"2a2b3a2baba5b2a7b2a9b9a2b18a5b4a8b15ab4a3b4a7b3a9ba100b12a2b27a6b3a9b5a36ba19ba3ba3baba5b2a6b2a9" +
			"b9a3b17a6b3a8b16ab3a4b4a6b4a7ba102b12ab26a6b3a10b5a67ba12b2a10b8a3b17a6b3a8b16ab4a3b4a7b3a111b12" +
			"ab24a7b2a10b5a82ba10b8a4b16a6b3a9b15ab4a4b4a7b3a111b12ab22a7b3a9b5a83ba10b9a4b16a6b2a9b16ab3a4b4" +
			"a8b2a112b11ab21a8b2a9b5a95b9a5b15a6b2a9b16ab3a5b3a8b3a112b11ab18a9b2a10b4a97b8a5b15a6b3a9b15a2b3" +
			"a4b4a8b3a112b28a9b2a10b4a98b9a6b14a6b2a9b15a3b2a5b3a9b2a113b26a9ba11b4a100b8a7b13a6b2a10b15a2b3a" +
			"5b3a9b2a113b18ab4a10ba11b3a104b6a8b12a7ba10b15a3b2a5b3a11ba58b20a35b16ab4a10ba12b2a107b5a9b11a6b" +
			"2a10b14a3b3a5b3a11ba77b8a27b14a2b3a11ba12b2a4b25ab10a70b3a10b10a6b2a10b15a3b2a6b2a97b4a24b11a2b4" +
			"a10ba13b13a32b4a66ba12b9a6ba11b14a4b2a5b3a70b13a18ba23b9ab4a11ba8b9a9ba13b5a20b3a76b8a5b2a13b12a" +
			"3b2a6b2a59b9a9b16a33b10a27b2a11b29a15b2a76b5a6ba16b9a4b2a6b2a52b5a6b2a13b17a31b7a29ba3b17a13ba8b" +
			"5a12b2a75b4a6ba20b5a4ba7b2a47b4a10b3a7b26a29b6a28b29a6b3a11b4a11b2a75b2a5ba24ba5ba52b3a8b2a3b3a4" +
			"ba2b31a6ba19b5a25b2a4b29a4b8a9b3a11ba161b3a8b3a3b5a2b2ab36ab2a21b4a23b2a2b2ab33ab4a5b4a7b2a11ba1" +
			"57b3a6b5a3b50a23b3a25b3ab42a7b2a7b2a10ba153b2a6b61a7b2a15b2a16ba9b52a3b3a5b2a10ba149b2a6b59a9b2a" +
			"18ba17b3a7b55a2b2a5b2a9ba146b2a5b65a3b4a39b70a4b2a152b2a4b74a21ba6ba11b73a4ba9ba139ba4b79a6b3a9b" +
			"a7b86a3ba9ba136ba4b88a11ba9b86a3ba8ba134ba4b42a3b44a11ba6b47a3b40a3ba8ba132ba3b44a5b48a5ba3b95a3" +
			"ba137ba4b46a6b4ab39a7ba6b44a5b44a3ba135ba3b34c8b6a8ba3b36a9b2a8b39a7b13ab32a136ba3b35c11b3a10b35" +
			"a12b2a10b35a9b5c6a5b31a138b25ab10c12b2a14b28a15b2a13b23a4b2a12b5c6a6b32a135b20a2b3a3b9c12b3a17b2" +
			"2a17b2a16b15a22b5c7a8b31a132b19c3a3ba4b10c10b4a21b14a21b2a21b10a22b4c9a7b11c3b18a130b18c6ab3a2b1" +
			"0c10b5a22b9a25b3a17ba2b11a21b2c13ab15c2b20a128b18c8b15c10b5a21b11a24b3a19b12a21b2c13b16c4b9a2b9a" +
			"125b8ab4ab5c8b15c12b3a20b12a24b3a20b12a20b2c13b16c8b5a4b8a123b8ab3a3b4c9b15c12b3a20b10a26b3a22b9" +
			"aba20bc14b14c11b3a5b3aba124b8ab2a6b2c11b13c14b2a19b10a27b4a22b9aba19bc14b14c12b2a6b3aba122b8a10b" +
			"c13b11c15b2a18b10a28b4a23b9aba18bc15b12c14ba7b3a122b8a11bc14b9c16ba19b9a29b4a24b9aba18bc16b8c16b" +
			"a9b2a123b5a12bc15b6c17aba18b9a30b4a25b9aba17bc18b4c17aba10b2a121b5a14bc3b2c32aba17b9a31b5a24b10a" +
			"ba17b2c37b2a10b3a120b4a15b6c30ba19b10a31bab3a25b10aba16b3c35ab2a11b3a119b4a16b4c30b2a18b9a33bab3" +
			"a26b10a18b3c27b2c4a2ba13b2a119b3a17b3c29b3a18b10a33ba2b2a27b10a18b3c25b5c2ab2a14b2a117b3aca17b2c" +
			"29b2a17b10a35ba2b3a27b10a18b2c25b5a3ba16b2a116b2a2ca18b2c29a17b10a36ba2b3a28b11a17bc26b3a3ba18b2" +
			"a114b2a23b3c26a16b11a37b2a2b2a29b11a17bc26b2a2ba20ba113b2a25b3c25a14b12a38b2a2b2a31b11a17bc25a2b" +
			"a22ba112b2a27b2c22aba12b12a40b2a3b2a31b12a16bc23ab2a166b2c20b2a11b14a40b2a3b2a28b3a2b12a16bc20b3" +
			"a13ba134b4a17b3c15b3a10b3aba3b2a46b2a3b2a37b10a15b4c4b2c6b5a154b5a14b4c6b7a9b6a7ba45b3a3b2a35ba7" +
			"b6a15b15a163b4a12b10a10b6a56b3a3b2a33ba12b6a16b5a175b5a22b8a57b3a3b2a51b2a2ba200b9a7b8a60b4a3b2a" +
			"47ba3ba3b5a206b9a64b4a3b2a53b14a4b4aba178b16a68b4a4ba64b6a193ba75b5a3b2a338b5a3b2a338b5a4ba338b6" +
			"a3b2a338b5a4ba338b6a3ba339b5a4ba339b5a3ba339b6a3ba339b5a3ba339b6a2b2a339b5a3ba339b6a2ba340b5a3ba" +
			"339b6a2ba340b6a2ba340b5a2ba340b6a2ba340b6aba341b5a2ba340b6aba341b6aba341b7a342b7a342b6a342b7a342" +
			"b7a342b6a343b6a343b6a343b5a344b5a344b5a344b5a344b4a345b4a345b4a345b3a346b3a346b3a346b3a346b3a346" +
			"b3a346b3a346b3a347b2a347b2a347b3a308";
	}
}
