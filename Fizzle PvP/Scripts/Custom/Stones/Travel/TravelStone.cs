using System;
using System.Collections.Generic;
using Server;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Items
{
	public enum TravelSection
	{
		GuardedTowns,
		UnguardedTowns,
		Dungeons,
		SpecialPlaces
	}

	/// <summary>One place the stone can send someone.</summary>
	public class TravelDestination
	{
		private string m_Name;
		private Point3D m_Location;
		private Map m_Map;
		private TravelSection m_Section;
		private int m_Cost;

		public string Name{ get{ return m_Name; } }
		public Point3D Location{ get{ return m_Location; } }
		public Map Map{ get{ return m_Map; } }
		public TravelSection Section{ get{ return m_Section; } }

		/// <summary>Price for this one place, or -1 to use the section's price.</summary>
		public int Cost{ get{ return m_Cost; } }

		public TravelDestination( string name, TravelSection section, int x, int y, int z )
			: this( name, section, new Point3D( x, y, z ), Map.Felucca, -1 )
		{
		}

		public TravelDestination( string name, TravelSection section, int x, int y, int z, int cost )
			: this( name, section, new Point3D( x, y, z ), Map.Felucca, cost )
		{
		}

		public TravelDestination( string name, TravelSection section, Point3D location, Map map, int cost )
		{
			m_Name = name;
			m_Section = section;
			m_Location = location;
			m_Map = map;
			m_Cost = cost;
		}
	}

	/// <summary>
	/// A travel stone. Double-click for a gump of destinations grouped into
	/// guarded towns, unguarded towns, dungeons and special places; picking one
	/// starts a countdown, and the gold is only taken if the countdown finishes.
	///
	/// The countdown is interruptible on purpose -- take damage or wander more
	/// than a few tiles from where you started and the trip is off. That is what
	/// keeps it from being an escape hatch in a fight.
	///
	/// Add one in game with:  [add travelstone
	/// </summary>
	public class TravelStone : Item
	{
		/// <summary>
		/// Every destination the stone offers. Coordinates come from
		/// Data/Locations/felucca.xml, which is what [go uses, so they are all
		/// known-good spots rather than guesses at a map.
		/// </summary>
		private static readonly TravelDestination[] m_Destinations = new TravelDestination[]
			{
				// ---- Guarded towns -------------------------------------------------
				new TravelDestination( "Britain",			TravelSection.GuardedTowns,		1475, 1645, 20 ),
				new TravelDestination( "Cove",				TravelSection.GuardedTowns,		2285, 1209,  0 ),
				new TravelDestination( "Jhelom",			TravelSection.GuardedTowns,		1414, 3816,  0 ),
				new TravelDestination( "Magincia",			TravelSection.GuardedTowns,		3730, 2161, 20 ),
				new TravelDestination( "Moonglow",			TravelSection.GuardedTowns,		4442, 1122,  5 ),
				new TravelDestination( "Nujel'm",			TravelSection.GuardedTowns,		3572, 1211,  0 ),
				new TravelDestination( "Skara Brae",		TravelSection.GuardedTowns,		 601, 2171,  0 ),
				new TravelDestination( "Trinsic",			TravelSection.GuardedTowns,		1927, 2779,  0 ),
				new TravelDestination( "Vesper",			TravelSection.GuardedTowns,		2882,  788,  0 ),
				new TravelDestination( "Yew",				TravelSection.GuardedTowns,		 535,  992,  0 ),

				// ---- Unguarded towns -----------------------------------------------
				new TravelDestination( "Buccaneer's Den",	TravelSection.UnguardedTowns,	2736, 2166,  0 ),
				new TravelDestination( "Delucia",			TravelSection.UnguardedTowns,	5228, 3978, 37 ),
				new TravelDestination( "Minoc",				TravelSection.UnguardedTowns,	2475,  417, 15 ),
				new TravelDestination( "Ocllo",				TravelSection.UnguardedTowns,	3650, 2516,  0 ),
				new TravelDestination( "Papua",				TravelSection.UnguardedTowns,	5730, 3208, -4 ),
				new TravelDestination( "Serpent's Hold",	TravelSection.UnguardedTowns,	3023, 3417, 15 ),
				new TravelDestination( "Wind",				TravelSection.UnguardedTowns,	5223,  189,  5 ),
				new TravelDestination( "Wind Entrance",		TravelSection.UnguardedTowns,	1362,  896,  0 ),

				// ---- Dungeons ------------------------------------------------------
				new TravelDestination( "Covetous",			TravelSection.Dungeons,			2499,  919,  0 ),
				new TravelDestination( "Deceit",			TravelSection.Dungeons,			4111,  432,  5 ),
				new TravelDestination( "Despise",			TravelSection.Dungeons,			1298, 1080,  0 ),
				new TravelDestination( "Destard",			TravelSection.Dungeons,			1176, 2637,  0 ),
				new TravelDestination( "Fire",				TravelSection.Dungeons,			2923, 3407,  8 ),
				new TravelDestination( "Hythloth",			TravelSection.Dungeons,			4721, 3822,  0 ),
				new TravelDestination( "Ice",				TravelSection.Dungeons,			1999,   81,  4 ),
				new TravelDestination( "Khaldun",			TravelSection.Dungeons,			6009, 3775, 19 ),
				new TravelDestination( "Orc Cave",			TravelSection.Dungeons,			1019, 1431,  0 ),
				new TravelDestination( "Shame",				TravelSection.Dungeons,			 514, 1561,  0 ),
				new TravelDestination( "Solen Hives",		TravelSection.Dungeons,			 729, 1451,  0 ),
				new TravelDestination( "Terathan Keep",		TravelSection.Dungeons,			5451, 3143, -60 ),
				new TravelDestination( "Wrong",				TravelSection.Dungeons,			2043,  238, 10 ),

				// ---- Special places ------------------------------------------------
				new TravelDestination( "Shrine of Chaos",		TravelSection.SpecialPlaces,	1456,  854,  0 ),
				new TravelDestination( "Shrine of Compassion",	TravelSection.SpecialPlaces,	1856,  872, -1 ),
				new TravelDestination( "Shrine of Honesty",		TravelSection.SpecialPlaces,	4217,  564, 36 ),
				new TravelDestination( "Shrine of Honor",		TravelSection.SpecialPlaces,	1730, 3528,  3 ),
				new TravelDestination( "Shrine of Humility",	TravelSection.SpecialPlaces,	4276, 3699,  0 ),
				new TravelDestination( "Shrine of Justice",		TravelSection.SpecialPlaces,	1301,  639, 16 ),
				new TravelDestination( "Shrine of Sacrifice",	TravelSection.SpecialPlaces,	3355,  299,  9 ),
				new TravelDestination( "Shrine of Spirituality",TravelSection.SpecialPlaces,	1589, 2485,  5 ),
				new TravelDestination( "Shrine of Valor",		TravelSection.SpecialPlaces,	2496, 3932,  0 ),
				new TravelDestination( "Empath Abbey",			TravelSection.SpecialPlaces,	 635,  860,  0 ),
				new TravelDestination( "Lord British's Castle",	TravelSection.SpecialPlaces,	1323, 1624, 55 ),
				new TravelDestination( "Blackthorn's Castle",	TravelSection.SpecialPlaces,	1533, 1415, 56 ),
				new TravelDestination( "Moonglow Zoo",			TravelSection.SpecialPlaces,	4549, 1378,  8 ),
				new TravelDestination( "Jhelom Fighting Pits",	TravelSection.SpecialPlaces,	1398, 3742, -21 ),
				new TravelDestination( "Yew Crypts",			TravelSection.SpecialPlaces,	 354,  836, 20 )
			};

		public static TravelDestination[] Destinations{ get{ return m_Destinations; } }

		/// <summary>Played when a section is chosen and when the fare is accepted.</summary>
		public static int ClickSound = 1850;

		/// <summary>Book page turning, played when flipping pages in the gump.</summary>
		public static int PageSound = 0x55;

		/// <summary>Book closing, played when the travel gump is closed. Change the number to try another sound ([sound in game).</summary>
		public static int CloseSound = 0x55;

		/// <summary>The stone's hum as the countdown begins (gate travel sound).</summary>
		public static int HumSound = 0x20E;

		/// <summary>Soft chime on each second of the countdown.</summary>
		public static int PulseSound = 0x1F2;

		/// <summary>Hue of the countdown sparkles (1153 = pale icy white-blue).</summary>
		public static int ChannelHue = 1153;

		public static string SectionName( TravelSection section )
		{
			switch ( section )
			{
				case TravelSection.GuardedTowns:	return "Guarded Towns";
				case TravelSection.UnguardedTowns:	return "Unguarded Towns";
				case TravelSection.Dungeons:		return "Dungeons";
				default:							return "Special Places";
			}
		}

		private int m_GuardedTownCost;
		private int m_UnguardedTownCost;
		private int m_DungeonCost;
		private int m_SpecialCost;
		private int m_Delay;
		private int m_MaxRange;
		private int m_UseRange;
		private int m_SmokeSeconds;

		[CommandProperty( AccessLevel.GameMaster )]
		public int GuardedTownCost{ get{ return m_GuardedTownCost; } set{ m_GuardedTownCost = Math.Max( 0, value ); } }

		[CommandProperty( AccessLevel.GameMaster )]
		public int UnguardedTownCost{ get{ return m_UnguardedTownCost; } set{ m_UnguardedTownCost = Math.Max( 0, value ); } }

		[CommandProperty( AccessLevel.GameMaster )]
		public int DungeonCost{ get{ return m_DungeonCost; } set{ m_DungeonCost = Math.Max( 0, value ); } }

		[CommandProperty( AccessLevel.GameMaster )]
		public int SpecialCost{ get{ return m_SpecialCost; } set{ m_SpecialCost = Math.Max( 0, value ); } }

		/// <summary>Seconds the traveller has to stay put before the stone fires.</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public int Delay{ get{ return m_Delay; } set{ m_Delay = Math.Max( 0, value ); } }

		/// <summary>How far they may stray from where they started before it cancels.</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public int MaxRange{ get{ return m_MaxRange; } set{ m_MaxRange = Math.Max( 0, value ); } }

		/// <summary>How close they must be to the stone to use it at all.</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public int UseRange{ get{ return m_UseRange; } set{ m_UseRange = Math.Max( 1, value ); } }

		/// <summary>How long the smoke hangs around the arrival point. 0 for a single puff.</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public int SmokeSeconds{ get{ return m_SmokeSeconds; } set{ m_SmokeSeconds = Math.Max( 0, value ); } }

		/// <summary>Price for a destination, honouring any per-place override.</summary>
		public int GetCost( TravelDestination destination )
		{
			if ( destination == null )
				return 0;

			if ( destination.Cost >= 0 )
				return destination.Cost;

			switch ( destination.Section )
			{
				case TravelSection.GuardedTowns:	return m_GuardedTownCost;
				case TravelSection.UnguardedTowns:	return m_UnguardedTownCost;
				case TravelSection.Dungeons:		return m_DungeonCost;
				default:							return m_SpecialCost;
			}
		}

		[Constructable]
		public TravelStone() : base( 3805 )
		{
			Name = "a travel stone";
			Hue = 195;
			Movable = false;
			Weight = 10.0;

			m_SmokeSeconds = 15;

			m_GuardedTownCost = 350;
			m_UnguardedTownCost = 750;
			m_DungeonCost = 550;
			m_SpecialCost = 750;

			m_Delay = 10;
			m_MaxRange = 5;
			m_UseRange = 3;
		}

		public TravelStone( Serial serial ) : base( serial )
		{
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from == null || from.Deleted )
				return;

			if ( !from.InRange( GetWorldLocation(), m_UseRange ) || !from.InLOS( this ) )
			{
				from.LocalOverheadMessage( Server.Network.MessageType.Regular, 0x3B2, 1019045 ); // I can't reach that.
				return;
			}

			if ( !from.Alive )
			{
				from.SendAsciiMessage( 0x22, "The stone will not answer the dead." );
				return;
			}

			if ( TravelTimer.IsTravelling( from ) )
			{
				from.SendAsciiMessage( 0x22, "You are already attuned to the stone." );
				return;
			}

			from.CloseGump( typeof( TravelStoneGump ) );
			from.SendGump( new TravelStoneGump( this, from, TravelSection.GuardedTowns, 0 ) );
		}

		/// <summary>
		/// Checks everything except the gold, which is not taken until the
		/// countdown completes. Kept here so the gump and the timer agree.
		/// </summary>
		public bool CanTravel( Mobile from, TravelDestination destination, bool message )
		{
			if ( from == null || destination == null )
				return false;

			if ( !from.Alive )
			{
				if ( message )
					from.SendAsciiMessage( 0x22, "The stone will not answer the dead." );

				return false;
			}

			if ( from.Map == destination.Map && from.InRange( destination.Location, 5 ) )
			{
				if ( message )
					from.SendAsciiMessage( 0x22, "You are already there." );

				return false;
			}

			return true;
		}

		public void BeginTravel( Mobile from, TravelDestination destination )
		{
			if ( !CanTravel( from, destination, true ) )
				return;

			int cost = GetCost( destination );

			/* Affordability is checked up front so nobody stands still for ten
			 * seconds only to be told they are broke, but the gold is not taken
			 * until the trip actually happens.
			 */
			if ( cost > 0 && GetAvailableGold( from ) < cost )
			{
				from.SendAsciiMessage( BrokeHue, "You cannot afford the {0} gold that journey costs.", cost );
				BrokeFizzle( from );
				return;
			}

			if ( m_Delay <= 0 )
			{
				CompleteTravel( from, destination, cost );
				return;
			}

			from.SendAsciiMessage( 0x35, "The stone begins to hum. Stand your ground for {0} seconds.", m_Delay );
			// The stone hums to life: a rising swirl of sparkles around the traveller.
			from.PlaySound( HumSound );
			from.FixedParticles( 0x376A, 9, 32, 5008, ChannelHue - 1, 0, EffectLayer.Waist );
			from.FixedParticles( 0x373A, 10, 30, 5018, ChannelHue - 1, 0, EffectLayer.Head );

			new TravelTimer( this, from, destination, cost ).Start();
		}

		/// <summary>"You cannot afford..." colour: the dark red monsters' names show in.</summary>
		public static int BrokeHue { get { return Notoriety.Hues[Notoriety.Murderer]; } }

		/// <summary>Not enough gold: the same fizzle puff and sound as a failed spell.</summary>
		public static void BrokeFizzle( Mobile from )
		{
			from.FixedEffect( 0x3735, 6, 30 );
			from.PlaySound( 0x5C );
		}

		/// <summary>Gold in the backpack plus whatever the bank box holds.</summary>
		public static int GetAvailableGold( Mobile from )
		{
			int total = Banker.GetBalance( from );

			Container pack = from.Backpack;

			if ( pack != null )
			{
				Item[] gold = pack.FindItemsByType( typeof( Gold ) );

				for ( int i = 0; i < gold.Length; ++i )
					total += gold[i].Amount;
			}

			return total;
		}

		/// <summary>Takes the fare from the backpack first, then the bank.</summary>
		public static bool Charge( Mobile from, int amount )
		{
			if ( amount <= 0 )
				return true;

			Container pack = from.Backpack;

			if ( pack != null && pack.ConsumeTotal( typeof( Gold ), amount ) )
				return true;

			return Banker.Withdraw( from, amount );
		}

		public void CompleteTravel( Mobile from, TravelDestination destination, int cost )
		{
			if ( !CanTravel( from, destination, true ) )
				return;

			if ( !Charge( from, cost ) )
			{
				from.SendAsciiMessage( BrokeHue, "You cannot afford that journey after all." );
				BrokeFizzle( from );
				return;
			}

			// Departure -- the same named smoke cloud left where they were standing.
			TeleportSmoke.Create( from, from.Location, from.Map, m_SmokeSeconds );
			from.PlaySound( 0x1FE );

			from.MoveToWorld( destination.Location, destination.Map );

			// Arrival -- a named smoke cloud that lingers for SmokeSeconds.
			TeleportSmoke.Create( from, from.Location, from.Map, m_SmokeSeconds );
			from.PlaySound( 0x1FE );

			if ( cost > 0 )
				from.SendAsciiMessage( 0x35, "You arrive at {0}. The journey cost you {1} gold.", destination.Name, cost );
			else
				from.SendAsciiMessage( 0x35, "You arrive at {0}.", destination.Name );
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 3 ); // version

			writer.Write( (int) m_SmokeSeconds ); // version 1

			writer.Write( (int) m_GuardedTownCost );
			writer.Write( (int) m_UnguardedTownCost );
			writer.Write( (int) m_DungeonCost );
			writer.Write( (int) m_SpecialCost );
			writer.Write( (int) m_Delay );
			writer.Write( (int) m_MaxRange );
			writer.Write( (int) m_UseRange );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			if ( version >= 1 )
				m_SmokeSeconds = reader.ReadInt();
			else
				m_SmokeSeconds = 15;

			// Version 2: smoke lingers 15 seconds by default, so bump stones saved before.
			if ( version < 2 )
				m_SmokeSeconds = 15;

			m_GuardedTownCost = reader.ReadInt();
			m_UnguardedTownCost = reader.ReadInt();
			m_DungeonCost = reader.ReadInt();
			m_SpecialCost = reader.ReadInt();
			m_Delay = reader.ReadInt();
			m_MaxRange = reader.ReadInt();
			m_UseRange = reader.ReadInt();

			// Version 3: guarded towns 350, dungeons 550 on every stone saved before.
			if ( version < 3 )
			{
				m_GuardedTownCost = 350;
				m_DungeonCost = 550;
			}
		}
	}

	/// <summary>
	/// The smoke left where someone arrives by travel stone. A real (non-movable)
	/// item rather than repeated particle bursts, so it plays once at its own
	/// pace instead of popping in every half second, and single-clicking it
	/// shows whose smoke it is, e.g. "Gavin's teleport smoke".
	/// </summary>
	public class TeleportSmoke : Item
	{
		/// <summary>Smoke animation graphic.</summary>
		public static int SmokeID = 0x3728;

		public static void Create( Mobile owner, Point3D location, Map map, int seconds )
		{
			if ( map == null || map == Map.Internal )
				return;

			if ( seconds <= 0 )
				seconds = 1;

			TeleportSmoke smoke = new TeleportSmoke( owner );
			smoke.MoveToWorld( location, map );

			Timer.DelayCall( TimeSpan.FromSeconds( seconds ), new TimerCallback( smoke.Delete ) );
		}

		public TeleportSmoke( Mobile owner ) : base( SmokeID )
		{
			Movable = false;

			string name = ( owner != null && owner.Name != null ? owner.Name : "Someone" );

			Name = String.Concat( name, "'s teleport smoke" );
		}

		public override bool Decays{ get{ return false; } }

		public TeleportSmoke( Serial serial ) : base( serial )
		{
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			// Smoke never survives a restart.
			Timer.DelayCall( TimeSpan.Zero, new TimerCallback( Delete ) );
		}
	}
}
