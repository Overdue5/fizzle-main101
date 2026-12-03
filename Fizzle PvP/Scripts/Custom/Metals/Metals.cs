using System;
using Server;

namespace Server.Items
{
	/// <summary>
	/// One table for every mineable metal: skill to dig / smelt / smith it,
	/// and the armor rating it adds to each piece. Mining.cs, DefBlacksmithy,
	/// DefTinkering, Ore.cs, Resmelt, SalvageBag, BaseArmor and ArmorShow all
	/// read from here, so a number only ever changes in one place.
	///
	/// The CraftResource enum numbers are saved on every item, so new metals
	/// are always appended to the enum. <see cref="Order"/> is the real
	/// weakest-to-strongest order (Ice sits between Valorite and Blackrock).
	/// </summary>
	public static class Metals
	{
		private class Entry
		{
			public CraftResource Resource;
			public double Skill;
			public int ArmorBonus;

			public Entry( CraftResource resource, double skill, int armorBonus )
			{
				Resource = resource;
				Skill = skill;
				ArmorBonus = armorBonus;
			}
		}

		// Weakest first. Skill = Mining to dig and smelt, Blacksmithing to craft.
		private static readonly Entry[] m_Table = new Entry[]
			{
				new Entry( CraftResource.Iron,			  0.0,  0 ),
				new Entry( CraftResource.DullCopper,	 35.0,  2 ),
				new Entry( CraftResource.ShadowIron,	 40.0,  4 ),
				new Entry( CraftResource.Copper,		 45.0,  6 ),
				new Entry( CraftResource.Bronze,		 50.0,  8 ),
				new Entry( CraftResource.Gold,			 55.0, 10 ),
				new Entry( CraftResource.Snow,			 57.5, 11 ),
				new Entry( CraftResource.Agapite,		 60.0, 12 ),
				new Entry( CraftResource.Verite,		 65.0, 14 ),
				new Entry( CraftResource.Valorite,		 70.0, 16 ),
				new Entry( CraftResource.Acid,			 71.5, 17 ),
				new Entry( CraftResource.Ice,			 73.0, 18 ),
				new Entry( CraftResource.Blackrock,		 76.0, 20 ),
				new Entry( CraftResource.Fire,			 77.5, 21 ),
				new Entry( CraftResource.Mithril,		 79.0, 22 ),
				new Entry( CraftResource.Bloodstone,	 82.0, 23 ),
				new Entry( CraftResource.Molten,		 85.0, 24 ),
				new Entry( CraftResource.Bastile,		 86.0, 25 ),
				new Entry( CraftResource.Everboom,		 86.5, 26 ),
				new Entry( CraftResource.RunicSteel,	 88.0, 27 ),
				new Entry( CraftResource.Titansteel,	 90.0, 28 ),
				new Entry( CraftResource.Solarite,		 92.0, 29 ),
				new Entry( CraftResource.Kryptonite,	 93.0, 30 ),
				new Entry( CraftResource.Aqualis,		 94.0, 31 ),
				new Entry( CraftResource.Sacratus,		 96.0, 32 ),
				new Entry( CraftResource.Soulsteel,		 98.0, 33 ),
				new Entry( CraftResource.Void,			100.0, 34 )
			};

		private static readonly CraftResource[] m_Order;

		static Metals()
		{
			m_Order = new CraftResource[m_Table.Length];

			for ( int i = 0; i < m_Table.Length; ++i )
				m_Order[i] = m_Table[i].Resource;
		}

		/// <summary>Every mineable metal, weakest first, Iron included.</summary>
		public static CraftResource[] Order{ get{ return m_Order; } }

		private static Entry Find( CraftResource resource )
		{
			for ( int i = 0; i < m_Table.Length; ++i )
			{
				if ( m_Table[i].Resource == resource )
					return m_Table[i];
			}

			return null;
		}

		/// <summary>Mining to dig / smelt, Blacksmithing to craft. 0 for anything not a metal.</summary>
		public static double SkillRequired( CraftResource resource )
		{
			Entry e = Find( resource );
			return ( e == null ? 0.0 : e.Skill );
		}

		/// <summary>AR added to each armor piece made of this metal. 0 for anything not a metal.</summary>
		public static int ArmorBonus( CraftResource resource )
		{
			Entry e = Find( resource );
			return ( e == null ? 0 : e.ArmorBonus );
		}

		/// <summary>True for the shard's own metals (Blackrock and up), which have no cliloc.</summary>
		public static bool IsCustom( CraftResource resource )
		{
			return ( resource >= CraftResource.Blackrock && CraftResources.GetType( resource ) == CraftResourceType.Metal );
		}

		/// <summary>Lower-case ore word for labels -- "runic steel", "void" and so on.</summary>
		public static string LowerName( CraftResource resource )
		{
			string name = CraftResources.GetName( resource );
			return ( name == null ? null : name.ToLowerInvariant() );
		}
	}
}
