using System;
using Server;
using Server.Gumps;
using Server.Network;

namespace Server.Items
{
	/* Fizzle: veteran clothing (ported from the Sphere t_Vetaran_cloth script).
	 *
	 * One piece of clothing that can be any of 56 styles.
	 *  - Soulbound: the first player to wear it owns it forever. After that only
	 *    they can wear it, lift it, change it, trade it or be given it. Staff are
	 *    exempt and can unbind it with [set Owner null.
	 *  - Single-click shows "(soulbound)" instead of "(blessed)".
	 *  - Double-click opens the Veteran Clothes window: a preview, Equip and
	 *    Change Style (a picture grid of every style on two tabs).
	 *  - Can't be changed while worn. Blessed, never wears out, can't be cut up.
	 *  - Can only be dyed with the veteran dye tubs.
	 *
	 *   [add veteranclothing            a veteran robe
	 *   [add veteranclothing "Kilt"     any style by its name in the list
	 */
	public class VeteranClothing : BaseClothing
	{
		public const int BoundHue = 49;
		public const int AbortHue = 0x7A1;

		public class Style
		{
			public readonly string Name;
			public readonly int ItemID;
			public readonly Layer Layer;

			public Style( string name, int itemID, Layer layer )
			{
				Name = name; ItemID = itemID; Layer = layer;
			}
		}

		// Item IDs and layers checked against the client's tiledata.
		public static readonly Style[] Page1 = new Style[]
		{
			new Style( "Skirt",          0x1516, Layer.OuterLegs ),
			new Style( "Robe",           0x1F03, Layer.OuterTorso ),
			new Style( "Bandana",        0x1540, Layer.Helm ),
			new Style( "Tricorne Hat",   0x171B, Layer.Helm ),
			new Style( "Skullcap",       0x1544, Layer.Helm ),
			new Style( "Feathered Hat",  0x171A, Layer.Helm ),
			new Style( "Wizard's Hat",   0x1718, Layer.Helm ),
			new Style( "Tall Straw Hat", 0x1716, Layer.Helm ),
			new Style( "Straw Hat",      0x1717, Layer.Helm ),
			new Style( "Cap",            0x1715, Layer.Helm ),
			new Style( "Wide-Brim Hat",  0x1714, Layer.Helm ),
			new Style( "Floppy Hat",     0x1713, Layer.Helm ),
			new Style( "Jester Hat",     0x171C, Layer.Helm ),
			new Style( "Jester Suit",    0x1F9F, Layer.MiddleTorso ),
			new Style( "Tunic",          0x1FA1, Layer.MiddleTorso ),
			new Style( "Doublet",        0x1F7B, Layer.MiddleTorso ),
			new Style( "Cloak",          0x1515, Layer.Cloak ),
			new Style( "Half Apron",     0x153B, Layer.Waist ),
			new Style( "Kilt",           0x1537, Layer.OuterLegs ),
			new Style( "Plain Dress",    0x1F01, Layer.OuterTorso ),
			new Style( "Fancy Dress",    0x1F00, Layer.OuterTorso ),
			new Style( "Long Pants",     0x1539, Layer.Pants ),
			new Style( "Short Pants",    0x152E, Layer.Pants ),
			new Style( "Fancy Shirt",    0x1EFD, Layer.Shirt ),
			new Style( "Shirt",          0x1517, Layer.Shirt ),
			new Style( "Deer Mask",      0x1547, Layer.Helm ),
			new Style( "Bear Mask",      0x1545, Layer.Helm ),
			new Style( "Deathshroud",    0x204E, Layer.OuterTorso ),
			new Style( "Body Sash",      0x1541, Layer.MiddleTorso ),
			new Style( "Tribal Mask",    0x154B, Layer.Helm ),
			new Style( "Tribal Mask 2",  0x1549, Layer.Helm ),
			new Style( "Boots",          0x170B, Layer.Shoes ),
			new Style( "Sandals",        0x170D, Layer.Shoes ),
			new Style( "Shoes",          0x170F, Layer.Shoes ),
			new Style( "Thigh Boots",    0x1711, Layer.Shoes ),
			new Style( "Surcoat",        0x1FFD, Layer.MiddleTorso ),
		};

