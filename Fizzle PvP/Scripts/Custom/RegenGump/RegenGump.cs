using System;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Misc;
using Server.Network;

namespace Server.Gumps
{
	/// <summary>
	/// [regen -- live regeneration tuning for hits, stamina and mana.
	/// Changes apply the instant a button is pressed; Save writes them to disk.
	/// </summary>
	public class RegenGump : Gump
	{
		/// <summary>How much one click of - or + moves a scalar.</summary>
		public static double Step = 0.05;

		public static void Initialize()
		{
			CommandSystem.Register( "Regen", AccessLevel.Administrator, new CommandEventHandler( Regen_OnCommand ) );
			CommandSystem.Register( "RegenRates", AccessLevel.Administrator, new CommandEventHandler( Regen_OnCommand ) );
		}

		[Usage( "Regen" )]
		[Description( "Opens the regeneration rate editor for hits, stamina and mana." )]
		public static void Regen_OnCommand( CommandEventArgs e )
		{
			e.Mobile.CloseGump( typeof( RegenGump ) );
			e.Mobile.SendGump( new RegenGump() );
		}

		private const int LabelHue = 0x480;
		private const int ValueHue = 0x35;

		public RegenGump() : base( 60, 60 )
		{
			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			AddPage( 0 );

			AddBackground( 0, 0, 350, 290, 5054 );
			AddAlphaRegion( 10, 10, 330, 270 );

			AddHtml( 10, 12, 330, 20, "<CENTER><BASEFONT COLOR=#FFFFFF>Regeneration Rates</BASEFONT></CENTER>", false, false );
			AddHtml( 10, 32, 330, 20, "<CENTER><BASEFONT COLOR=#BBBBBB>lower = faster</BASEFONT></CENTER>", false, false );

			// Row layout: label, [-] value [+], effective result.
			AddRow( 60,  "Hits  (Str)", RegenSettings.HitsScalar, 1, 2, String.Format( "{0:F2}s", RegenSettings.HitsSeconds ) );
			AddRow( 90,  "Stam (Dex)",  RegenSettings.StamScalar, 3, 4, String.Format( "{0:F2}s", RegenSettings.StamSeconds ) );
			AddRow( 120, "Mana (Int)",  RegenSettings.ManaScalar, 5, 6, "normal" );
			AddRow( 150, "Meditating",  RegenSettings.MeditationScalar, 9, 10, "on top" );

			/* Worked example, so the two mana rows are not guesswork: a GM
			 * meditating mage is the fastest case the formula allows.
			 */
			AddHtml( 20, 184, 310, 20,
				String.Format( "<BASEFONT COLOR=#999999>GM mage: {0:F2}s standing, {1:F2}s meditating</BASEFONT>",
					SampleMana( false ), SampleMana( true ) ), false, false );

			AddHtml( 20, 202, 310, 20, "<BASEFONT COLOR=#777777>Meditating stacks with the Mana row.</BASEFONT>", false, false );

			AddButton( 25, 240, 4005, 4007, 7, GumpButtonType.Reply, 0 );
			AddLabel( 60, 240, LabelHue, "Save" );

			AddButton( 135, 240, 4005, 4007, 8, GumpButtonType.Reply, 0 );
			AddLabel( 170, 240, LabelHue, "Defaults" );

			AddButton( 260, 240, 4017, 4019, 0, GumpButtonType.Reply, 0 );
			AddLabel( 285, 240, LabelHue, "Close" );
		}

		/// <summary>
		/// Mana delay for a 100 int / 100 meditation mage, mirroring the non-AoS
		/// formula in RegenRates so the numbers shown match what players get.
		/// </summary>
		private static double SampleMana( bool meditating )
		{
			double medPoints = ( 100 + 100 ) * 0.5;

			double rate;

			if ( medPoints <= 100 )
				rate = 7.0 - ( 239 * medPoints / 2400 ) + ( 19 * medPoints * medPoints / 48000 );
			else if ( medPoints < 120 )
				rate = 1.0;
			else
				rate = 0.75;

			if ( meditating )
				rate *= RegenSettings.MeditationScalar;

			if ( rate < 0.5 )
				rate = 0.5;
			else if ( rate > 7.0 )
				rate = 7.0;

			return rate * RegenSettings.ManaScalar;
		}

		private void AddRow( int y, string name, double value, int minusID, int plusID, string effective )
		{
			AddLabel( 25, y, LabelHue, name );

			AddButton( 140, y + 1, 4014, 4016, minusID, GumpButtonType.Reply, 0 );	// -
			AddLabel( 172, y, ValueHue, value.ToString( "F2" ) );
			AddButton( 215, y + 1, 4005, 4007, plusID, GumpButtonType.Reply, 0 );	// +

			AddLabel( 255, y, LabelHue, effective );
		}

		public override void OnResponse( NetState state, RelayInfo info )
		{
			Mobile from = state.Mobile;

			if ( from == null || from.AccessLevel < AccessLevel.Administrator )
				return;

			switch ( info.ButtonID )
			{
				case 0: return;											// Close

				case 1: RegenSettings.HitsScalar -= Step; break;
				case 2: RegenSettings.HitsScalar += Step; break;
				case 3: RegenSettings.StamScalar -= Step; break;
				case 4: RegenSettings.StamScalar += Step; break;
				case 5: RegenSettings.ManaScalar -= Step; break;
				case 6: RegenSettings.ManaScalar += Step; break;
				case 9:  RegenSettings.MeditationScalar -= Step; break;
				case 10: RegenSettings.MeditationScalar += Step; break;

				case 7:													// Save
				{
					RegenSettings.Save();
					from.SendMessage( 0x40, "Regeneration rates saved." );
					break;
				}
				case 8:													// Defaults
				{
					RegenSettings.HitsScalar = 1.00;
					RegenSettings.StamScalar = 1.00;
					RegenSettings.ManaScalar = 1.00;
					RegenSettings.MeditationScalar = 0.50;	// stock meditation bonus
					from.SendMessage( 0x40, "Regeneration rates reset to default." );
					break;
				}
			}

			// Reopen so the new values and timings are visible immediately.
			from.SendGump( new RegenGump() );
		}
	}
}
