using System;
using System.Collections.Generic;

namespace Server.Mobiles
{
	/// <summary>
	/// Per-trade greetings for shopkeepers.
	///
	/// BaseVendor keeps a generic pool for anyone not listed here. This table is
	/// what makes a smith sound like a smith and a mage sound like a mage: five
	/// lines apiece, picked at random when a player hails them.
	///
	/// Keyed by class name and walked up the inheritance chain, so a subclass of
	/// a listed vendor inherits its lines without needing an entry of its own.
	/// Adding a trade is one more Add() call -- no vendor files need touching.
	/// </summary>
	public static class VendorGreetings
	{
		private static Dictionary<string, string[]> m_Table;

		/// <summary>
		/// The lines for this vendor, or null when nothing in its ancestry is
		/// listed and the generic pool should be used instead.
		/// </summary>
		public static string[] For( Mobile vendor )
		{
			if ( vendor == null )
				return null;

			EnsureBuilt();

			for ( Type type = vendor.GetType(); type != null; type = type.BaseType )
			{
				string[] lines;

				if ( m_Table.TryGetValue( type.Name, out lines ) )
					return lines;
			}

			return null;
		}

		private static void Add( string typeName, params string[] lines )
		{
			m_Table[typeName] = lines;
		}

		/// <summary>Same set of lines shared by several related trades.</summary>
		private static void Add( string[] typeNames, params string[] lines )
		{
			for ( int i = 0; i < typeNames.Length; ++i )
				m_Table[typeNames[i]] = lines;
		}

