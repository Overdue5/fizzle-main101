using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Misc;
using Server.Network;

namespace Server.Gumps
{
	/// <summary>
	/// Live editor for everything in <see cref="CombatConfig"/>. Every change is
	/// applied to the running server immediately and written to Data/CombatConfig.xml
	/// before the gump is redrawn, so nothing is lost to a crash or a hard restart.
	/// </summary>
	public class CombatConfigGump : Gump
	{
		public static void Initialize()
		{
			CommandSystem.Register( "Combat", AccessLevel.Administrator, new CommandEventHandler( Combat_OnCommand ) );
			CommandSystem.Register( "CombatConfig", AccessLevel.Administrator, new CommandEventHandler( Combat_OnCommand ) );
		}

		[Usage( "Combat" )]
		[Description( "Opens the combat configuration gump, where swing speed, damage and hit chance formulas can be tuned live." )]
		public static void Combat_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			from.CloseGump( typeof( CombatConfigGump ) );
			from.SendGump( new CombatConfigGump( from, 0, null ) );
		}

		/// <summary>Reopens the gump on the spell list, used when a spell editor closes.</summary>
		public static void SendSpellList( Mobile from, int page, string status )
		{
			from.CloseGump( typeof( CombatConfigGump ) );
			from.SendGump( new CombatConfigGump( from, SpellCategoryIndex, status, page, ModeEachSpell ) );
		}

		#region Layout

		private const int GumpWidth = 800;

		private const int PaperLeft = 42;			// inside the left wooden roller
		private const int PaperRight = 758;			// inside the right wooden roller
		private const int PaperWidth = PaperRight - PaperLeft;

		private const int MenuX = 52;				// category column
		private const int MenuLabelX = 87;
		private const int MenuLabelWidth = 110;
		private const int DividerX = 200;

		private const int RowX = 216;				// setting rows
		private const int TitleWidth = 330;
		private const int DescriptionWidth = 344;
		private const int ValueX = 564;
		private const int ValueWidth = 64;
		private const int ArrowDownX = 632;
		private const int ArrowUpX = 652;
		private const int EntryX = 678;
		private const int EntryWidth = 78;

		private const int FirstRowY = 100;
		private const int RowHeight = 34;

		private const int RuleGumpID = 2624;		// dark tile, drawn one pixel high
		private const int EntryBackGumpID = 0xBBC;	// dark inset behind a text entry

		#endregion

		#region Palette
		/* Labels are drawn in the gump's ASCII font, which outlines every glyph in
		 * black. That outline is what carries a pale hue over the tan paper, so the
		 * palette is deliberately bright: white, gold, light green. Swap any of these
		 * for another hue and the whole gump follows.
		 */

		private const int HueTitle = 0x35;			// heading, bright amber
		private const int HueHint = 0x47E;			// sub-heading note, near white
		private const int HueHeading = 0x44;		// column headings, gold
		private const int HueName = 0x481;			// setting names, white
		private const int HueNote = 0x47E;			// descriptions, near white
		private const int HueDefault = 0x59;		// value still at its default, light green
		private const int HueChanged = 0x35;		// value edited away from default, amber
		private const int HueMenu = 0x47E;			// unselected category
		private const int HueMenuSelected = 0x44;	// selected category
		private const int HueAction = 0x481;		// footer button labels
		private const int HueStatus = 0x44;			// status line

		private const int EntryHue = 0x481;			// white, over the dark inset

		#endregion

		#region Button IDs

		private const int ButtonClose = 0;
		private const int ButtonApply = 1;
		private const int ButtonResetCategory = 2;
		private const int ButtonResetAll = 3;
		private const int ButtonReload = 4;
		private const int ButtonSpellPrevPage = 10;
		private const int ButtonSpellNextPage = 11;
		private const int ButtonSpellMode = 12;
		private const int ButtonCategoryBase = 100;
		private const int ButtonPresetBase = 500;
		private const int ButtonSettingBase = 1000;
		private const int ButtonSpellBase = 2000;

		private const int RowsPerPage = 12;

		#endregion

		public const string SpellCategory = "Spells";

		public const int ModeCircleRules = 0;
		public const int ModeEachSpell = 1;

		private int m_CategoryIndex;
		private int m_SpellPage;
		private int m_SpellMode;

		/// <summary>Where the spell tab sits in the category column.</summary>
		public static int SpellCategoryIndex
		{
			get { return CombatConfig.Categories.IndexOf( SpellCategory ); }
		}