		public static readonly Style[] Page2 = new Style[]
		{
			new Style( "Elven Robe",        0x2FB9, Layer.OuterTorso ),
			new Style( "Female Elven Robe", 0x2FBA, Layer.OuterTorso ),
			new Style( "Elven Pants",       0x2FC3, Layer.Pants ),
			new Style( "Elven Boots",       0x2FC4, Layer.Shoes ),
			new Style( "Checkered Shirt",   0x25EA, Layer.Shirt ),
			new Style( "Kimono",            0x2782, Layer.OuterTorso ),
			new Style( "Female Kimono",     0x2783, Layer.OuterTorso ),
			new Style( "Kamishimo",         0x2799, Layer.OuterTorso ),
			new Style( "Kasa",              0x2798, Layer.Helm ),
			new Style( "Hakama",            0x279A, Layer.OuterLegs ),
			new Style( "Vest",              0x27EC, Layer.MiddleTorso ),	// the Jin-Baori art
			new Style( "Tattsuke-Hakama",   0x279B, Layer.Pants ),
			new Style( "Hakama-Shita",      0x279C, Layer.OuterTorso ),
			new Style( "Obi",               0x27A0, Layer.Waist ),
			new Style( "Bonnet",            0x1719, Layer.Helm ),
			new Style( "Orc Mask",          0x141B, Layer.Helm ),
			new Style( "Warrior Sandals",   0x27E1, Layer.Shoes ),
			new Style( "Warrior Boots",     0x2797, Layer.Shoes ),
			new Style( "Full Apron",        0x153D, Layer.MiddleTorso ),
			new Style( "Cloak of Humility", 0x2B04, Layer.Cloak ),	// unnamed cloak art in tiledata; change if it looks wrong
		};

		private Mobile m_Owner;

		[CommandProperty( AccessLevel.GameMaster )]
		public Mobile Owner
		{
			get { return m_Owner; }
			set { m_Owner = value; InvalidateProperties(); }
		}

		[Constructable]
		public VeteranClothing() : this( "Robe" )
		{
		}

		[Constructable]
		public VeteranClothing( string style ) : base( 0x1F03, Layer.OuterTorso )
		{
			LootType = LootType.Blessed;
			Weight = 1.0;

			Style s = Find( style );
			ApplyStyle( s != null ? s : Page1[1] );
		}

		public VeteranClothing( Serial serial ) : base( serial )
		{
		}

		public static Style Find( string name )
		{
			if ( name == null )
				return null;

			foreach ( Style s in Page1 )
				if ( Insensitive.Equals( s.Name, name ) )
					return s;

			foreach ( Style s in Page2 )
				if ( Insensitive.Equals( s.Name, name ) )
					return s;

			return null;
		}

		public void ApplyStyle( Style s )
		{
			ItemID = s.ItemID;
			Layer = s.Layer;
			Name = "Veteran " + s.Name;
		}

		public bool IsWorn { get { return Parent is Mobile; } }

		public bool IsBound { get { return m_Owner != null && !m_Owner.Deleted; } }

		/// <summary>Staff, the owner, or anyone while it's unbound.</summary>
		public bool IsOwnerOrFree( Mobile from )
		{
			return from.AccessLevel > AccessLevel.Player || !IsBound || m_Owner == from;
		}

		private void Refuse( Mobile from )
		{
			from.SendMessage( 0x22, "This is soulbound to {0}.", m_Owner.Name );
		}

		// "(soulbound)" takes the place of "(blessed)" on click and in the tooltip.
		public override bool DisplayLootType { get { return false; } }

		public override void OnSingleClick( Mobile from )
		{
			LabelTo( from, "(soulbound)" );
			base.OnSingleClick( from );
		}

