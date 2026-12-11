using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Items;

namespace Server.Commands
{
	/// <summary>
	/// Fizzle: .usewand [type] -- uses a wand of that kind, e.g. ".usewand heal".
	/// The wand in your hand is used if it matches; otherwise the first matching wand
	/// with charges in your backpack is equipped (whatever one-handed item you held
	/// goes into the pack) and used. It goes through the wand's normal double-click,
	/// so recharge, the shared potion/wand cooldown and charges all still apply.
	/// </summary>
	public class UseWandCommand
	{
		private class WandKind
		{
			public string Name;
			public string[] Aliases;
			public WandEffect Effect;

			public WandKind( string name, WandEffect effect, params string[] aliases )
			{
				Name = name;
				Effect = effect;
				Aliases = aliases;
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

		private static readonly WandKind[] m_Kinds = new WandKind[]
		{
			new WandKind( "heal",        WandEffect.Healing,          "healing" ),
			new WandKind( "greaterheal", WandEffect.GreaterHealing,   "gheal", "gh" ),
			new WandKind( "magicarrow",  WandEffect.MagicArrow,       "ma", "arrow" ),
			new WandKind( "harm",        WandEffect.Harming,          "harming" ),
			new WandKind( "fireball",    WandEffect.Fireball,         "fb" ),
			new WandKind( "lightning",   WandEffect.Lightning,        "lb", "bolt" ),
			new WandKind( "manadrain",   WandEffect.ManaDraining,     "md", "drain" ),
			new WandKind( "clumsy",      WandEffect.Clumsiness,       "clumsiness" ),
			new WandKind( "feeble",      WandEffect.Feeblemindedness, "feeblemind", "feeblemindedness" ),
			new WandKind( "weaken",      WandEffect.Weakness,         "weakness", "weak" ),
			new WandKind( "identify",    WandEffect.Identification,   "id", "ident" ),
		};

		public static void Initialize()
		{
			CommandSystem.Register( "UseWand", AccessLevel.Player, new CommandEventHandler( UseWand_OnCommand ) );
		}

		[Usage( "UseWand <type>" )]
		[Description( "Uses a wand of that kind, equipping it from your backpack if needed: heal, greaterheal, magicarrow, harm, fireball, lightning, manadrain, clumsy, feeble, weaken, identify." )]
		public static void UseWand_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( e.Length < 1 )
			{
				SendUsage( m );
				return;
			}

			WandKind kind = null;

			foreach ( WandKind k in m_Kinds )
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

			// Already holding a matching wand: just use it.
			BaseWand held = m.FindItemOnLayer( Layer.OneHanded ) as BaseWand;

			if ( held != null && held.Effect == kind.Effect && held.Charges > 0 )
			{
				held.OnDoubleClick( m );
				return;
			}

			Container pack = m.Backpack;
			BaseWand wand = null;

			if ( pack != null )
			{
				foreach ( BaseWand w in pack.FindItemsByType<BaseWand>( true ) )
				{
					if ( w.Effect == kind.Effect && w.Charges > 0 && w.Movable )
					{
						wand = w;
						break;
					}
				}
			}

			if ( wand == null )
			{
				m.SendMessage( "You have no {0} wand with charges.", kind.Name );
				return;
			}

			if ( !Equip( m, wand ) )
			{
				m.SendMessage( "You cannot equip that wand right now." );
				return;
			}

			wand.OnDoubleClick( m );
		}

		/// <summary>Moves whatever is in the hands out of the way and equips the wand.</summary>
		private static bool Equip( Mobile m, BaseWand wand )
		{
			Container pack = m.Backpack;

			if ( pack == null )
				return false;

			Item oneHand = m.FindItemOnLayer( Layer.OneHanded );
			Item twoHand = m.FindItemOnLayer( Layer.TwoHanded );

			if ( oneHand != null && oneHand != wand )
				pack.DropItem( oneHand );

			// A two-handed weapon blocks the wand; a shield doesn't.
			if ( twoHand is BaseWeapon )
				pack.DropItem( twoHand );

			return m.EquipItem( wand );
		}

		private static void SendUsage( Mobile m )
		{
			m.SendMessage( "Usage: {0}usewand heal, greaterheal, magicarrow, harm, fireball, lightning, manadrain, clumsy, feeble, weaken or identify", CommandSystem.Prefix );
		}
	}
}
