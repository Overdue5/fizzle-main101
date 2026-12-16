using System;
using System.Collections.Generic;
using Server;

namespace Server.Events
{
	/* Fizzle: arena stone wall for the 1v1 event.
	 *
	 *   [add arenawall   places one stone wall tile (place as many as the arena needs)
	 *
	 * It stands between the two fighters while they're stoned for the
	 * countdown. When the countdown hits 0 every arena wall drops (it is moved
	 * off the map), and when the fight is over (someone dies or leaves) it comes
	 * back exactly where it stood. It is also put back when the event ends and
	 * after a restart.
	 */
	public class ArenaWall : Item
	{
		public const int WallItemID = 0x82;	// same art as the Wall of Stone spell

		private static List<ArenaWall> m_Walls = new List<ArenaWall>();

		private Point3D m_Home;
		private Map m_HomeMap;
		private bool m_Down;

		[CommandProperty( AccessLevel.GameMaster )]
		public bool Down { get { return m_Down; } }

		[Constructable]
		public ArenaWall() : base( WallItemID )
		{
			Name = "arena stone wall";
			Movable = false;

			m_Walls.Add( this );
		}

		public ArenaWall( Serial serial ) : base( serial )
		{
			m_Walls.Add( this );
		}

		/// <summary>Every arena wall drops out of the way.</summary>
		public static void OpenAll()
		{
			foreach ( ArenaWall wall in new List<ArenaWall>( m_Walls ) )
				wall.Lower();
		}

		/// <summary>Every arena wall comes back up where it stood.</summary>
		public static void CloseAll()
		{
			foreach ( ArenaWall wall in new List<ArenaWall>( m_Walls ) )
				wall.Raise();
		}

		public void Lower()
		{
			if ( Deleted || m_Down || Map == null || Map == Map.Internal )
				return;

			m_Home = Location;
			m_HomeMap = Map;
			m_Down = true;

			Effects.PlaySound( Location, Map, 0x1F6 );	// Wall of Stone sound
			Internalize();
		}

		public void Raise()
		{
			if ( Deleted || !m_Down )
				return;

			m_Down = false;

			if ( m_HomeMap != null && m_HomeMap != Map.Internal )
			{
				MoveToWorld( m_Home, m_HomeMap );
				Effects.PlaySound( m_Home, m_HomeMap, 0x1F6 );
			}
		}

		public override void OnAfterDelete()
		{
			base.OnAfterDelete();
			m_Walls.Remove( this );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version

			writer.Write( m_Down );
			writer.Write( m_Home );
			writer.Write( m_HomeMap );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			m_Down = reader.ReadBool();
			m_Home = reader.ReadPoint3D();
			m_HomeMap = reader.ReadMap();

			// No event survives a restart: a wall saved while down goes back up.
			if ( m_Down )
				Timer.DelayCall( TimeSpan.Zero, new TimerCallback( Raise ) );
		}
	}
}