		public override void AddNameProperties( ObjectPropertyList list )
		{
			base.AddNameProperties( list );
			list.Add( "(soulbound)" );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( !IsOwnerOrFree( from ) )
			{
				Refuse( from );
				return;
			}

			if ( !IsChildOf( from.Backpack ) && !IsWorn && !from.InRange( GetWorldLocation(), 2 ) )
			{
				from.SendLocalizedMessage( 500446 ); // That is too far away.
				return;
			}

			from.CloseGump( typeof( VeteranClothingGump ) );
			from.CloseGump( typeof( VeteranStyleGump ) );
			from.SendGump( new VeteranClothingGump( this ) );
		}

		public override bool OnDragLift( Mobile from )
		{
			if ( !IsOwnerOrFree( from ) )
			{
				Refuse( from );
				return false;
			}

			return base.OnDragLift( from );
		}

		public override bool AllowSecureTrade( Mobile from, Mobile to, Mobile newOwner, bool accepted )
		{
			if ( IsBound && to != null && to != m_Owner && to.AccessLevel == AccessLevel.Player )
			{
				from.SendMessage( 0x22, "Soulbound clothing cannot be traded." );
				return false;
			}

			return base.AllowSecureTrade( from, to, newOwner, accepted );
		}

		public override bool OnDroppedToMobile( Mobile from, Mobile target )
		{
			if ( IsBound && target != m_Owner && target.Player && from.AccessLevel == AccessLevel.Player )
			{
				from.SendMessage( 0x22, "Soulbound clothing cannot be given away." );
				return false;
			}

			return base.OnDroppedToMobile( from, target );
		}

		/// <summary>Wearing it binds it to the wearer forever.</summary>
		public override void OnAdded( object parent )
		{
			base.OnAdded( parent );

			Mobile m = parent as Mobile;

			if ( m != null && m.Player && m.AccessLevel == AccessLevel.Player && !IsBound )
			{
				m_Owner = m;
				InvalidateProperties();
				m.SendMessage( BoundHue, "This veteran clothing is now soulbound to you." );
			}
		}

		public override bool CanEquip( Mobile from )
		{
			if ( !IsOwnerOrFree( from ) )
			{
				Refuse( from );
				return false;
			}

			return base.CanEquip( from );
		}

		// Never wears out (absorbs like normal clothing, no durability loss).
		public override int OnHit( BaseWeapon weapon, int damageTaken )
		{
			damageTaken -= Utility.RandomMinMax( 1, 4 );
			return damageTaken < 0 ? 0 : damageTaken;
		}

		/// <summary>Only the veteran dye tubs can colour it (and only its owner, once it's bound).</summary>
		public override bool Dye( Mobile from, DyeTub sender )
		{
			if ( !( sender is VeteranDyeTub ) )
			{
				from.SendMessage( "Veteran clothing can only be dyed with a veteran dye tub." );
				return false;
			}

			if ( !IsOwnerOrFree( from ) )
			{
				Refuse( from );
				return false;
			}

			return base.Dye( from, sender );
		}

		public override bool Scissor( Mobile from, Scissors scissors )
		{
			from.SendMessage( "You can't cut up veteran clothing." );
			return false;
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version

			writer.Write( m_Owner );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			m_Owner = reader.ReadMobile();
		}
	}


	/// <summary>
	/// Shared look for the veteran clothing windows: dark stone frame,
	/// see-through black inside, normal gump font (labels), one thin line under
	/// the title. Colours: gold title and current choice, white text, grey notes.
	/// </summary>
	public static class VeteranGumpStyle
	{
		public const int Frame = 9270;		// dark stone frame
		public const int Inner = 2624;		// black fill
		public const int Box = 2620;		// dark framed box (preview only)
		public const int LineArt = 9357;	// thin silver line

		// Label hues (the client shows hue + 1).
		public const int Gold = 52;
		public const int White = 1152;
		public const int Grey = 2401;
		public const int Green = 67;
		public const int Red = 37;

