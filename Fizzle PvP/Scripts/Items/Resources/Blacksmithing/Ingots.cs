using System;
using Server.Items;
using Server.Network;

namespace Server.Items
{
	public abstract class BaseIngot : Item, ICommodity
	{
		private CraftResource m_Resource;

		[CommandProperty( AccessLevel.GameMaster )]
		public CraftResource Resource
		{
			get{ return m_Resource; }
			set{ m_Resource = value; InvalidateProperties(); }
		}

		public override double DefaultWeight
		{
			get { return 0.1; }
		}
		
		int ICommodity.DescriptionNumber { get { return LabelNumber; } }
		bool ICommodity.IsDeedable { get { return true; } }

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 1 ); // version

			writer.Write( (int) m_Resource );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			switch ( version )
			{
				case 1:
				{
					m_Resource = (CraftResource)reader.ReadInt();
					break;
				}
				case 0:
				{
					OreInfo info;

					switch ( reader.ReadInt() )
					{
						case 0: info = OreInfo.Iron; break;
						case 1: info = OreInfo.DullCopper; break;
						case 2: info = OreInfo.ShadowIron; break;
						case 3: info = OreInfo.Copper; break;
						case 4: info = OreInfo.Bronze; break;
						case 5: info = OreInfo.Gold; break;
						case 6: info = OreInfo.Agapite; break;
						case 7: info = OreInfo.Verite; break;
						case 8: info = OreInfo.Valorite; break;
						default: info = null; break;
					}

					m_Resource = CraftResources.GetFromOreInfo( info );
					break;
				}
			}

