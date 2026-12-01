using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Targeting;

namespace Server.Custom.LOS
{
	/// <summary>
	/// A marker placed over a static, an item or bare ground that makes that spot
	/// block sight -- and only sight.
	///
	/// The marker itself is invisible to players (staff see it), is not movable and
	/// uses a graphic with no impassable flag, so it changes nothing about walking,
	/// height or item placement. The static underneath keeps its real height. All
	/// the marker does is describe a box that Map.LineOfSight refuses to see
	/// through, via the hook in LOSCore.
	/// </summary>
	public class SightBlocker : Item
	{
		public const int MarkerItemID = 0x1F14; // recall rune -- small, harmless, no impassable flag

		#region Registry

		private static readonly List<SightBlocker> m_All = new List<SightBlocker>();
		private static readonly Dictionary<Map, List<SightBlocker>> m_ByMap = new Dictionary<Map, List<SightBlocker>>();
		private static bool m_Dirty = true;

		/// <summary>Every blocker in the world, in creation order. Used by the gump.</summary>
		public static List<SightBlocker> AllBlockers
		{
			get
			{
				m_All.RemoveAll( delegate( SightBlocker b ) { return b == null || b.Deleted; } );
				return m_All;
			}
		}

		/// <summary>Blockers on one facet. Rebuilt only when something actually changed.</summary>
		public static List<SightBlocker> GetBlockers( Map map )
		{
			if ( map == null )
				return null;

			if ( m_Dirty )
				Rebuild();

			List<SightBlocker> list;

			if ( m_ByMap.TryGetValue( map, out list ) )
				return list;

			return null;
		}

		private static void Rebuild()
		{
			m_Dirty = false;
			m_ByMap.Clear();

			for ( int i = m_All.Count - 1; i >= 0; --i )
			{
				SightBlocker b = m_All[i];

				if ( b == null || b.Deleted )
				{
					m_All.RemoveAt( i );
					continue;
				}

				Map map = b.Map;

				if ( map == null || map == Map.Internal )
					continue;

				List<SightBlocker> list;

				if ( !m_ByMap.TryGetValue( map, out list ) )
				{
					list = new List<SightBlocker>();
					m_ByMap[map] = list;
				}

				list.Add( b );
			}
		}

		/// <summary>Forces the per-facet lists to be rebuilt on the next sight test.</summary>
		public static void Invalidate()
		{
			m_Dirty = true;
		}

		public static int Count
		{
			get { return AllBlockers.Count; }
		}

		#endregion

		private bool m_Active;
		private int m_BlockHeight;
		private int m_BlockWidth;
		private int m_BlockDepth;
		private int m_SourceItemID;
		private string m_Description;
		private Item m_Anchor;

		/// <summary>Off leaves the marker in place but lets sight straight through.</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public bool Active
		{
			get { return m_Active; }
			set { m_Active = value; InvalidateProperties(); }
		}

		/// <summary>
		/// How tall this spot is for sight purposes, in Z units. A wall is about 20.
		/// This is used for sight ONLY -- nothing about the real static changes.
		/// </summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public int BlockHeight
		{
			get { return m_BlockHeight; }
			set { m_BlockHeight = Math.Max( 1, Math.Min( 200, value ) ); InvalidateProperties(); }
		}

		/// <summary>Tiles covered along X, starting at this marker's own tile.</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public int BlockWidth
		{
			get { return m_BlockWidth; }
			set { m_BlockWidth = Math.Max( 1, Math.Min( 100, value ) ); Invalidate(); InvalidateProperties(); }
		}

		/// <summary>Tiles covered along Y, starting at this marker's own tile.</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public int BlockDepth
		{
			get { return m_BlockDepth; }
			set { m_BlockDepth = Math.Max( 1, Math.Min( 100, value ) ); Invalidate(); InvalidateProperties(); }
		}

		/// <summary>Graphic of the static or item this blocker was created from, for the listing.</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public int SourceItemID
		{
			get { return m_SourceItemID; }
			set { m_SourceItemID = value; InvalidateProperties(); }
		}

