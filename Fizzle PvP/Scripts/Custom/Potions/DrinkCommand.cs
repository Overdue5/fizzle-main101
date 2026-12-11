using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Items;

namespace Server.Commands
{
	/// <summary>
	/// Fizzle: .drink [potion] -- drinks a potion from your backpack by name,
	/// e.g. ".drink heal". The strongest one you carry is used first. It goes
	/// through the potion's normal double-click, so free hand, drink cooldown and
	/// every other potion rule still apply. Poison potions are left out on purpose.
	/// </summary>
	public class DrinkCommand
	{
		private class PotionKind
		{
			public string Name;
			public string[] Aliases;
			public PotionEffect[] Effects; // strongest first

			public PotionKind( string name, string[] aliases, params PotionEffect[] effects )
			{
				Name = name;
				Aliases = aliases;
				Effects = effects;
			}

			public bool Matches( string word )
			{
				if ( Insensitive.Equals( word, Name ) )
					return true;

				foreach ( string alias in Aliases )
					if ( Insensitive.Equals( word, alias ) )
						return true;

				return false;
			}
		}

		private static readonly PotionKind[] m_Kinds = new PotionKind[]
		{
			new PotionKind( "heal",       new string[] { "yellow", "gh" },           PotionEffect.HealGreater, PotionEffect.Heal, PotionEffect.HealLesser ),
			new PotionKind( "cure",       new string[] { "orange", "gc" },           PotionEffect.CureGreater, PotionEffect.Cure, PotionEffect.CureLesser ),
			new PotionKind( "refresh",    new string[] { "red", "stam", "stamina" }, PotionEffect.RefreshTotal, PotionEffect.Refresh ),
			new PotionKind( "mana",       new string[] { "blue" },                   PotionEffect.ManaTotal, PotionEffect.Mana, PotionEffect.ManaLesser ),
			new PotionKind( "strength",   new string[] { "str", "white" },           PotionEffect.StrengthGreater, PotionEffect.Strength ),
			new PotionKind( "agility",    new string[] { "agi", "dex" },             PotionEffect.AgilityGreater, PotionEffect.Agility ),
			new PotionKind( "nightsight", new string[] { "ns", "night" },            PotionEffect.Nightsight ),
			new PotionKind( "explosion",  new string[] { "explo", "purple", "ex" },  PotionEffect.ExplosionGreater, PotionEffect.Explosion, PotionEffect.ExplosionLesser ),
			new PotionKind( "invis",      new string[] { "invisibility" },           PotionEffect.Invisibility ),
			new PotionKind( "shrink",     new string[] { },                          PotionEffect.ShrinkAdvanced, PotionEffect.ShrinkGreater, PotionEffect.Shrink ),
		};

		public static void Initialize()
		{
			CommandSystem.Register( "Drink", AccessLevel.Player, new CommandEventHandler( Drink_OnCommand ) );
		}

		[Usage( "Drink <potion>" )]
		[Description( "Drinks the strongest potion of that kind from your backpack: heal, cure, refresh, mana, strength, agility, nightsight, explosion, invis, shrink." )]
		public static void Drink_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( e.Length < 1 )
			{
				SendUsage( m );
				return;
			}

			PotionKind kind = null;

			foreach ( PotionKind k in m_Kinds )
			{
				if ( k.Matches( e.GetString( 0 ) ) )
				{
					kind = k;
					break;
				}
			}

			if ( kind == null )
			{
				SendUsage( m );
				return;
			}

			if ( !m.CheckAlive() )
				return;

			Container pack = m.Backpack;

			if ( pack == null )
				return;

			Item potion = FindPotion( pack, kind );

			if ( potion == null )
			{
				m.SendMessage( "You have no {0} potions.", kind.Name );
				return;
			}

			potion.OnDoubleClick( m );
		}

		private static Item FindPotion( Container pack, PotionKind kind )
		{
			// The wind soul total mana potion isn't a BasePotion; it counts as the best mana.
			if ( kind.Name == "mana" )
			{
				Item wind = pack.FindItemByType( typeof( WindTotalManaPotion ), true );

				if ( wind != null )
					return wind;
			}

			List<BasePotion> potions = pack.FindItemsByType<BasePotion>( true );

			foreach ( PotionEffect effect in kind.Effects )
			{
				foreach ( BasePotion potion in potions )
				{
					if ( potion.PotionEffect == effect && potion.Movable )
						return potion;
				}
			}

			return null;
		}

		private static void SendUsage( Mobile m )
		{
			m.SendMessage( "Usage: {0}drink heal, cure, refresh, mana, strength, agility, nightsight, explosion, invis or shrink", CommandSystem.Prefix );
		}
	}
}
