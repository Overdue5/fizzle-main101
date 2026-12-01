using System;
using System.Text;
using Server;
using Server.Items;
using Server.Network;
using Server.Commands;

namespace Server.Gumps
{
	/// <summary>
	/// [AddSign -- like [AddDoor, for signs. The first menu shows every sign
	/// style (shop, guild, post, bank...) over several pages; pick one, then a
	/// facing button places it via [Add, with the usual target cursor.
	/// </summary>
	public class AddSignGump : Gump
	{
		private const int Columns = 4;
		private const int Rows = 3;
		private const int PerPage = Columns * Rows;
		private const int CellWidth = 115;
		private const int CellHeight = 115;

		private static readonly SignType[] m_Types = (SignType[])Enum.GetValues( typeof( SignType ) );

		private int m_Type;

		public AddSignGump() : this( -1 )
		{
		}

		public void AddBlueBack( int width, int height )
		{
			AddBackground (  0,  0, width-00, height-00, 0xE10 );
			AddBackground (  8,  5, width-16, height-11, 0x053 );
			AddImageTiled ( 15, 14, width-29, height-29, 0xE14 );
			AddAlphaRegion( 15, 14, width-29, height-29 );
		}

		/// <summary>Art for a sign style and facing -- same formula as the Sign item.</summary>
		private static int ArtFor( int type, SignFacing facing )
		{
			return 0xB95 + ( 2 * type ) + (int)facing;
		}

		/// <summary>"ReagentShop" -> "Reagent Shop".</summary>
		private static string Pretty( SignType type )
		{
			string raw = type.ToString();
			StringBuilder sb = new StringBuilder();

			for ( int i = 0; i < raw.Length; ++i )
			{
				if ( i > 0 && Char.IsUpper( raw[i] ) && !Char.IsUpper( raw[i - 1] ) )
					sb.Append( ' ' );

				sb.Append( raw[i] );
			}

			return sb.ToString();
		}

		public AddSignGump( int type ) : base( 50, 40 )
		{
			m_Type = type;

			if ( m_Type >= 0 && m_Type < m_Types.Length )
			{
				// Facing screen: both facings, a button under each, and Back.
				AddPage( 0 );
				AddBlueBack( 260, 210 );

				AddHtml( 20, 20, 220, 20, Center( Pretty( m_Types[m_Type] ) ), false, false );

				AddItem( 45, 50, ArtFor( m_Type, SignFacing.North ) );
				AddButton( 50, 150, 0x2624, 0x2625, 1, GumpButtonType.Reply, 0 );
				AddLabel( 75, 150, 0x481, "North" );

				AddItem( 155, 50, ArtFor( m_Type, SignFacing.West ) );
				AddButton( 150, 150, 0x2624, 0x2625, 2, GumpButtonType.Reply, 0 );
				AddLabel( 175, 150, 0x481, "West" );

				AddButton( 20, 175, 0xFAE, 0xFB0, 3, GumpButtonType.Reply, 0 );
				AddLabel( 55, 176, 0x481, "Back" );
			}
			else
			{
				int pages = ( m_Types.Length + PerPage - 1 ) / PerPage;
				int width = ( Columns * CellWidth ) + 40;
				int height = ( Rows * CellHeight ) + 75;

				AddPage( 0 );
				AddBlueBack( width, height );

				for ( int page = 0; page < pages; ++page )
				{
					AddPage( page + 1 );

					AddHtml( 20, 20, width - 40, 20, Center( String.Format( "Signs - page {0} of {1}", page + 1, pages ) ), false, false );

					for ( int slot = 0; slot < PerPage; ++slot )
					{
						int i = ( page * PerPage ) + slot;

						if ( i >= m_Types.Length )
							break;

						int x = 20 + ( ( slot % Columns ) * CellWidth );
						int y = 45 + ( ( slot / Columns ) * CellHeight );

						AddItem( x + 25, y, ArtFor( i, SignFacing.North ) );
						AddButton( x, y + 85, 0x2624, 0x2625, i + 1, GumpButtonType.Reply, 0 );
						AddLabelCropped( x + 25, y + 85, CellWidth - 30, 20, 0x481, Pretty( m_Types[i] ) );
					}

					if ( page > 0 )
						AddButton( 20, height - 32, 0xFAE, 0xFB0, 0, GumpButtonType.Page, page );

					if ( page < pages - 1 )
						AddButton( width - 52, height - 32, 0xFA5, 0xFA7, 0, GumpButtonType.Page, page + 2 );
				}
			}
		}

		private static string Center( string text )
		{
			return String.Format( "<CENTER><BASEFONT COLOR=#FFFFFF>{0}</BASEFONT></CENTER>", text );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;
			int button = info.ButtonID - 1;

			if ( m_Type == -1 )
			{
				if ( button >= 0 && button < m_Types.Length )
					from.SendGump( new AddSignGump( button ) );
			}
			else
			{
				if ( button == 0 || button == 1 )
				{
					from.SendGump( new AddSignGump( m_Type ) );
					CommandSystem.Handle( from, String.Format( "{0}Add Sign {1} {2}", CommandSystem.Prefix, m_Types[m_Type], (SignFacing) button ) );
				}
				else if ( button == 2 )
				{
					from.SendGump( new AddSignGump() );
				}
			}
		}

		public static void Initialize()
		{
			CommandSystem.Register( "AddSign", AccessLevel.GameMaster, new CommandEventHandler( AddSign_OnCommand ) );
		}

		[Usage( "AddSign" )]
		[Description( "Displays a menu of every sign from which you can interactively add signs." )]
		public static void AddSign_OnCommand( CommandEventArgs e )
		{
			e.Mobile.SendGump( new AddSignGump() );
		}
	}
}
