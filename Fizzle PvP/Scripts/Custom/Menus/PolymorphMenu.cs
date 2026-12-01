using System;
using Server;
using Server.Menus.ItemLists;
using Server.Misc;
using Server.Network;
using Server.Spells;
using Server.Spells.Seventh;

namespace Server.Menus.ItemLists
{
	/// <summary>
	/// Old-style pre-AoS form picker for Polymorph, replacing PolymorphGump.
	/// Same look as the "all release" and Summon Creature menus.
	/// </summary>
	public class PolymorphMenu : ItemListMenu
	{
		private class Form
		{
			public readonly string Name;
			public readonly int BodyID;

			public Form( string name, int bodyID )
			{
				Name = name;
				BodyID = bodyID;
			}
		}

		/* Bodies match PolymorphGump's PolymorphEntry table. The gump keeps its
		 * own art ids for the picture buttons; a menu wants a shrunk-statue item
		 * id instead, which ShrinkTable derives from the body.
		 */
		private static readonly Form[] m_Forms = new Form[]
			{
				new Form( "Chicken",		0xD0 ),
				new Form( "Dog",			0xD9 ),
				new Form( "Wolf",			0xE1 ),
				new Form( "Panther",		0xD6 ),
				new Form( "Gorilla",		0x1D ),
				new Form( "Black Bear",		0xD3 ),
				new Form( "Grizzly Bear",	0xD4 ),
				new Form( "Polar Bear",		0xD5 ),
				new Form( "Human Male",		0x190 ),
				new Form( "Human Female",	0x191 ),
				new Form( "Slime",			0x33 ),
				new Form( "Orc",			0x11 ),
				new Form( "Lizard Man",		0x21 ),
				new Form( "Gargoyle",		0x04 ),
				new Form( "Ogre",			0x01 ),
				new Form( "Troll",			0x36 ),
				new Form( "Ettin",			0x02 ),
				new Form( "Daemon",			0x09 )
			};

		private Mobile m_Caster;
		private Item m_Scroll;

		public PolymorphMenu( Mobile caster, Item scroll )
			: base( "Choose a form to polymorph into:", BuildEntries() )
		{
			m_Caster = caster;
			m_Scroll = scroll;
		}

		private static ItemListEntry[] BuildEntries()
		{
			ItemListEntry[] entries = new ItemListEntry[m_Forms.Length];

			for ( int i = 0; i < m_Forms.Length; ++i )
			{
				// Fizzle: hand-picked statues (dog etc.) from the shrink table win.
				int art;

				if ( !Server.Custom.Shrink.ShrinkTable.TryGetBodyOverride( m_Forms[i].BodyID, out art ) )
					art = ShrinkTable.Lookup( m_Forms[i].BodyID );

				entries[i] = new ItemListEntry( m_Forms[i].Name, art );
			}

			return entries;
		}

		public override void OnResponse( NetState state, int index )
		{
			if ( m_Caster == null || index < 0 || index >= m_Forms.Length )
				return;

			/* Re-cast the spell with a body chosen, exactly as PolymorphGump did.
			 * PolymorphSpell.CheckCast only shows the picker when body is 0, so
			 * this second cast runs the spell for real.
			 */
			Spell spell = new PolymorphSpell( m_Caster, m_Scroll, m_Forms[index].BodyID );
			spell.Cast();
		}

		public override void OnCancel( NetState state )
		{
		}
	}
}
