using System;
using Server;
using Server.Targeting;

namespace Server.Items
{
	/// <summary>
	/// What's left of a bandage after it has done its job. Every successful
	/// bandage (heal, cure, bleed stopped or resurrection) puts one in the
	/// healer's pack; they stack like clean bandages. See Bandage.cs EndHeal.
	///
	/// Double-click and target water (a water tile or a water trough) within
	/// <see cref="WashRange"/> tiles to wash the whole stack back into clean bandages.
	/// </summary>
	public class BloodyBandage : Item
	{
		public override double DefaultWeight
		{
			get { return 0.1; }
		}

		[Constructable]
		public BloodyBandage() : this( 1 )
		{
		}

		[Constructable]
		public BloodyBandage( int amount ) : base( 0xE20 )
		{
			Stackable = true;
			Amount = amount;
		}

		public BloodyBandage( Serial serial ) : base( serial )
		{
		}

		/// <summary>How close you must be to the water, in tiles.</summary>
		public const int WashRange = 3;

		// Same water the fishing system uses: land tiles, then static (item) art.
		private static readonly int[] m_WaterLand = new int[]{ 0x00A8, 0x00AB, 0x0136, 0x0137 };
		private static readonly int[] m_WaterStatic = new int[]
			{
				0x1797, 0x179C,
				0x346E, 0x3485,
				0x3490, 0x34AB,
				0x34B5, 0x35D5,
				0x0B41, 0x0B44	// water troughs (both facings)
			};

		private static bool InRanges( int id, int[] ranges )
		{
			for ( int i = 0; i + 1 < ranges.Length; i += 2 )
			{
				if ( id >= ranges[i] && id <= ranges[i + 1] )
					return true;
			}

			return false;
		}

		/// <summary>True for a water tile, a static water trough or a placed water trough addon.</summary>
		public static bool IsWater( object targeted )
		{
			if ( targeted is LandTarget )
				return InRanges( ((LandTarget)targeted).TileID & 0x3FFF, m_WaterLand );

			if ( targeted is StaticTarget )
				return InRanges( ((StaticTarget)targeted).ItemID & 0x7FFF, m_WaterStatic );

			if ( targeted is Item )
				return InRanges( ((Item)targeted).ItemID, m_WaterStatic );

			return false;
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( !IsChildOf( from.Backpack ) )
			{
				from.SendLocalizedMessage( 1042001 ); // That must be in your pack for you to use it.
				return;
			}

			from.SendMessage( "Where do you wish to wash the bandages?" );
			from.Target = new WashTarget( this );
		}

		private class WashTarget : Target
		{
			private BloodyBandage m_Bandage;

			public WashTarget( BloodyBandage bandage ) : base( WashRange, true, TargetFlags.None )
			{
				m_Bandage = bandage;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				if ( m_Bandage.Deleted || !m_Bandage.IsChildOf( from.Backpack ) )
				{
					from.SendLocalizedMessage( 1042001 ); // That must be in your pack for you to use it.
					return;
				}

				if ( !IsWater( targeted ) )
				{
					from.SendMessage( "You can only wash the bandages in water." );
					return;
				}

				IPoint3D p = targeted as IPoint3D;

				if ( p == null || !from.InRange( new Point3D( p ), WashRange ) )
				{
					from.SendLocalizedMessage( 500295 ); // You are too far away to do that.
					return;
				}

				int amount = m_Bandage.Amount;

				m_Bandage.Delete();
				from.AddToBackpack( new Bandage( amount ) );

				from.PlaySound( 0x4E );
				from.SendMessage( "You wash the bandages clean." );
			}
		}

		/// <summary>Drops one bloody bandage into the healer's pack, stacking onto any already there.</summary>
		public static void GiveTo( Mobile healer )
		{
			if ( healer == null || healer.Deleted || !healer.Player )
				return;

			healer.AddToBackpack( new BloodyBandage() );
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
		}
	}
}