			// Older ingots (or ones flipped to 0x1BF2) snap back to the shard graphic.
			if ( ItemID != IngotID )
				ItemID = IngotID;
		}

		public BaseIngot( CraftResource resource ) : this( resource, 1 )
		{
		}

		/// <summary>Every ingot on the shard uses this one graphic (7151) and can't be flipped.</summary>
		public const int IngotID = 0x1BEF;

		public BaseIngot( CraftResource resource, int amount ) : base( IngotID )
		{
			Stackable = true;
			Amount = amount;
			Hue = CraftResources.GetHue( resource );

			m_Resource = resource;
		}

		public BaseIngot( Serial serial ) : base( serial )
		{
		}

		public override void AddNameProperty( ObjectPropertyList list )
		{
			if ( Amount > 1 )
				list.Add( 1050039, "{0}\t#{1}", Amount, 1027154 ); // ~1_NUMBER~ ~2_ITEMNAME~
			else
				list.Add( 1027154 ); // ingots
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );

			if ( !CraftResources.IsStandard( m_Resource ) )
			{
				int num = CraftResources.GetLocalizationNumber( m_Resource );

				if ( num > 0 )
					list.Add( num );
				else
					list.Add( CraftResources.GetName( m_Resource ) );
			}
		}

		public override int LabelNumber
		{
			get
			{
				if ( m_Resource >= CraftResource.DullCopper && m_Resource <= CraftResource.Valorite )
					return 1042684 + (int)(m_Resource - CraftResource.DullCopper);

				return 1042692;
			}
		}
	}

	public class IronIngot : BaseIngot
	{
		[Constructable]
		public IronIngot() : this( 1 )
		{
		}

		[Constructable]
		public IronIngot( int amount ) : base( CraftResource.Iron, amount )
		{
		}

		public IronIngot( Serial serial ) : base( serial )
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
		}

		
	}

	public class DullCopperIngot : BaseIngot
	{
		[Constructable]
		public DullCopperIngot() : this( 1 )
		{
		}

		[Constructable]
		public DullCopperIngot( int amount ) : base( CraftResource.DullCopper, amount )
		{
		}

		public DullCopperIngot( Serial serial ) : base( serial )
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
		}

		
	}

	public class ShadowIronIngot : BaseIngot
	{
		[Constructable]
		public ShadowIronIngot() : this( 1 )
		{
		}

		[Constructable]
		public ShadowIronIngot( int amount ) : base( CraftResource.ShadowIron, amount )
		{
		}

		public ShadowIronIngot( Serial serial ) : base( serial )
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
		}

		
	}

	public class CopperIngot : BaseIngot
	{
		[Constructable]
		public CopperIngot() : this( 1 )
		{
		}

		[Constructable]
		public CopperIngot( int amount ) : base( CraftResource.Copper, amount )
		{
		}

		public CopperIngot( Serial serial ) : base( serial )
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
		}

		
	}

	public class BronzeIngot : BaseIngot
	{
		[Constructable]
		public BronzeIngot() : this( 1 )
		{
		}

		[Constructable]
		public BronzeIngot( int amount ) : base( CraftResource.Bronze, amount )
		{
		}

		public BronzeIngot( Serial serial ) : base( serial )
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
		}

		
	}

	public class GoldIngot : BaseIngot
	{
		[Constructable]
		public GoldIngot() : this( 1 )
		{
		}

		[Constructable]
		public GoldIngot( int amount ) : base( CraftResource.Gold, amount )
		{
		}

		public GoldIngot( Serial serial ) : base( serial )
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
		}

		
	}

	public class AgapiteIngot : BaseIngot
	{
		[Constructable]
		public AgapiteIngot() : this( 1 )
		{
		}

		[Constructable]
		public AgapiteIngot( int amount ) : base( CraftResource.Agapite, amount )
		{
		}

		public AgapiteIngot( Serial serial ) : base( serial )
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
		}

		
	}

	public class VeriteIngot : BaseIngot
	{
		[Constructable]
		public VeriteIngot() : this( 1 )
		{
		}

		[Constructable]
		public VeriteIngot( int amount ) : base( CraftResource.Verite, amount )
		{
		}

		public VeriteIngot( Serial serial ) : base( serial )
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
		}

		
	}

	public class ValoriteIngot : BaseIngot
	{
		[Constructable]
		public ValoriteIngot() : this( 1 )
		{
		}

		[Constructable]
		public ValoriteIngot( int amount ) : base( CraftResource.Valorite, amount )
		{
		}

		public ValoriteIngot( Serial serial ) : base( serial )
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
		}


	}

	public class BlackrockIngot : BaseIngot
	{
		[Constructable]
		public BlackrockIngot() : this( 1 )
		{
		}

		[Constructable]
		public BlackrockIngot( int amount ) : base( CraftResource.Blackrock, amount )
		{
			// No cliloc for a custom metal, so the label is spelled out.
			Name = "blackrock ingot";
		}

		public BlackrockIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "blackrock ingot";
		}
	}

	// Metals added 2026-11-30 -- see Scripts/Custom/Metals/Metals.cs.

	public class IceIngot : BaseIngot
	{
		[Constructable]
		public IceIngot() : this( 1 )
		{
		}

		[Constructable]
		public IceIngot( int amount ) : base( CraftResource.Ice, amount )
		{
			Name = "ice ingot";
		}

		public IceIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "ice ingot";
		}
	}

	public class MithrilIngot : BaseIngot
	{
		[Constructable]
		public MithrilIngot() : this( 1 )
		{
		}

		[Constructable]
		public MithrilIngot( int amount ) : base( CraftResource.Mithril, amount )
		{
			Name = "mithril ingot";
		}

		public MithrilIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "mithril ingot";
		}
	}

	public class BloodstoneIngot : BaseIngot
	{
		[Constructable]
		public BloodstoneIngot() : this( 1 )
		{
		}

		[Constructable]
		public BloodstoneIngot( int amount ) : base( CraftResource.Bloodstone, amount )
		{
			Name = "bloodstone ingot";
		}

		public BloodstoneIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "bloodstone ingot";
		}
	}

	public class MoltenIngot : BaseIngot
	{
		[Constructable]
		public MoltenIngot() : this( 1 )
		{
		}

		[Constructable]
		public MoltenIngot( int amount ) : base( CraftResource.Molten, amount )
		{
			Name = "molten ingot";
		}

		public MoltenIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "molten ingot";
		}
	}

	public class RunicSteelIngot : BaseIngot
	{
		[Constructable]
		public RunicSteelIngot() : this( 1 )
		{
		}

		[Constructable]
		public RunicSteelIngot( int amount ) : base( CraftResource.RunicSteel, amount )
		{
			Name = "runic steel ingot";
		}

		public RunicSteelIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "runic steel ingot";
		}
	}

	public class TitansteelIngot : BaseIngot
	{
		[Constructable]
		public TitansteelIngot() : this( 1 )
		{
		}

		[Constructable]
		public TitansteelIngot( int amount ) : base( CraftResource.Titansteel, amount )
		{
			Name = "titansteel ingot";
		}

		public TitansteelIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "titansteel ingot";
		}
	}

	public class SolariteIngot : BaseIngot
	{
		[Constructable]
		public SolariteIngot() : this( 1 )
		{
		}

		[Constructable]
		public SolariteIngot( int amount ) : base( CraftResource.Solarite, amount )
		{
			Name = "solarite ingot";
		}

		public SolariteIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "solarite ingot";
		}
	}

	public class AqualisIngot : BaseIngot
	{
		[Constructable]
		public AqualisIngot() : this( 1 )
		{
		}

		[Constructable]
		public AqualisIngot( int amount ) : base( CraftResource.Aqualis, amount )
		{
			Name = "aqualis ingot";
		}

		public AqualisIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "aqualis ingot";
		}
	}

	public class SacratusIngot : BaseIngot
	{
		[Constructable]
		public SacratusIngot() : this( 1 )
		{
		}

		[Constructable]
		public SacratusIngot( int amount ) : base( CraftResource.Sacratus, amount )
		{
			Name = "sacratus ingot";
		}

		public SacratusIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "sacratus ingot";
		}
	}

	public class SoulsteelIngot : BaseIngot
	{
		[Constructable]
		public SoulsteelIngot() : this( 1 )
		{
		}

		[Constructable]
		public SoulsteelIngot( int amount ) : base( CraftResource.Soulsteel, amount )
		{
			Name = "soulsteel ingot";
		}

		public SoulsteelIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "soulsteel ingot";
		}
	}

	public class VoidIngot : BaseIngot
	{
		[Constructable]
		public VoidIngot() : this( 1 )
		{
		}

		[Constructable]
		public VoidIngot( int amount ) : base( CraftResource.Void, amount )
		{
			Name = "void ingot";
		}

		public VoidIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "void ingot";
		}
	}

	public class EverboomIngot : BaseIngot
	{
		[Constructable]
		public EverboomIngot() : this( 1 )
		{
		}

		[Constructable]
		public EverboomIngot( int amount ) : base( CraftResource.Everboom, amount )
		{
			Name = "everboom ingot";
		}

		public EverboomIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "everboom ingot";
		}
	}

	public class KryptoniteIngot : BaseIngot
	{
		[Constructable]
		public KryptoniteIngot() : this( 1 )
		{
		}

		[Constructable]
		public KryptoniteIngot( int amount ) : base( CraftResource.Kryptonite, amount )
		{
			Name = "kryptonite ingot";
		}

		public KryptoniteIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "kryptonite ingot";
		}
	}

	public class FireIngot : BaseIngot
	{
		[Constructable]
		public FireIngot() : this( 1 )
		{
		}

		[Constructable]
		public FireIngot( int amount ) : base( CraftResource.Fire, amount )
		{
			Name = "fire ingot";
		}

		public FireIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "fire ingot";
		}
	}

	public class AcidIngot : BaseIngot
	{
		[Constructable]
		public AcidIngot() : this( 1 )
		{
		}

		[Constructable]
		public AcidIngot( int amount ) : base( CraftResource.Acid, amount )
		{
			Name = "acid ingot";
		}

		public AcidIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "acid ingot";
		}
	}

	public class BastileIngot : BaseIngot
	{
		[Constructable]
		public BastileIngot() : this( 1 )
		{
		}

		[Constructable]
		public BastileIngot( int amount ) : base( CraftResource.Bastile, amount )
		{
			Name = "bastile ingot";
		}

		public BastileIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "bastile ingot";
		}
	}

	public class SnowIngot : BaseIngot
	{
		[Constructable]
		public SnowIngot() : this( 1 )
		{
		}

		[Constructable]
		public SnowIngot( int amount ) : base( CraftResource.Snow, amount )
		{
			Name = "snow ingot";
		}

		public SnowIngot( Serial serial ) : base( serial )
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

			if ( Name == null )
				Name = "snow ingot";
		}
	}
}
