using System;
using Server;
using Server.Network;

namespace Server.Items
{
	/// <summary>
	/// [add trashcan -- a hue 1154 barrel with a barrel lid sitting on top.
	/// Double-click either part to open the barrel (one shared container), or
	/// drop items onto either part. 30-60 seconds after something is thrown in,
	/// the trashcan eats everything inside: the lid emotes a burp overhead and
	/// everyone nearby hears it.
	/// </summary>
	public static class TrashCanConfig
	{
		public const int Hue = 1154;
		public const int BarrelID = 0xE77;
		public const int LidID = 0x1DB8;
		public const int BurpSound = 0x41D;	// male burp emote sound
		public static readonly int[] EmoteHues = new int[] { 57, 68, 76 };	// one picked at random per burp

		public static readonly TimeSpan MinDelay = TimeSpan.FromSeconds( 30.0 );
		public static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds( 60.0 );

		public static readonly string[] Emotes = new string[]
		{
			"*Burp!*",
			"*BUUUUURP!*",
			"*Hic... Burp!*"
		};
	}

	public class TrashCan : Container
	{
		private TrashCanLid m_Lid;
		private Timer m_Timer;

		[CommandProperty( AccessLevel.GameMaster )]
		public TrashCanLid Lid { get { return m_Lid; } }

		public override int DefaultMaxWeight { get { return 0; } } // 0 = no weight limit

		public override bool IsDecoContainer { get { return false; } }

		[Constructable]
		public TrashCan() : base( TrashCanConfig.BarrelID )
		{
			Name = "a trashcan";
			Hue = TrashCanConfig.Hue;
			Movable = false;
		}

		public TrashCan( Serial serial ) : base( serial )
		{
		}

		// --- Dropping in -------------------------------------------------

		public override bool OnDragDrop( Mobile from, Item dropped )
		{
			if ( !base.OnDragDrop( from, dropped ) )
				return false;

			OnTrashAdded( from );
			return true;
		}

		public override bool OnDragDropInto( Mobile from, Item item, Point3D p )
		{
			if ( !base.OnDragDropInto( from, item, p ) )
				return false;

			OnTrashAdded( from );
			return true;
		}

		/// <summary>Called by the lid when an item is dropped on it.</summary>
		public bool DropFromLid( Mobile from, Item dropped )
		{
			if ( !TryDropItem( from, dropped, true ) )
				return false;

			OnTrashAdded( from );
			return true;
		}

		private void OnTrashAdded( Mobile from )
		{
			from.SendMessage( "The trashcan will eat that soon." );

			// The first item starts the countdown; later ones are eaten with it.
			if ( m_Timer == null || !m_Timer.Running )
				StartTimer();
		}

		private void StartTimer()
		{
			if ( m_Timer != null )
				m_Timer.Stop();

			double min = TrashCanConfig.MinDelay.TotalSeconds;
			double max = TrashCanConfig.MaxDelay.TotalSeconds;
			TimeSpan delay = TimeSpan.FromSeconds( min + ( Utility.RandomDouble() * ( max - min ) ) );

			m_Timer = Timer.DelayCall( delay, new TimerCallback( Eat ) );
		}

		/// <summary>Deletes everything inside, then burps for everyone nearby.</summary>
		public void Eat()
		{
			if ( m_Timer != null )
				m_Timer.Stop();

			m_Timer = null;

			if ( Deleted || Items.Count == 0 )
				return;

			for ( int i = Items.Count - 1; i >= 0; --i )
			{
				if ( i < Items.Count )
					Items[i].Delete();
			}

			string emote = TrashCanConfig.Emotes[Utility.Random( TrashCanConfig.Emotes.Length )];

			// The emote shows over the lid, the top of the trashcan.
			Item speaker = ( m_Lid != null && !m_Lid.Deleted && m_Lid.Map == Map ) ? (Item)m_Lid : (Item)this;

			int hue = TrashCanConfig.EmoteHues[Utility.Random( TrashCanConfig.EmoteHues.Length )];

			speaker.PublicOverheadMessage( MessageType.Emote, hue, false, emote );
			Effects.PlaySound( GetWorldLocation(), Map, TrashCanConfig.BurpSound );
		}

		// --- The lid -----------------------------------------------------

		/// <summary>Where the lid sits: on top of the barrel art.</summary>
		private Point3D LidLocation
		{
			get
			{
				int height = TileData.ItemTable[ItemID & TileData.MaxItemValue].CalcHeight;
				return new Point3D( X, Y, Z + height );
			}
		}

		private void PlaceLid()
		{
			if ( Deleted || Map == null || Map == Map.Internal || Parent != null )
				return;

			if ( m_Lid == null || m_Lid.Deleted )
				m_Lid = new TrashCanLid( this );

			m_Lid.Hue = Hue;
			m_Lid.MoveToWorld( LidLocation, Map );
		}

		public override void OnMapChange()
		{
			base.OnMapChange();
			PlaceLid();
		}

		public override void OnLocationChange( Point3D oldLocation )
		{
			base.OnLocationChange( oldLocation );
			PlaceLid();
		}

		public override void OnAfterDelete()
		{
			base.OnAfterDelete();

			if ( m_Timer != null )
				m_Timer.Stop();

			if ( m_Lid != null && !m_Lid.Deleted )
				m_Lid.Delete();
		}

		// --- Saving ------------------------------------------------------

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version

			writer.Write( m_Lid );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			m_Lid = reader.ReadItem() as TrashCanLid;

			// Anything left inside over a restart gets eaten on a fresh countdown.
			if ( Items.Count > 0 )
				Timer.DelayCall( TimeSpan.Zero, new TimerCallback( StartTimer ) );
		}
	}

	public class TrashCanLid : Item
	{
		private TrashCan m_Can;

		[CommandProperty( AccessLevel.GameMaster )]
		public TrashCan Can { get { return m_Can; } }

		public TrashCanLid( TrashCan can ) : base( TrashCanConfig.LidID )
		{
			m_Can = can;

			Name = "a trashcan lid";
			Hue = TrashCanConfig.Hue;
			Movable = false;
			Weight = 0;
		}

		public TrashCanLid( Serial serial ) : base( serial )
		{
		}

		/// <summary>Opens the barrel's container: the same gump as the barrel.</summary>
		public override void OnDoubleClick( Mobile from )
		{
			if ( m_Can != null && !m_Can.Deleted )
				m_Can.OnDoubleClick( from );
		}

		public override bool OnDragDrop( Mobile from, Item dropped )
		{
			if ( m_Can == null || m_Can.Deleted )
				return false;

			return m_Can.DropFromLid( from, dropped );
		}

		public override void OnAfterDelete()
		{
			base.OnAfterDelete();

			// Deleting the lid takes the barrel with it, so staff can remove
			// the whole trashcan by targeting either part.
			if ( m_Can != null && !m_Can.Deleted )
				m_Can.Delete();
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version

			writer.Write( m_Can );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			m_Can = reader.ReadItem() as TrashCan;

			if ( m_Can == null )
				Timer.DelayCall( TimeSpan.Zero, new TimerCallback( Delete ) );
		}
	}
}
