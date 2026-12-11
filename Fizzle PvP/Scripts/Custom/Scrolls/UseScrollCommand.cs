using System;
using System.Text;
using Server;
using Server.Commands;
using Server.Items;

namespace Server.Commands
{
	/// <summary>
	/// Fizzle: .usescroll [spell] -- casts the first matching spell scroll in your backpack,
	/// e.g. ".usescroll greater heal", ".usescroll gh", ".usescroll ebolt".
	/// It goes through the scroll's normal double-click, so mana, reagent-free scroll
	/// casting rules, cast delays and the scroll being used up all still apply.
	/// </summary>
	public class UseScrollCommand
	{
		// Index = magery spell ID (0-63), names written without spaces.
		private static readonly string[] m_Names = new string[]
		{
			"Clumsy", "CreateFood", "Feeblemind", "Heal", "MagicArrow", "NightSight", "ReactiveArmor", "Weaken",
			"Agility", "Cunning", "Cure", "Harm", "MagicTrap", "MagicUntrap", "Protection", "Strength",
			"Bless", "Fireball", "MagicLock", "Poison", "Telekinesis", "Teleport", "Unlock", "WallOfStone",
			"ArchCure", "ArchProtection", "Curse", "FireField", "GreaterHeal", "Lightning", "ManaDrain", "Recall",
			"BladeSpirits", "DispelField", "Incognito", "MagicReflection", "MindBlast", "Paralyze", "PoisonField", "SummonCreature",
			"Dispel", "EnergyBolt", "Explosion", "Invisibility", "Mark", "MassCurse", "ParalyzeField", "Reveal",
			"ChainLightning", "EnergyField", "Flamestrike", "GateTravel", "ManaVampire", "MassDispel", "MeteorSwarm", "Polymorph",
			"Earthquake", "EnergyVortex", "Resurrection", "AirElemental", "SummonDaemon", "EarthElemental", "FireElemental", "WaterElemental"
		};

		// Short names players already use: alias, spell ID.
		private static readonly object[] m_Aliases = new object[]
		{
			"gh", 28, "gheal", 28, "ma", 4, "arrow", 4, "fb", 17, "lb", 29, "bolt", 29,
			"eb", 41, "ebolt", 41, "fs", 50, "flame", 50, "explo", 42, "ex", 42,
			"para", 37, "pf", 38, "parafield", 46, "ef", 49, "ev", 57, "vortex", 57,
			"bs", 32, "mb", 36, "md", 30, "mv", 52, "cl", 48, "chain", 48,
			"ac", 24, "ap", 25, "wos", 23, "wall", 23, "reflect", 35, "ref", 35,
			"invis", 43, "rez", 58, "res", 58, "gate", 51, "tele", 21, "ns", 5,
			"feeble", 2, "removetrap", 13, "untrap", 13, "daemon", 60, "summon", 39,
			"str", 15, "agi", 8, "dex", 8, "int", 9, "meteor", 54, "quake", 56, "poly", 55
		};

		public static void Initialize()
		{
			CommandSystem.Register( "UseScroll", AccessLevel.Player, new CommandEventHandler( UseScroll_OnCommand ) );
		}

		[Usage( "UseScroll <spell>" )]
		[Description( "Casts a spell scroll of that spell from your backpack, e.g. greaterheal, gh, ebolt, fs, para, explo." )]
		public static void UseScroll_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( e.Length < 1 )
			{
				SendUsage( m );
				return;
			}

			int spellID = FindSpell( e.ArgString );

			if ( spellID < 0 )
			{
				m.SendMessage( "There is no spell called \"{0}\".", e.ArgString.Trim() );
				SendUsage( m );
				return;
			}

			if ( !m.CheckAlive() )
				return;

			Container pack = m.Backpack;
			SpellScroll scroll = null;

			if ( pack != null )
			{
				foreach ( SpellScroll s in pack.FindItemsByType<SpellScroll>( true ) )
				{
					if ( s.SpellID == spellID && s.Amount > 0 )
					{
						scroll = s;
						break;
					}
				}
			}

			if ( scroll == null )
			{
				m.SendMessage( "You have no {0} scroll.", Spaced( m_Names[spellID] ) );
				return;
			}

			scroll.OnDoubleClick( m );
		}

		/// <summary>Spell ID for a name or alias, ignoring case and spaces; -1 if none.</summary>
		private static int FindSpell( string text )
		{
			string word = text.Replace( " ", "" ).Replace( "-", "" ).Replace( "'", "" );

			for ( int i = 0; i < m_Names.Length; ++i )
				if ( Insensitive.Equals( word, m_Names[i] ) )
					return i;

			for ( int i = 0; i + 1 < m_Aliases.Length; i += 2 )
				if ( Insensitive.Equals( word, (string)m_Aliases[i] ) )
					return (int)m_Aliases[i + 1];

			return -1;
		}

		/// <summary>"GreaterHeal" -> "Greater Heal".</summary>
		private static string Spaced( string name )
		{
			StringBuilder sb = new StringBuilder();

			for ( int i = 0; i < name.Length; ++i )
			{
				if ( i > 0 && Char.IsUpper( name[i] ) )
					sb.Append( ' ' );

				sb.Append( name[i] );
			}

			return sb.ToString();
		}

		private static void SendUsage( Mobile m )
		{
			m.SendMessage( "Usage: {0}usescroll <spell name>, e.g. {0}usescroll greater heal, gh, ebolt, fs, para, explo", CommandSystem.Prefix );
		}
	}
}
