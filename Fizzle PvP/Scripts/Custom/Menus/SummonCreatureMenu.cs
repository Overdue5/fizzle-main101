using System;
using Server;
using Server.Menus.ItemLists;
using Server.Misc;
using Server.Mobiles;
using Server.Network;
using Server.Spells;
using Server.Spells.Fifth;

namespace Server.Menus.ItemLists
{
	/// <summary>
	/// Lets the caster pick which creature Summon Creature brings in, instead of
	/// the stock random pick. Same old-style menu as Polymorph and "all release".
	/// </summary>
	public class SummonCreatureMenu : ItemListMenu
	{
		private class Entry
		{
			public readonly string Name;
			public readonly int BodyID;
			public readonly Type Type;

			public Entry( string name, int bodyID, Type type )
			{
				Name = name;
				BodyID = bodyID;
				Type = type;
			}
		}

		/* Same creature list SummonCreatureSpell already used, with the body id
		 * spelled out so the menu can show an icon without having to construct
		 * one of every creature just to read Body off it.
		 */
		private static readonly Entry[] m_Entries = new Entry[]
			{
				new Entry( "Polar Bear",	0xD5, typeof( PolarBear ) ),
				new Entry( "Grizzly Bear",	0xD4, typeof( GrizzlyBear ) ),
				new Entry( "Black Bear",	0xD3, typeof( BlackBear ) ),
				new Entry( "Horse",			0xC8, typeof( Horse ) ),
				new Entry( "Walrus",		0xDD, typeof( Walrus ) ),
				new Entry( "Chicken",		0xD0, typeof( Chicken ) ),
				new Entry( "Scorpion",		0x30, typeof( Scorpion ) ),
				new Entry( "Giant Serpent",	0x15, typeof( GiantSerpent ) ),
				new Entry( "Llama",			0xDC, typeof( Llama ) ),
				new Entry( "Alligator",		0xCA, typeof( Alligator ) ),
				new Entry( "Grey Wolf",		0xE1, typeof( GreyWolf ) ),
				new Entry( "Slime",			0x33, typeof( Slime ) ),
				new Entry( "Eagle",			0x5, typeof( Eagle ) ),
				new Entry( "Gorilla",		0x1D, typeof( Gorilla ) ),
				new Entry( "Snow Leopard",	0xD6, typeof( SnowLeopard ) ),
				new Entry( "Pig",			0xCB, typeof( Pig ) ),
				new Entry( "Hind",			0xED, typeof( Hind ) ),
				new Entry( "Rabbit",		0xCD, typeof( Rabbit ) )
			};

		private Mobile m_Caster;
		private Item m_Scroll;

		public SummonCreatureMenu( Mobile caster, Item scroll )
			: base( "Choose a creature to summon:", BuildEntries() )
		{
			m_Caster = caster;
			m_Scroll = scroll;
		}

		private static ItemListEntry[] BuildEntries()
		{
			ItemListEntry[] entries = new ItemListEntry[m_Entries.Length];

			for ( int i = 0; i < m_Entries.Length; ++i )
			{
				int itemID = ShrinkTable.Lookup( m_Entries[i].BodyID );

				// Fizzle: the horse shows the same figurine a shrunken horse gets (Shrink System).
				if ( m_Entries[i].Type == typeof( Horse ) )
				{
					int statue = Server.Custom.Shrink.ShrinkTable.LookupStatue( typeof( Horse ), m_Entries[i].BodyID );

					if ( statue > 0 )
						itemID = statue;
				}

				entries[i] = new ItemListEntry( m_Entries[i].Name, itemID );
			}

			return entries;
		}

		public override void OnResponse( NetState state, int index )
		{
			if ( m_Caster == null || index < 0 || index >= m_Entries.Length )
				return;

			// Re-cast now that a creature is chosen; CheckCast only shows the
			// menu when no type has been picked yet.
			Spell spell = new SummonCreatureSpell( m_Caster, m_Scroll, m_Entries[index].Type );
			spell.Cast();
		}

		public override void OnCancel( NetState state )
		{
		}
	}
}