		public CombatConfigGump( Mobile from, int categoryIndex, string status ) : this( from, categoryIndex, status, 0, ModeCircleRules )
		{
		}

		public CombatConfigGump( Mobile from, int categoryIndex, string status, int spellPage, int spellMode ) : base( 30, 30 )
		{
			// Presets ride along as one more entry at the bottom of the category column.
			List<string> categories = new List<string>( CombatConfig.Categories );
			int presetIndex = categories.Count;

			categories.Add( "Presets" );

			if ( categoryIndex < 0 || categoryIndex >= categories.Count )
				categoryIndex = 0;

			m_CategoryIndex = categoryIndex;

			bool showingPresets = ( categoryIndex == presetIndex );
			string category = categories[categoryIndex];

			/* The spell tab holds far more than a page: the circle tables and rules
			 * on one side, a row per spell on the other. It gets a mode button and
			 * paging of its own rather than a tab each, which is what the rest of
			 * the gump would have needed.
			 */
			bool spellTab = ( !showingPresets && category == SpellCategory );
			bool showingSpellList = ( spellTab && spellMode == ModeEachSpell );

			m_SpellMode = spellTab ? spellMode : ModeCircleRules;

			List<CombatSettingInfo> settings = showingPresets ? new List<CombatSettingInfo>() : CombatConfig.GetSettings( category );
			List<CombatPreset> presets = CombatPresets.All;
			List<SpellSetting> spells = SpellConfig.All;

			/* Every category pages, not just the spell one. A category that outgrows
			 * a page would otherwise run off the bottom of the scroll with no way to
			 * reach the rest of it.
			 */
			int pageCount;

			if ( showingSpellList )
				pageCount = ( ( spells.Count + RowsPerPage ) - 1 ) / RowsPerPage;
			else if ( showingPresets )
				pageCount = ( ( presets.Count + RowsPerPage ) - 1 ) / RowsPerPage;
			else
				pageCount = ( ( settings.Count + RowsPerPage ) - 1 ) / RowsPerPage;

			if ( pageCount < 1 )
				pageCount = 1;

			if ( spellPage < 0 )
				spellPage = 0;
			else if ( spellPage >= pageCount )
				spellPage = pageCount - 1;

			m_SpellPage = spellPage;

			int bodyRows = showingPresets ? presets.Count : settings.Count;

			if ( showingSpellList )
				bodyRows = spells.Count;

			if ( bodyRows > RowsPerPage )
				bodyRows = RowsPerPage;

			int rows = Math.Max( bodyRows, categories.Count );
			int height = FirstRowY + ( rows * RowHeight ) + 76;

			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			AddPage( 0 );

			// The scroll used by the help and resurrect gumps: tan paper, wooden rollers.
			AddBackground( 0, 0, GumpWidth, height, 2600 );

			CenteredText( 24, "Combat Configuration", HueTitle );
			CenteredText( 44, "Every change applies at once and saves to Data/CombatConfig.xml", HueHint );

			AddImageTiled( PaperLeft, 68, PaperWidth, 1, RuleGumpID );

			// ---- category column ------------------------------------------------
			Text( MenuX, 76, 140, "Category", HueHeading );

			for ( int i = 0; i < categories.Count; ++i )
			{
				int y = FirstRowY + ( i * RowHeight );
				bool selected = ( i == categoryIndex );

				AddButton( MenuX, y + 3, selected ? 4006 : 4005, 4007, ButtonCategoryBase + i, GumpButtonType.Reply, 0 );
				Text( MenuLabelX, y, MenuLabelWidth, categories[i], selected ? HueMenuSelected : HueMenu );
			}

			AddImageTiled( DividerX, 74, 1, height - 140, RuleGumpID );

			// ---- preset rows ------------------------------------------------------
			if ( showingPresets )
			{
				Text( RowX, 76, TitleWidth, pageCount > 1
					? String.Format( "Presets, page {0} of {1}", spellPage + 1, pageCount )
					: "Presets", HueHeading );
				Text( ValueX, 76, 120, "State", HueHeading );

				int firstPreset = spellPage * RowsPerPage;
				int lastPreset = Math.Min( firstPreset + RowsPerPage, presets.Count );

				if ( spellPage > 0 )
					AddButton( RowX - 20, 76, 0x15E3, 0x15E7, ButtonSpellPrevPage, GumpButtonType.Reply, 0 );

				if ( spellPage < pageCount - 1 )
					AddButton( ValueX - 30, 76, 0x15E1, 0x15E5, ButtonSpellNextPage, GumpButtonType.Reply, 0 );

				for ( int i = firstPreset; i < lastPreset; ++i )
				{
					CombatPreset preset = presets[i];
					int y = FirstRowY + ( ( i - firstPreset ) * RowHeight );
					bool active = preset.IsActive;

					Text( RowX, y - 2, TitleWidth, preset.Name, HueName );
					Text( RowX, y + 13, DescriptionWidth, preset.Description, HueNote );

					Text( ValueX, y - 2, 120, active ? "Active" : "", HueDefault );

					AddButton( ArrowDownX, y + 2, 4005, 4007, ButtonPresetBase + i, GumpButtonType.Reply, 0 );	// preset index, not row
					Text( ArrowDownX + 35, y - 2, 80, "Apply", HueAction );
				}
			}

			// ---- spell rows -------------------------------------------------------
			else if ( showingSpellList )
			{
				Text( RowX, 76, 220, String.Format( "Each spell, page {0} of {1}", spellPage + 1, pageCount ), HueHeading );
				Text( ValueX, 76, 80, "Cast", HueHeading );
				Text( EntryX, 76, EntryWidth, "Mana", HueHeading );

				int first = spellPage * RowsPerPage;

				for ( int i = 0; i < RowsPerPage; ++i )
				{
					int index = first + i;

					if ( index >= spells.Count )
						break;

					SpellSetting spell = spells[index];
					int y = FirstRowY + ( i * RowHeight );

					bool overridden = ( spell.CastDelay >= 0.0 || spell.Mana >= 0.0 || spell.HasDamage );

					Text( RowX, y - 2, TitleWidth, spell.Name, overridden ? HueChanged : HueName );
					Text( RowX, y + 13, DescriptionWidth, Ordinal( spell.CircleIndex ) + " circle"
						+ ( spell.HasDamage ? String.Format( ", damage {0} + skill/{1}", spell.DamageBase, spell.DamageDivisor ) : "" ), HueNote );

					Text( ValueX, y - 2, 80, SpellConfig.GetCastDelay( spell, spell.CircleIndex, false, false ).ToString( "0.##" ) + "s", HueDefault );
					Text( EntryX, y - 2, 40, SpellConfig.GetMana( spell, spell.CircleIndex, false ).ToString(), HueDefault );

					AddButton( EntryX + 44, y + 2, 4005, 4007, ButtonSpellBase + index, GumpButtonType.Reply, 0 );
				}

				if ( spellPage > 0 )
					AddButton( RowX - 20, 76, 0x15E3, 0x15E7, ButtonSpellPrevPage, GumpButtonType.Reply, 0 );

				if ( spellPage < pageCount - 1 )
					AddButton( ValueX - 30, 76, 0x15E1, 0x15E5, ButtonSpellNextPage, GumpButtonType.Reply, 0 );
			}

			// ---- setting rows ----------------------------------------------------
			else
			{
				string label = spellTab ? "Circle rules" : category;
				string heading = pageCount > 1
					? String.Format( "{0}, page {1} of {2}", label, spellPage + 1, pageCount )
					: label;

				Text( RowX, 76, 220, heading, HueHeading );
				Text( ValueX, 76, ValueWidth, "Value", HueHeading );
				Text( EntryX, 76, EntryWidth, "Set to", HueHeading );

				int firstSetting = spellPage * RowsPerPage;
				int lastSetting = Math.Min( firstSetting + RowsPerPage, settings.Count );

				if ( spellPage > 0 )
					AddButton( RowX - 20, 76, 0x15E3, 0x15E7, ButtonSpellPrevPage, GumpButtonType.Reply, 0 );

				if ( spellPage < pageCount - 1 )
					AddButton( ValueX - 30, 76, 0x15E1, 0x15E5, ButtonSpellNextPage, GumpButtonType.Reply, 0 );

				for ( int i = firstSetting; i < lastSetting; ++i )
				{
					CombatSettingInfo setting = settings[i];
					int y = FirstRowY + ( ( i - firstSetting ) * RowHeight );

					Text( RowX, y - 2, TitleWidth, setting.Title, HueName );
					Text( RowX, y + 13, DescriptionWidth, setting.Description, HueNote );

					Text( ValueX, y - 2, ValueWidth, setting.Display, setting.IsDefault ? HueDefault : HueChanged );

					int id = ButtonSettingBase + ( setting.Index * 2 );

					if ( setting.IsBoolean )
					{
						// One button is enough for a flag; the arrows would only be noise.
						AddButton( ArrowDownX, y + 2, 4005, 4007, id + 1, GumpButtonType.Reply, 0 );
						Text( ArrowDownX + 35, y - 2, 80, "Toggle", HueAction );
					}
					else
					{
						AddButton( ArrowDownX, y, 0x15E3, 0x15E7, id, GumpButtonType.Reply, 0 );	// step down
						AddButton( ArrowUpX, y, 0x15E1, 0x15E5, id + 1, GumpButtonType.Reply, 0 );	// step up

						AddImageTiled( EntryX, y - 2, EntryWidth, 22, EntryBackGumpID );
						AddTextEntry( EntryX + 3, y - 2, EntryWidth - 6, 22, EntryHue, setting.Index, "" );
					}
				}
			}

			// ---- footer -----------------------------------------------------------
			int footer = height - 52;

			AddImageTiled( PaperLeft, footer - 12, PaperWidth, 1, RuleGumpID );

			// The spell tab swaps between its two halves rather than owning two tabs.
			if ( spellTab )
			{
				AddButton( RowX, footer - 40, 4005, 4007, ButtonSpellMode, GumpButtonType.Reply, 0 );
				Text( RowX + 35, footer - 43, 300, showingSpellList
					? "Showing each spell -- switch to the circle rules"
					: "Showing the circle rules -- switch to each spell", HueAction );
			}

			if ( status != null && status.Length > 0 )
				CenteredText( footer - 34, status, HueStatus );

			AddButton( PaperLeft + 4, footer + 1, 4023, 4025, ButtonApply, GumpButtonType.Reply, 0 );
			Text( PaperLeft + 39, footer, 150, "Apply typed values", HueAction );

			AddButton( 218, footer + 1, 4017, 4019, ButtonResetCategory, GumpButtonType.Reply, 0 );
			Text( 253, footer, 120, "Reset category", HueAction );

			AddButton( 380, footer + 1, 4017, 4019, ButtonResetAll, GumpButtonType.Reply, 0 );
			Text( 415, footer, 90, "Reset all", HueAction );

			AddButton( 512, footer + 1, 4011, 4013, ButtonReload, GumpButtonType.Reply, 0 );
			Text( 547, footer, 110, "Reload file", HueAction );

			AddButton( 668, footer + 1, 4020, 4022, ButtonClose, GumpButtonType.Reply, 0 );
			Text( 703, footer, 60, "Close", HueAction );
		}

