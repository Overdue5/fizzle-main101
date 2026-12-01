using System;
using Server;
using Server.Misc;
using Server.Network;

namespace Server.Gumps
{
	/// <summary>
	/// Confirmation for the two destructive buttons on the combat gump.
	///
	/// A reset throws away every tuned value at once and writes the file
	/// immediately, so there is nothing to undo afterwards. This sits in front of
	/// it, and deliberately refuses to do anything at all for the first few
	/// seconds: no buttons are drawn and the gump cannot be dismissed, so a reset
	/// cannot be reached by a click already on its way to the old footer.
	/// </summary>
	public class CombatResetConfirmGump : Gump
	{
		/// <summary>Seconds the warning sits there before it will accept an answer.</summary>
		public static double ArmDelaySeconds = 5.0;

		private const int Width = 420;
		private const int Height = 200;

		private const int HueWarning = 0x26;		// red
		private const int HueBody = 0x481;			// white
		private const int HueWait = 0x35;			// amber
		private const int HueAction = 0x481;

		private const int ButtonCancel = 0;
		private const int ButtonConfirm = 1;

		private Mobile m_From;
		private bool m_All;
		private bool m_Armed;
		private int m_CategoryIndex;
		private int m_SpellPage;
		private int m_SpellMode;

		/// <summary>Puts up the unarmed warning and schedules the armed one.</summary>
		public static void Send( Mobile from, bool all, int categoryIndex, int spellPage, int spellMode )
		{
			if ( from == null )
				return;

			from.CloseGump( typeof( CombatResetConfirmGump ) );
			from.SendGump( new CombatResetConfirmGump( from, all, categoryIndex, spellPage, spellMode, false ) );

			Timer.DelayCall( TimeSpan.FromSeconds( ArmDelaySeconds ), delegate
			{
				if ( from.Deleted || from.NetState == null )
					return;

				from.CloseGump( typeof( CombatResetConfirmGump ) );
				from.SendGump( new CombatResetConfirmGump( from, all, categoryIndex, spellPage, spellMode, true ) );
			} );
		}

		private CombatResetConfirmGump( Mobile from, bool all, int categoryIndex, int spellPage, int spellMode, bool armed )
			: base( 220, 220 )
		{
			m_From = from;
			m_All = all;
			m_Armed = armed;
			m_CategoryIndex = categoryIndex;
			m_SpellPage = spellPage;
			m_SpellMode = spellMode;

			/* While the wait is running the gump takes no input of any kind --
			 * not even the close box or Escape.
			 */
			Closable = armed;
			Disposable = true;	// left true so the server can always replace it
			Dragable = true;
			Resizable = false;

			AddPage( 0 );

			AddBackground( 0, 0, Width, Height, 2600 );

			Centered( 26, "WARNING", HueWarning );

			if ( m_All )
			{
				Centered( 56, "Are you sure you want to RESET ALL?", HueBody );
				Centered( 76, "Every combat setting in every category", HueBody );
				Centered( 92, "goes back to its default and saves at once.", HueBody );
			}
			else
			{
				Centered( 56, "Are you sure you want to reset the category", HueBody );
				Centered( 76, String.Format( "\"{0}\"?", CategoryName ), HueBody );
				Centered( 92, "Every setting in it goes back to its default.", HueBody );
			}

			Centered( 116, "This cannot be undone.", HueWarning );

			if ( !armed )
			{
				Centered( 150, String.Format( "Read this. Buttons appear in {0} seconds...", (int)Math.Ceiling( ArmDelaySeconds ) ), HueWait );
				return;
			}

			AddButton( 78, 152, 4023, 4025, ButtonConfirm, GumpButtonType.Reply, 0 );
			Text( 113, 151, 140, m_All ? "Yes, reset all" : "Yes, reset it", HueAction );

			AddButton( 258, 152, 4020, 4022, ButtonCancel, GumpButtonType.Reply, 0 );
			Text( 293, 151, 90, "No, go back", HueAction );
		}

		private string CategoryName
		{
			get
			{
				if ( m_CategoryIndex >= 0 && m_CategoryIndex < CombatConfig.Categories.Count )
					return CombatConfig.Categories[m_CategoryIndex];

				return "";
			}
		}

		private void Text( int x, int y, int width, string text, int hue )
		{
			if ( text != null )
				AddLabelCropped( x, y, width, 20, hue, text );
		}

		private void Centered( int y, string text, int hue )
		{
			if ( text == null || text.Length == 0 )
				return;

			int x = ( Width - ( text.Length * 6 ) ) / 2;

			if ( x < 12 )
				x = 12;

			AddLabelCropped( x, y, Width - 24, 20, hue, text );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from.AccessLevel < AccessLevel.Administrator )
				return;

			// A reply that arrives before the wait is up is not an answer to
			// anything -- put the warning straight back.
			if ( !m_Armed )
			{
				from.CloseGump( typeof( CombatResetConfirmGump ) );
				from.SendGump( new CombatResetConfirmGump( from, m_All, m_CategoryIndex, m_SpellPage, m_SpellMode, false ) );
				return;
			}

			string status;

			if ( info.ButtonID == ButtonConfirm )
			{
				if ( m_All )
				{
					CombatConfig.ResetAll();
					status = "Every combat setting reset to its default and saved.";
				}
				else if ( m_CategoryIndex >= 0 && m_CategoryIndex < CombatConfig.Categories.Count )
				{
					string category = CombatConfig.Categories[m_CategoryIndex];

					CombatConfig.ResetCategory( category );
					status = String.Format( "{0} reset to defaults and saved.", category );
				}
				else
				{
					status = "Pick a category before resetting one.";
				}
			}
			else
			{
				status = "Reset cancelled -- nothing was changed.";
			}

			from.CloseGump( typeof( CombatConfigGump ) );
			from.SendGump( new CombatConfigGump( from, m_CategoryIndex, status, m_SpellPage, m_SpellMode ) );
		}
	}
}
