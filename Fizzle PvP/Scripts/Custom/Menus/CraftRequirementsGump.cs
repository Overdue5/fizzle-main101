using System;
using System.Collections.Generic;
using Server;
using Server.Engines.Craft;
using Server.Items;
using Server.Menus.ItemLists;
using Server.Network;

namespace Server.Gumps
{
	/// <summary>
	/// The parchment scroll shown when a craft is refused for want of materials.
	///
	/// A one-line "you don't have the resources" names neither the material nor
	/// the amount, which leaves the player guessing at both. This lists every
	/// requirement, how much is wanted and how much is carried, and marks the
	/// ones that fall short.
	///
	/// Built from the same rolled-parchment art the paperdoll scroll uses --
	/// 0x24AE through 0x24B6 as a nine-slice -- so it grows with the number of
	/// materials without the edges tearing.
	/// </summary>
	public class CraftRequirementsGump : Gump
	{
		#region Scroll art

		private const int TopLeft = 0x24AE;
		private const int TopMiddle = 0x24AF;
		private const int TopRight = 0x24B0;
		private const int MidLeft = 0x24B1;
		private const int MidMiddle = 0x24B2;
		private const int MidRight = 0x24B3;
		private const int BottomLeft = 0x24B4;
		private const int BottomMiddle = 0x24B5;
		private const int BottomRight = 0x24B6;

		private const int ScrollWidth = 284;		// the three columns of art
		private const int TopHeight = 140;			// where the middle strip starts
		private const int MinMiddle = 70;			// shortest the body may be

		#endregion

		#region Palette
		/* Dark ink on pale parchment. Html rather than labels, because the label
		 * font's black outline is what makes a pale hue readable on a dark gump
		 * and does the opposite here.
		 */
		private const string InkTitle = "#4A2C0F";	// heading, dark brown
		private const string InkBody = "#2E2013";	// body text, near black
		private const string InkHave = "#1E5B1E";	// enough carried, green
		private const string InkShort = "#8B1A1A";	// not enough, red

		#endregion

		private const int TextX = 34;
		private const int TextWidth = ScrollWidth - 68;
		private const int RowHeight = 20;

		private Mobile m_From;
		private CraftSystem m_System;
		private BaseTool m_Tool;
		private CraftGroup m_Group;

		public static void Send( Mobile from, CraftSystem system, BaseTool tool, CraftGroup group, CraftItem item, Type typeRes )
		{
			if ( from == null || item == null )
				return;

			from.CloseGump( typeof( CraftRequirementsGump ) );
			from.SendGump( new CraftRequirementsGump( from, system, tool, group, item, typeRes ) );
		}

		public CraftRequirementsGump( Mobile from, CraftSystem system, BaseTool tool, CraftGroup group, CraftItem item, Type typeRes )
			: base( 100, 80 )
		{
			m_From = from;
			m_System = system;
			m_Tool = tool;
			m_Group = group;

			List<CraftItem.CraftRequirement> requirements = item.GetRequirements( from, typeRes, system );

			string itemName = CraftMenuHelper.NameOf( item.NameNumber, item.NameString, CraftMenuHelper.PrettyTypeName( item.ItemType ) );

			/* The art's top piece already covers the heading, so the middle strip
			 * only has to stretch for the rows themselves.
			 */
			int body = ( requirements.Count * RowHeight ) + 34;

			if ( body < MinMiddle )
				body = MinMiddle;

			Closable = true;
			Disposable = true;
			Dragable = true;
			Resizable = false;

			AddPage( 0 );

			DrawScroll( body );

			int y = 58;

			Line( y, "Thou hast not the means.", InkTitle );
			y += 24;

			Line( y, String.Concat( "To make ", Article( itemName ), " thou wilt need:" ), InkBody );
			y += 30;

			if ( requirements.Count == 0 )
			{
				Line( y, "Nothing -- yet it still cannot be made.", InkBody );
				y += RowHeight;
			}

			for ( int i = 0; i < requirements.Count; ++i )
			{
				CraftItem.CraftRequirement req = requirements[i];

				string ink = ( req.Satisfied ? InkHave : InkShort );

				Line( y, String.Format( "{0} -- {1} needed, {2} carried", req.Name, req.Needed, req.Have ), ink );

				y += RowHeight;
			}

			// Sits on the lower roller, clear of the last row.
			AddButton( TextX + 6, TopHeight + body + 28, 0xFB7, 0xFB9, 0, GumpButtonType.Reply, 0 );
			AddHtml( TextX + 42, TopHeight + body + 30, 150, 20, Color( "Very well.", InkBody ), false, false );
		}

		/// <summary>Nine-slice the parchment to whatever height the body needs.</summary>
		private void DrawScroll( int body )
		{
			AddImage( 0, 0, TopLeft );
			AddImage( 114, 0, TopMiddle );
			AddImage( 170, 0, TopRight );

			AddImageTiled( 0, TopHeight, 114, body, MidLeft );
			AddImageTiled( 114, TopHeight, 114, body, MidMiddle );
			AddImageTiled( 170, TopHeight, 114, body, MidRight );

			AddImage( 0, TopHeight + body, BottomLeft );
			AddImage( 114, TopHeight + body, BottomMiddle );
			AddImage( 170, TopHeight + body, BottomRight );
		}

		private void Line( int y, string text, string ink )
		{
			if ( text == null || text.Length == 0 )
				return;

			AddHtml( TextX, y, TextWidth, RowHeight, Color( text, ink ), false, false );
		}

		private static string Color( string text, string ink )
		{
			return String.Concat( "<BASEFONT COLOR=", ink, ">", text, "</BASEFONT>" );
		}

		/// <summary>"a hammer" / "an ingot" -- whichever article the name wants.</summary>
		private static string Article( string name )
		{
			if ( name == null || name.Length == 0 )
				return "it";

			char first = Char.ToLower( name[0] );

			bool vowel = ( first == 'a' || first == 'e' || first == 'i' || first == 'o' || first == 'u' );

			return String.Concat( vowel ? "an " : "a ", name );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			// Button or close box alike: put the player back where they were, so a
			// refusal does not end the crafting session.
			if ( m_From == null || m_System == null )
				return;

			if ( m_Group != null )
				m_From.SendMenu( new CraftGroupMenu( m_From, m_System, m_Tool, m_Group ) );
			else
				CraftMenuHelper.Send( m_From, m_System, m_Tool, null );	// blacksmithy has its own layout
		}
	}
}