		/// <summary>
		/// Every string in the gump goes through here. Labels rather than html: the
		/// label font is the outlined one, and the outline is what keeps a pale hue
		/// readable against the paper.
		/// </summary>
		private void Text( int x, int y, int width, string text, int hue )
		{
			if ( text == null )
				return;

			AddLabelCropped( x, y, width, 20, hue, text );
		}

		private static string Ordinal( int circleIndex )
		{
			switch ( circleIndex )
			{
				case 0: return "First";
				case 1: return "Second";
				case 2: return "Third";
				case 3: return "Fourth";
				case 4: return "Fifth";
				case 5: return "Sixth";
				case 6: return "Seventh";
				default: return "Eighth";
			}
		}

		/// <summary>
		/// Labels do not centre themselves, so the left edge is worked out from the
		/// width of the string. Roughly six pixels a glyph in this font.
		/// </summary>
		private void CenteredText( int y, string text, int hue )
		{
			if ( text == null || text.Length == 0 )
				return;

			int x = PaperLeft + ( ( PaperWidth - ( text.Length * 6 ) ) / 2 );

			if ( x < PaperLeft )
				x = PaperLeft;

			AddLabelCropped( x, y, PaperWidth, 20, hue, text );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( from.AccessLevel < AccessLevel.Administrator )
				return;

			if ( info.ButtonID == ButtonClose )
				return;

			bool changed = false;
			string status = null;

			// Typed values are read on every response, not just on Apply, so a value
			// someone typed is not thrown away because they reached for an arrow next.
			int applied = 0;
			int rejected = 0;

			for ( int i = 0; i < info.TextEntries.Length; ++i )
			{
				TextRelay entry = info.TextEntries[i];

				if ( entry.Text == null || entry.Text.Trim().Length == 0 )
					continue;

				CombatSettingInfo setting = CombatConfig.GetSetting( entry.EntryID );

				if ( setting == null )
					continue;

				string before = setting.Display;

				if ( setting.TrySet( entry.Text ) )
				{
					if ( setting.Display != before )
					{
						++applied;
						changed = true;
					}
				}
				else
				{
					++rejected;
				}
			}

			if ( rejected > 0 )
				status = String.Format( "{0} value{1} applied, {2} could not be read as a number.", applied, applied == 1 ? "" : "s", rejected );
			else if ( applied > 0 )
				status = String.Format( "{0} value{1} applied and saved.", applied, applied == 1 ? "" : "s" );

			int button = info.ButtonID;
			int categoryIndex = m_CategoryIndex;
			int spellPage = m_SpellPage;
			int spellMode = m_SpellMode;

			if ( button >= ButtonSpellBase )
			{
				SpellSetting spell = null;
				int index = button - ButtonSpellBase;
				List<SpellSetting> spells = SpellConfig.All;

				if ( index >= 0 && index < spells.Count )
					spell = spells[index];

				if ( changed )
					CombatConfig.Save();

				if ( spell != null )
				{
					from.SendGump( new SpellEditGump( from, index, spellPage, null ) );
					return;
				}
			}
			else if ( button >= ButtonSettingBase )
			{
				int offset = button - ButtonSettingBase;
				CombatSettingInfo setting = CombatConfig.GetSetting( offset / 2 );

				if ( setting != null )
				{
					setting.Nudge( ( offset % 2 ) == 0 ? -1 : 1 );
					changed = true;
					status = String.Format( "{0} is now {1}.", setting.Title, setting.Display );
				}
			}
			else if ( button >= ButtonPresetBase )
			{
				CombatPreset preset = CombatPresets.Get( button - ButtonPresetBase );

				if ( preset != null )
				{
					List<string> problems = preset.Apply();

					if ( problems.Count == 0 )
						status = String.Format( "{0} applied and saved.", preset.Name );
					else
						status = String.Format( "{0} applied, but {1} setting{2} could not be read.", preset.Name, problems.Count, problems.Count == 1 ? "" : "s" );

					for ( int i = 0; i < problems.Count; ++i )
						Console.WriteLine( "CombatPreset '{0}': {1}", preset.Name, problems[i] );

					changed = false; // Apply saves for itself
				}
			}
			else if ( button >= ButtonCategoryBase )
			{
				categoryIndex = button - ButtonCategoryBase;
				spellPage = 0;
			}
			else
			{
				switch ( button )
				{
					case ButtonApply:
					{
						if ( status == null )
							status = "Nothing typed to apply.";

						break;
					}
					/* Neither reset happens from here any more. Both hand off to
					 * CombatResetConfirmGump, which asks first and refuses to take
					 * an answer for a few seconds. It reopens this gump either way.
					 */
					case ButtonResetCategory:
					{
						// The presets tab sits past the end of the real categories.
						if ( m_CategoryIndex >= CombatConfig.Categories.Count )
						{
							status = "Pick a category before resetting one.";
							break;
						}

						if ( changed )
							CombatConfig.Save();

						CombatResetConfirmGump.Send( from, false, m_CategoryIndex, spellPage, spellMode );
						return;
					}
					case ButtonResetAll:
					{
						if ( changed )
							CombatConfig.Save();

						CombatResetConfirmGump.Send( from, true, m_CategoryIndex, spellPage, spellMode );
						return;
					}
					case ButtonReload:
					{
						CombatConfig.Load();
						SpellConfig.Load();
						status = "Reloaded from Data/CombatConfig.xml and Data/SpellConfig.xml.";
						changed = false;
						break;
					}
					case ButtonSpellPrevPage:
					{
						--spellPage;
						break;
					}
					case ButtonSpellNextPage:
					{
						++spellPage;
						break;
					}
					case ButtonSpellMode:
					{
						spellMode = ( spellMode == ModeEachSpell ) ? ModeCircleRules : ModeEachSpell;
						spellPage = 0;
						break;
					}
				}
			}

			if ( changed )
				CombatConfig.Save();

			from.SendGump( new CombatConfigGump( from, categoryIndex, status, spellPage, spellMode ) );
		}
	}
}