		private static void EnsureBuilt()
		{
			if ( m_Table != null )
				return;

			m_Table = new Dictionary<string, string[]>( StringComparer.OrdinalIgnoreCase );

			#region Metal and stone

			Add( new string[]{ "Blacksmith", "IronWorker", "BlacksmithGuildmaster" },
				"Greetings. What can I do for thee?",
				"Mind the sparks, friend. The forge runs hot this day.",
				"Well met. Steel honestly beaten holds its edge longest.",
				"Hail! Bring me thine ingots and I shall bring thee armour.",
				"Good morrow. Every hauberk here I hammered mine own self." );

			Add( "Weaponsmith",
				"Greetings. Dost thou seek a blade that bites?",
				"Well met. A dull weapon hath slain more men than it saved.",
				"Hail, warrior. Name thine enemy and I shall name thy steel.",
				"Good morrow. Every edge here is honed and true.",
				"Welcome. Take up a blade and feel the balance of it." );

			Add( "Armorer",
				"Greetings. Thy skin is thin, friend. Let us fix that.",
				"Well met. Good plate hath saved better men than either of us.",
				"Hail. What is thy measure? I shall find thee a fit.",
				"Good morrow. Not a strap here that I have not tested.",
				"Welcome. Better to be heavy and breathing, say I." );

			Add( new string[]{ "Miner", "MinerGuildmaster" },
				"Greetings. The deep rock has been generous of late.",
				"Well met. Every ingot here I dug for mine own self.",
				"Hail, friend. Mind thy footing in the tunnels.",
				"Good morrow. Ore and coin, that is the whole of my trade.",
				"Welcome. Thou hast the look of one who works a pick." );

			Add( new string[]{ "StoneCrafter", "Architect", "RealEstateBroker" },
				"Greetings. Dost thou plan to build?",
				"Well met. Good stone outlasts the mason who set it.",
				"Hail. Tell me thy design and I shall tell thee thy cost.",
				"Good morrow. A crooked wall is a crooked house forever.",
				"Welcome, friend. Every house begins with a single stone." );

			Add( "Tinker",
				"Greetings. Bring me what is broken and we shall see.",
				"Well met! There is little that a clever spring cannot mend.",
				"Hail. Mind the small parts, they roll away so.",
				"Good morrow. Traps, tools, trinkets -- name thy need.",
				"Welcome. I can make thee near anything, given wire enough." );

			Add( "TinkerGuildmaster",
				"Greetings, fellow tinker. What can I do for thee?",
				"Well met. The guild keeps its secrets, but not from its own.",
				"Hail. Show me thy craft and I shall show thee mine.",
				"Good morrow. Patience is the first tool a tinker owns.",
				"Welcome. There is always more to learn of the small works." );

			Add( new string[]{ "Jeweler", "GolemCrafter" },
				"Greetings. Hast thou an eye for fine things?",
				"Well met. Gemstones keep their worth when coin does not.",
				"Hail, friend. Gold and silver, cut and set, all here.",
				"Good morrow. Look close -- the flaw is always in the light.",
				"Welcome. Something bright for someone dear, mayhap?" );

			#endregion

			#region Magic and learning

			Add( new string[]{ "Mage", "HolyMage", "MageGuildmaster" },
				"Greetings, lovely friend! What magic dost thou seek?",
				"Well met. Mind thou dost not spill the reagents.",
				"Hail. The circles are ordered, the scrolls are fresh.",
				"Good morrow. Power is cheap here; wisdom is not for sale.",
				"Welcome. Speak thy need, and let the mana flow." );

			Add( "Alchemist",
				"Greetings. Take care what thou dost drink in here.",
				"Well met! The kegs are full and the fumes are strong.",
				"Hail, friend. Every potion honest, every bottle sealed.",
				"Good morrow. Reagents fresh from the field this very week.",
				"Welcome. One sip too many and thou shalt see the stars." );

			Add( "Herbalist",
				"Greetings. The garden has been kind this season.",
				"Well met. Root, leaf and seed -- all cut at the proper hour.",
				"Hail, friend. Nature keeps every remedy, if one knows where to look.",
				"Good morrow. Nightshade to thy left, and mind thy fingers.",
				"Welcome. What ails thee? I have somewhat green for it." );

			Add( "Scribe",
				"Greetings. Mind the wet ink, I pray thee.",
				"Well met. A steady hand is worth more than a quick one.",
				"Hail. Scrolls, pens and blank parchment, all fairly priced.",
				"Good morrow. What is written down outlives the one who wrote it.",
				"Welcome, friend. Shall I copy somewhat for thee?" );

			Add( "Mapmaker",
				"Greetings, traveller. Where wouldst thou go?",
				"Well met. Every coast on this parchment I have walked mine own self.",
				"Hail. A good map is worth ten guides and eats far less.",
				"Good morrow. The blank places are blank for good reason.",
				"Welcome. Point to a corner of the world and I shall chart it." );

			Add( new string[]{ "Monk", "KeeperOfChivalry" },
				"Greetings, and peace be upon thee.",
				"Well met, friend. Rest thy feet a while.",
				"Hail. Virtue asks little and gives much.",
				"Good morrow. Thou art welcome here, whatever thou hast done.",
				"Welcome. Speak, and I shall listen." );

			Add( new string[]{ "BaseHealer", "HealerGuildmaster", "Veterinarian" },
				"Greetings. Art thou hurt, friend?",
				"Well met. Sit thee down and let me look at that.",
				"Hail. Bandages and quiet, that is most of the cure.",
				"Good morrow. Thou art whole, and I am glad of it.",
				"Welcome. There is no wound here I have not seen twice." );

			#endregion

			#region Cloth, leather and craft

			Add( new string[]{ "Tailor", "Weaver", "TailorGuildmaster" },
				"Greetings. Thou art in need of better cloth, methinks.",
				"Well met! Mind the pins upon the table.",
				"Hail, friend. Every seam here is doubled and true.",
				"Good morrow. Tell me thy colour and I shall find thy cloth.",
				"Welcome. Thread and needle can mend most things." );

			Add( new string[]{ "LeatherWorker", "Tanner", "Furtrader", "Cobbler" },
				"Greetings. Hides fresh and well cured, all of them.",
				"Well met. Pay no mind to the smell, it fades by evening.",
				"Hail, friend. Leather forgives what plate will not.",
				"Good morrow. Good boots are the cheapest thing thou wilt ever buy.",
				"Welcome. Feel the grain of that -- honest work." );

			Add( new string[]{ "Carpenter", "Bowyer", "Shipwright" },
				"Greetings. Mind the shavings underfoot.",
				"Well met. Green wood warps; mine is seasoned three winters.",
				"Hail. Tell me what thou needest and I shall shape it.",
				"Good morrow. The grain tells thee where to cut, if thou listen.",
				"Welcome, friend. Every joint here is pegged, not glued." );

			Add( "Glassblower",
				"Greetings. Stand back from the furnace, I pray thee.",
				"Well met. Watch how it moves -- like honey, and twice as hot.",
				"Hail, friend. Bottles, flasks and finer things.",
				"Good morrow. One breath too hard and the whole piece is lost.",
				"Welcome. Fragile goods, fair prices." );

			Add( new string[]{ "HairStylist", "CustomHairstylist" },
				"Greetings! Sit thee down, this shall not take long.",
				"Well met. That hair hath seen a hard road, friend.",
				"Hail. A trim, a colour, or somewhat bolder?",
				"Good morrow. I have never yet made a head look worse.",
				"Welcome. Tell me how thou wouldst be seen." );

			#endregion

			#region Food, drink and land

			Add( new string[]{ "Baker", "Cook", "Miller" },
				"Greetings! The ovens have been going since before dawn.",
				"Well met. Smell that? Fresh out not an hour past.",
				"Hail, friend. Bread, pies and sweets, all warm yet.",
				"Good morrow. Thou lookest hungry, if I may say so.",
				"Welcome. Naught here is a day old, I promise thee." );

			Add( new string[]{ "TavernKeeper", "Barkeeper", "InnKeeper", "Waiter" },
				"Greetings, lovely friend! Wilt thou have a drink?",
				"Well met! Take a seat, take a mug, take thy ease.",
				"Hail! Thou hast walked far by the look of thee.",
				"Good morrow. The fire is lit and the ale is cold.",
				"Welcome, friend. Rooms above, drink below." );

			Add( new string[]{ "Farmer", "Rancher", "Beekeeper", "Butcher" },
				"Greetings. The land has done well by us this year.",
				"Well met. Fresh from the field this very morning.",
				"Hail, friend. Honest food, honest price.",
				"Good morrow. Mind the mud on thy way in.",
				"Welcome. Nothing here came from farther than yonder hill." );

			Add( new string[]{ "Fisherman", "FisherGuildmaster" },
				"Greetings. The catch was good, for once.",
				"Well met. Nets, poles and the day's haul, all fresh.",
				"Hail, friend. The sea gives and the sea takes.",
				"Good morrow. Thou shouldst have seen the one that got away.",
				"Welcome. Salt in the air and coin in the purse, that is a good day." );

			#endregion

			#region Wild and wandering

			Add( new string[]{ "Ranger", "RangerGuildmaster" },
				"Greetings. Thou art far from the road, friend.",
				"Well met. The woods are quieter than the city, and safer too.",
				"Hail. Keep thy bow strung and thine eyes open.",
				"Good morrow. I have walked every trail hereabouts.",
				"Welcome. Ask, and I shall tell thee what lies beyond the trees." );

			Add( new string[]{ "AnimalTrainer", "GypsyAnimalTrainer" },
				"Greetings. Mind the beasts, they are friendlier than they look.",
				"Well met! Every creature here is broken to the lead.",
				"Hail, friend. A good mount outlives a bad master.",
				"Good morrow. Speak softly and they shall follow thee anywhere.",
				"Welcome. Tell me what thou needest -- pack, mount or guard." );

			Add( new string[]{ "Bard", "BardGuildmaster", "GypsyMaiden" },
				"Greetings, lovely friend! Hast thou a moment for a song?",
				"Well met! Every instrument here is tuned and waiting.",
				"Hail. A good tune hath calmed worse things than thee.",
				"Good morrow. Music travels where swords may not.",
				"Welcome. Sit, listen, and part with a coin if it please thee." );

			Add( new string[]{ "Thief", "ThiefGuildmaster", "Vagabond" },
				"Greetings. Keep thy voice down, friend.",
				"Well met... though we never met, didst thou hear?",
				"Hail. Ask no questions and I shall tell thee no lies.",
				"Good morrow. Everything here was honestly come by. Mostly.",
				"Welcome. Mind thine own purse while thou art in here." );

			#endregion

			#region General trade

			Add( new string[]{ "Provisioner", "VarietyDealer", "MerchantGuildmaster" },
				"Greetings. What can I do for thee?",
				"Well met. If I have it not, thou dost not need it.",
				"Hail, friend. A little of everything, and enough of most.",
				"Good morrow. Tell me thy need and I shall find it on some shelf.",
				"Welcome. Browse freely, and buy if it please thee." );

			Add( new string[]{ "Banker", "GypsyBanker" },
				"Greetings. Thy coin is safe with us.",
				"Well met. Say the word 'balance' and I shall tell thee thy worth.",
				"Hail, friend. The vaults have never once been breached.",
				"Good morrow. Deposit, withdraw, or simply pass the time?",
				"Welcome. Gold sleeps better here than in thy pack." );

			Add( "WarriorGuildmaster",
				"Greetings. Thou hast the bearing of a fighter.",
				"Well met. Steel is learned by taking hits, not by talking.",
				"Hail. The yard is open if thou wouldst train.",
				"Good morrow. Courage first, skill second, luck always.",
				"Welcome. Stand straight and let me look at thee." );

			#endregion
		}
	}
}