		/// <summary>Free text shown in the gump, e.g. "east tower wall".</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public string Description
		{
			get { return m_Description; }
			set { m_Description = value; InvalidateProperties(); }
		}

		/// <summary>
		/// The item this blocker was attached to, if it was made from a real item
		/// rather than a static or bare ground. The blocker follows it and is
		/// removed with it.
		/// </summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public Item Anchor
		{
			get { return m_Anchor; }
			set { m_Anchor = value; }
		}

		public int StartX { get { return X; } }
		public int StartY { get { return Y; } }
		public int EndX { get { return X + m_BlockWidth - 1; } }
		public int EndY { get { return Y + m_BlockDepth - 1; } }

		public bool ContainsXY( int x, int y )
		{
			return ( x >= StartX && x <= EndX && y >= StartY && y <= EndY );
		}

		public string SizeString
		{
			get { return String.Format( "{0}x{1}", m_BlockWidth, m_BlockDepth ); }
		}

		[Constructable]
		public SightBlocker() : this( LOSConfig.DefaultBlockHeight )
		{
		}

		[Constructable]
		public SightBlocker( int blockHeight ) : base( MarkerItemID )
		{
			Movable = false;
			Visible = false; // players never see it; staff do
			Hue = 0x481;
			Name = "LOS blocker";

			m_Active = true;
			m_BlockHeight = Math.Max( 1, blockHeight );
			m_BlockWidth = 1;
			m_BlockDepth = 1;
			m_Description = String.Empty;

			m_All.Add( this );
			Invalidate();
		}

		public SightBlocker( Serial serial ) : base( serial )
		{
			m_All.Add( this );
			Invalidate();
		}

		public override void OnLocationChange( Point3D oldLocation )
		{
			base.OnLocationChange( oldLocation );
			Invalidate();
		}

		public override void OnMapChange()
		{
			base.OnMapChange();
			Invalidate();
		}

		public override void OnAfterDelete()
		{
			base.OnAfterDelete();

			m_All.Remove( this );
			Invalidate();
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );

			list.Add( 1060658, "Sight height\t{0}", m_BlockHeight );
			list.Add( 1060659, "Area\t{0}", SizeString );
			list.Add( 1060660, "Active\t{0}", m_Active ? "yes" : "no" );

			if ( !String.IsNullOrEmpty( m_Description ) )
				list.Add( 1060661, "Note\t{0}", m_Description );
		}

		public override void OnSingleClick( Mobile from )
		{
			if ( from.AccessLevel >= AccessLevel.GameMaster )
			{
				LabelTo( from, String.Format( "LOS blocker [{0}] h{1} {2}", m_Active ? "on" : "off", m_BlockHeight, SizeString ) );
				return;
			}

			base.OnSingleClick( from );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from.AccessLevel < AccessLevel.GameMaster )
				return;

