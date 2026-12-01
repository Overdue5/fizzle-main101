using System;
using System.Collections.Generic;
using System.Globalization;
using Server;
using Server.Misc;
using Server.Network;

namespace Server.Gumps
{
	/// <summary>
	/// Editor for one spell's row in Data/SpellConfig.xml. Every field can be left
	/// blank, which means "inherit": timings and mana fall back to the circle table,
	/// and a blank damage base hands the spell back to whatever formula is written
	/// into its own script.
	/// </summary>
	public class SpellEditGump : Gump
	{
		private const int GumpWidth = 560;
		private const int PaperLeft = 42;
		private const int PaperWidth = GumpWidth - 84;

		private const int LabelX = 56;
		private const int LabelWidth = 210;
		private const int EntryX = 280;
		private const int EntryWidth = 110;
		private const int NoteX = 400;

		private const int FirstRowY = 96;
		private const int RowHeight = 30;

		private const int HueTitle = 0x35;
		private const int HueHeading = 0x44;
		private const int HueName = 0x481;
		private const int HueNote = 0x47E;
		private const int HueAction = 0x481;
		private const int HueStatus = 0x44;

		private const int RuleGumpID = 2624;
		private const int EntryBackGumpID = 0xBBC;
		private const int EntryHue = 0x481;

		private const int ButtonClose = 0;
		private const int ButtonSave = 1;
		private const int ButtonClear = 2;
		private const int ButtonArmorMode = 3;

		private int m_Index;
		private int m_ReturnPage;

		private static readonly string[] m_Fields = new string[]
			{
				"Cast Delay",		"Seconds from the book. Blank uses the circle.",
				"Scroll Delay",		"Seconds from a scroll. Blank uses the circle.",
				"Mana",				"Mana from the book. Blank uses the circle.",
				"Scroll Mana",		"Blank divides the book cost by the scroll divisor.",
				"Damage Base",		"Flat damage. Blank keeps the spell's own formula.",
				"Scroll Damage",	"Flat damage from a scroll. Blank uses the base.",
				"Damage Divisor",	"Divides (magery - resist) into bonus damage.",
				"Damage Floor",		"Lowest damage after armour. Blank is unbounded.",
				"Damage Ceiling",	"Highest damage after armour. Blank is unbounded."
			};

		public SpellEditGump( Mobile from, int index, int returnPage, string status ) : base( 60, 60 )
		{
			m_Index = index;
			m_ReturnPage = returnPage;

			List<SpellSetting> all = SpellConfig.All;

			if ( index < 0 || index >= all.Count )
				index = 0;

			SpellSetting spell = all[index];

			int rowCount = m_Fields.Length / 2;
			int height = FirstRowY + ( rowCount * RowHeight ) + 96;

			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			AddPage( 0 );

			AddBackground( 0, 0, GumpWidth, height, 2600 );

			Centered( 24, spell.Name, HueTitle );
			Centered( 44, Circle( spell.CircleIndex ) + " circle", HueNote );

			AddImageTiled( PaperLeft, 68, PaperWidth, 1, RuleGumpID );

			Text( LabelX, 76, LabelWidth, "Setting", HueHeading );
			Text( EntryX, 76, EntryWidth, "Value", HueHeading );

			double[] values = new double[]
				{
					spell.CastDelay,
					spell.ScrollCastDelay,
					spell.Mana,
					spell.ScrollMana,
					spell.DamageBase,
					spell.ScrollDamageBase,
					spell.DamageDivisor,
					spell.DamageMin,
					spell.DamageMax
				};

			for ( int i = 0; i < rowCount; ++i )
			{
				int y = FirstRowY + ( i * RowHeight );

				Text( LabelX, y - 2, LabelWidth, m_Fields[i * 2], HueName );
				Text( LabelX, y + 13, LabelWidth + 260, m_Fields[( i * 2 ) + 1], HueNote );

				AddImageTiled( EntryX, y - 2, EntryWidth, 22, EntryBackGumpID );
				AddTextEntry( EntryX + 3, y - 2, EntryWidth - 6, 22, EntryHue, i, Format( values[i] ) );
			}

			// Armour mode is a rotation rather than a typed value.
			int modeY = FirstRowY + ( rowCount * RowHeight );

			Text( LabelX, modeY - 2, LabelWidth, "Armour Mode", HueName );
			Text( LabelX, modeY + 13, LabelWidth + 260, Describe( spell.ArmorMode ), HueNote );

			AddButton( EntryX, modeY + 1, 4005, 4007, ButtonArmorMode, GumpButtonType.Reply, 0 );
			Text( EntryX + 35, modeY - 2, 160, spell.ArmorMode.ToString(), HueAction );

			int footer = height - 52;

			AddImageTiled( PaperLeft, footer - 12, PaperWidth, 1, RuleGumpID );

			if ( status != null && status.Length > 0 )
				Centered( footer - 34, status, HueStatus );

			AddButton( PaperLeft + 4, footer + 1, 4023, 4025, ButtonSave, GumpButtonType.Reply, 0 );
			Text( PaperLeft + 39, footer, 140, "Save and close", HueAction );

			AddButton( 240, footer + 1, 4017, 4019, ButtonClear, GumpButtonType.Reply, 0 );
			Text( 275, footer, 150, "Clear all overrides", HueAction );

			AddButton( 440, footer + 1, 4020, 4022, ButtonClose, GumpButtonType.Reply, 0 );
			Text( 475, footer, 60, "Back", HueAction );
		}