		public static void Window( Gump g, int w, int h, string title )
		{
			g.AddBackground( 0, 0, w, h, Frame );
			g.AddImageTiled( 10, 10, w - 20, h - 20, Inner );
			g.AddAlphaRegion( 10, 10, w - 20, h - 20 );

			Centered( g, 0, 20, w, title, Gold );
			g.AddImageTiled( 25, 44, w - 50, 1, LineArt );
		}

		/// <summary>Roughly centred label (the gump font averages ~7 px a character).</summary>
		public static void Centered( Gump g, int x, int y, int w, string text, int hue )
		{
			g.AddLabel( x + Math.Max( 0, ( w - text.Length * 7 ) / 2 ), y, hue, text );
		}

		/// <summary>Item art centred in a box (uses the art's real bounds).</summary>
		public static void CenteredItem( Gump g, int x, int y, int w, int h, int itemID, int hue )
		{
			Rectangle2D b = ItemBounds.Table[itemID & 0x3FFF];

			int dx = x + ( w - b.Width ) / 2 - b.X;
			int dy = ( b.Height > h ) ? y - b.Y : y + ( h - b.Height ) / 2 - b.Y;

			g.AddItem( dx, dy, itemID, hue );
		}

		/// <summary>Arrow button with a label beside it.</summary>
		public static void Button( Gump g, int x, int y, int id, string label, int hue )
		{
			g.AddButton( x, y, 4005, 4007, id, GumpButtonType.Reply, 0 );
			g.AddLabel( x + 34, y + 2, hue, label );
		}
	}

	/// <summary>Main window: the piece, who it's bound to, Equip and Change Style.</summary>
	public class VeteranClothingGump : Gump
	{
		private const int Width = 330, Height = 220;
		private const int ButtonEquip = 1, ButtonStyle = 2;

		private VeteranClothing m_Item;

		public VeteranClothingGump( VeteranClothing item ) : base( 60, 60 )
		{
			m_Item = item;

			VeteranGumpStyle.Window( this, Width, Height, "Veteran Clothes" );

			// The piece, in its own colour
			AddBackground( 25, 58, 100, 100, VeteranGumpStyle.Box );
			VeteranGumpStyle.CenteredItem( this, 33, 66, 84, 84, item.ItemID, item.Hue );

			int x = 145;

			AddLabel( x, 62, VeteranGumpStyle.White, item.Name );
			AddLabel( x, 84, VeteranGumpStyle.Grey, item.Hue == 0 ? "No colour" : "Colour " + item.Hue );

			if ( item.IsBound )
			{
				AddLabel( x, 112, VeteranGumpStyle.Grey, "Soulbound to" );
				AddLabel( x, 132, VeteranGumpStyle.Green, item.Owner.Name );
			}
			else
			{
				AddLabel( x, 112, VeteranGumpStyle.Gold, "Not bound yet." );
				AddLabel( x, 132, VeteranGumpStyle.Grey, "Soulbound once worn." );
			}

			if ( item.IsWorn )
			{
				AddLabel( 25, 178, VeteranGumpStyle.Red, "Take it off to change it." );
			}
			else
			{
				VeteranGumpStyle.Button( this, 25, 176, ButtonEquip, "Equip", VeteranGumpStyle.White );
				VeteranGumpStyle.Button( this, 145, 176, ButtonStyle, "Change Style", VeteranGumpStyle.White );
			}
		}

		public static bool CanUse( Mobile from, VeteranClothing item )
		{
			if ( item == null || item.Deleted )
				return false;

			if ( !item.IsOwnerOrFree( from ) )
			{
				from.SendMessage( 0x22, "This does not belong to you." );
				return false;
			}

			return item.IsChildOf( from.Backpack ) || item.Parent == from || from.InRange( item.GetWorldLocation(), 2 );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;

			if ( info.ButtonID == 0 || !CanUse( from, m_Item ) )
				return;

			if ( m_Item.IsWorn )
			{
				from.SendMessage( "You cannot change this while it's equipped." );
				return;
			}

			if ( info.ButtonID == ButtonEquip )
			{
				if ( from.FindItemOnLayer( m_Item.Layer ) != null )
					from.SendMessage( "You are already wearing something there." );
				else if ( m_Item.CanEquip( from ) )
					from.EquipItem( m_Item );
			}
			else if ( info.ButtonID == ButtonStyle )
			{
				from.SendGump( new VeteranStyleGump( m_Item, 1 ) );
			}
		}
	}