			from.CloseGump( typeof( LOSMarkerEditGump ) );
			from.SendGump( new LOSMarkerEditGump( this, 0 ) );
		}

		/// <summary>Flashes the covered tiles so staff can see the footprint in game.</summary>
		public void Preview( Mobile to )
		{
			if ( to == null || Map == null || Map == Map.Internal )
				return;

			int hue = m_Active ? 0 : 0x3E8;

			for ( int x = StartX; x <= EndX; ++x )
			{
				for ( int y = StartY; y <= EndY; ++y )
				{
					Effects.SendLocationEffect( new Point3D( x, y, Z ), Map, 0x376A, 24, 10, hue, 0 );

					if ( m_BlockHeight >= 10 )
						Effects.SendLocationEffect( new Point3D( x, y, Z + m_BlockHeight ), Map, 0x376A, 24, 10, hue, 0 );
				}
			}
		}

		/// <summary>
		/// Builds a blocker from whatever staff clicked: a static tile, a real item
		/// or bare ground. Returns null when the spot already has one.
		/// </summary>
		public static SightBlocker Create( Mobile from, object targeted )
		{
			Point3D loc;
			Map map = from.Map;
			int itemID = 0;
			Item anchor = null;

			if ( targeted is StaticTarget )
			{
				StaticTarget st = (StaticTarget)targeted;

				loc = new Point3D( st.X, st.Y, st.Z );
				itemID = st.ItemID;
			}
			else if ( targeted is LandTarget )
			{
				loc = ( (LandTarget)targeted ).Location;
			}
			else if ( targeted is SightBlocker )
			{
				from.SendMessage( "That is already a line of sight blocker." );
				return null;
			}
			else if ( targeted is Item )
			{
				Item item = (Item)targeted;

				if ( item.Parent != null )
				{
					from.SendMessage( "That item is not on the ground." );
					return null;
				}

				loc = item.GetWorldLocation();
				map = item.Map;
				itemID = item.ItemID;
				anchor = item;
			}
			else if ( targeted is IPoint3D )
			{
				loc = new Point3D( (IPoint3D)targeted );
			}
			else
			{
				from.SendMessage( "You cannot make that block line of sight." );
				return null;
			}

			if ( map == null || map == Map.Internal )
			{
				from.SendMessage( "That is not a valid location." );
				return null;
			}

			SightBlocker existing = Find( map, loc.X, loc.Y );

			if ( existing != null )
			{
				from.SendMessage( "There is already a blocker covering that tile." );
				return null;
			}

			SightBlocker blocker = new SightBlocker( LOSConfig.DefaultBlockHeight );

			blocker.SourceItemID = itemID;
			blocker.Anchor = anchor;
			blocker.MoveToWorld( loc, map );

			Invalidate();

			return blocker;
		}

		/// <summary>The blocker covering a tile, if any.</summary>
		public static SightBlocker Find( Map map, int x, int y )
		{
			List<SightBlocker> list = GetBlockers( map );

			if ( list == null )
				return null;

			for ( int i = 0; i < list.Count; ++i )
			{
				SightBlocker b = list[i];

				if ( b != null && !b.Deleted && b.ContainsXY( x, y ) )
					return b;
			}

			return null;
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version

			writer.Write( (bool) m_Active );
			writer.Write( (int) m_BlockHeight );
			writer.Write( (int) m_BlockWidth );
			writer.Write( (int) m_BlockDepth );
			writer.Write( (int) m_SourceItemID );
			writer.Write( (string) m_Description );
			writer.Write( (Item) m_Anchor );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			m_Active = reader.ReadBool();
			m_BlockHeight = reader.ReadInt();
			m_BlockWidth = reader.ReadInt();
			m_BlockDepth = reader.ReadInt();
			m_SourceItemID = reader.ReadInt();
			m_Description = reader.ReadString();
			m_Anchor = reader.ReadItem();

			if ( m_BlockWidth < 1 )
				m_BlockWidth = 1;

			if ( m_BlockDepth < 1 )
				m_BlockDepth = 1;

			if ( m_BlockHeight < 1 )
				m_BlockHeight = LOSConfig.DefaultBlockHeight;

			if ( m_Description == null )
				m_Description = String.Empty;

			Visible = false;
			Movable = false;

			Invalidate();

			// An anchored blocker dies with the item it was attached to.
			if ( m_Anchor != null )
				Timer.DelayCall( TimeSpan.Zero, new TimerCallback( CheckAnchor ) );
		}

		private void CheckAnchor()
		{
			if ( Deleted )
				return;

			if ( m_Anchor == null )
				return;

			if ( m_Anchor.Deleted )
			{
				Delete();
				return;
			}

			// Follow the item if it was moved since the last save.
			Point3D loc = m_Anchor.GetWorldLocation();

			if ( m_Anchor.Map != null && m_Anchor.Map != Map.Internal && ( m_Anchor.Map != Map || loc != Location ) )
				MoveToWorld( loc, m_Anchor.Map );
		}
	}
}