		private static string Circle( int index )
		{
			switch ( index )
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

		private static string Describe( SpellArmorMode mode )
		{
			switch ( mode )
			{
				case SpellArmorMode.StepBonus: return "Flat bonus against light armour, as their Fireball.";
				case SpellArmorMode.DoubleMinusArmor: return "Damage doubled then armour subtracted, as their Energy Bolt.";
				case SpellArmorMode.Quadratic: return "Armour scales up quadratically, as their Explosion.";
				default: return "Armour is ignored.";
			}
		}

		/// <summary>Inherit reads as an empty box rather than a puzzling -1.</summary>
		private static string Format( double value )
		{
			if ( value < 0.0 )
				return "";

			return value.ToString( "0.####", CultureInfo.InvariantCulture );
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

			List<SpellSetting> all = SpellConfig.All;

			if ( m_Index < 0 || m_Index >= all.Count )
				return;

			SpellSetting spell = all[m_Index];

			if ( info.ButtonID == ButtonClose )
			{
				CombatConfigGump.SendSpellList( from, m_ReturnPage, null );
				return;
			}

			if ( info.ButtonID == ButtonClear )
			{
				spell.CastDelay = SpellSetting.Inherit;
				spell.ScrollCastDelay = SpellSetting.Inherit;
				spell.Mana = SpellSetting.Inherit;
				spell.ScrollMana = SpellSetting.Inherit;
				spell.DamageBase = SpellSetting.Inherit;
				spell.ScrollDamageBase = SpellSetting.Inherit;
				spell.DamageMin = SpellSetting.Inherit;
				spell.DamageMax = SpellSetting.Inherit;
				spell.ArmorMode = SpellArmorMode.None;

				SpellConfig.Save();

				from.SendGump( new SpellEditGump( from, m_Index, m_ReturnPage, spell.Name + " is back to inheriting everything." ) );
				return;
			}

			// Typed values are read on every response so nothing is lost to a click.
			int rejected = 0;
			double[] read = new double[m_Fields.Length / 2];

			for ( int i = 0; i < read.Length; ++i )
				read[i] = SpellSetting.Inherit;

			for ( int i = 0; i < info.TextEntries.Length; ++i )
			{
				TextRelay entry = info.TextEntries[i];

				if ( entry.EntryID < 0 || entry.EntryID >= read.Length )
					continue;

				string text = entry.Text == null ? "" : entry.Text.Trim();

				if ( text.Length == 0 )
					continue;

				double value;

				if ( double.TryParse( text, NumberStyles.Float, CultureInfo.InvariantCulture, out value ) )
					read[entry.EntryID] = value;
				else
					++rejected;
			}

			spell.CastDelay = read[0];
			spell.ScrollCastDelay = read[1];
			spell.Mana = read[2];
			spell.ScrollMana = read[3];
			spell.DamageBase = read[4];
			spell.ScrollDamageBase = read[5];
			spell.DamageDivisor = read[6] >= 0.0 ? read[6] : 10.0;
			spell.DamageMin = read[7];
			spell.DamageMax = read[8];

			if ( info.ButtonID == ButtonArmorMode )
			{
				int next = ( (int) spell.ArmorMode + 1 ) % 4;
				spell.ArmorMode = (SpellArmorMode) next;

				SpellConfig.Save();

				from.SendGump( new SpellEditGump( from, m_Index, m_ReturnPage,
					String.Format( "Armour mode is now {0}.", spell.ArmorMode ) ) );
				return;
			}

			SpellConfig.Save();

			string status = rejected > 0
				? String.Format( "{0} saved, but {1} box could not be read as a number.", spell.Name, rejected )
				: String.Format( "{0} saved.", spell.Name );

			if ( info.ButtonID == ButtonSave )
				CombatConfigGump.SendSpellList( from, m_ReturnPage, status );
			else
				from.SendGump( new SpellEditGump( from, m_Index, m_ReturnPage, status ) );
		}
	}
}