	/// <summary>
	/// Style picker: a plain list of names in three columns (gem button, name;
	/// the current style in gold) beside a preview of the piece as it is now.
	/// Two tabs: Classic (36) and Elven & Samurai (20).
	/// </summary>
	public class VeteranStyleGump : Gump
	{
		private const int Rows = 12, ColW = 150, RowH = 22;
		private const int ListX = 25, ListY = 92;
		private const int PreviewX = ListX + 3 * ColW + 10;
		private const int Width = PreviewX + 130, Height = ListY + Rows * RowH + 60;
		private const int TabClassic = 1, TabEastern = 2, ButtonBack = 3;
		private const int StyleBase = 100;

		private VeteranClothing m_Item;
		private int m_Tab;

		public VeteranStyleGump( VeteranClothing item, int tab ) : base( 40, 40 )
		{
			m_Item = item;
			m_Tab = tab;

			VeteranGumpStyle.Window( this, Width, Height, "Change Style" );

			Tab( ListX, TabClassic, "Classic", tab == 1 );
			Tab( ListX + 150, TabEastern, "Elven & Samurai", tab == 2 );

			VeteranClothing.Style[] styles = ( tab == 1 ) ? VeteranClothing.Page1 : VeteranClothing.Page2;

			for ( int i = 0; i < styles.Length; ++i )
			{
				int x = ListX + ( i / Rows ) * ColW;
				int y = ListY + ( i % Rows ) * RowH;
				bool current = ( styles[i].ItemID == item.ItemID );

				AddButton( x, y + 3, 1209, 1210, StyleBase + i, GumpButtonType.Reply, 0 );
				AddLabel( x + 20, y, current ? VeteranGumpStyle.Gold : VeteranGumpStyle.White, styles[i].Name );
			}

			// Preview of the piece as it is now
			AddBackground( PreviewX, ListY, 110, 110, VeteranGumpStyle.Box );
			VeteranGumpStyle.CenteredItem( this, PreviewX + 8, ListY + 8, 94, 94, item.ItemID, item.Hue );
			VeteranGumpStyle.Centered( this, PreviewX, ListY + 118, 110, "Current", VeteranGumpStyle.Grey );

			VeteranGumpStyle.Button( this, ListX, Height - 42, ButtonBack, "Back", VeteranGumpStyle.White );
		}

		private void Tab( int x, int id, string label, bool active )
		{
			AddButton( x, 56, active ? 4006 : 4005, 4007, id, GumpButtonType.Reply, 0 );
			AddLabel( x + 34, 58, active ? VeteranGumpStyle.Gold : VeteranGumpStyle.Grey, label );
		}

		public override void OnResponse( NetState sender, RelayInfo info )
		{
			Mobile from = sender.Mobile;
			int id = info.ButtonID;

			if ( id == 0 || !VeteranClothingGump.CanUse( from, m_Item ) )
				return;

			if ( id == ButtonBack )
			{
				from.SendGump( new VeteranClothingGump( m_Item ) );
				return;
			}

			if ( id == TabClassic || id == TabEastern )
			{
				from.SendGump( new VeteranStyleGump( m_Item, id ) );
				return;
			}

			if ( m_Item.IsWorn )
			{
				from.SendMessage( "You cannot change this while it's equipped." );
				return;
			}

			VeteranClothing.Style[] styles = ( m_Tab == 1 ) ? VeteranClothing.Page1 : VeteranClothing.Page2;
			int index = id - StyleBase;

			if ( index < 0 || index >= styles.Length )
				return;

			m_Item.ApplyStyle( styles[index] );
			from.PlaySound( 0x48 );	// cloth rustle
			from.SendGump( new VeteranStyleGump( m_Item, m_Tab ) );
		}
	}
}
