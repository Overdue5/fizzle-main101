using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Server;
using Server.Commands;
using Server.Custom;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Commands
{
	/// <summary>
	/// Fizzle: .arm and .disarm
	///
	///   .arm                    equips your saved setup (or whatever .disarm last put away)
	///   .arm katana             equips one now, without changing the saved setup
	///   .arm right sword        always arm any sword in the right hand
	///   .arm left shield        always arm any shield in the left hand
	///   .arm right / .arm left  same, but target the exact item
	///   .arm list               shows the saved setup
	///   .arm clear [left|right] forgets it
	///   .disarm [left|right]    puts what you hold in your backpack
	///
	/// UO ties every item to one hand: one-handed weapons go in the right, shields,
	/// torches and two-handed weapons in the left. A choice made for the wrong hand
	/// is saved to the hand the item really uses, and the player is told.
	///
	/// The setup is per character and saved to Saves/World/ArmCommand/Setups.bin.
	/// </summary>
	public static class ArmCommand
	{
		// -----------------------------------------------------------------
		//  WEAPON KINDS  (any other word is matched against the item's own name)
		// -----------------------------------------------------------------

		private class Kind
		{
			public string[] Words;
			public Predicate<Item> Match;

			public Kind( Predicate<Item> match, params string[] words )
			{
				Match = match;
				Words = words;
			}
		}

		private static readonly Kind[] m_Kinds = new Kind[]
		{
			new Kind( delegate( Item i ) { return i is BaseWeapon && !IsTool( i ); },                     "weapon", "any" ),
			new Kind( delegate( Item i ) { return i is BaseSword && HasSkill( i, SkillName.Swords ); },   "sword", "swords" ),
			new Kind( delegate( Item i ) { return HasSkill( i, SkillName.Fencing ); },                    "fencing", "fence" ),
			new Kind( delegate( Item i ) { return HasSkill( i, SkillName.Macing ) && !IsTool( i ); },     "macing", "mace" ),
			new Kind( delegate( Item i ) { return i is BaseKnife; },                                      "knife" ),
			new Kind( delegate( Item i ) { return i is BaseAxe && !IsTool( i ); },                        "axe" ),
			new Kind( delegate( Item i ) { return i is BasePoleArm; },                                    "polearm" ),
			new Kind( delegate( Item i ) { return i is BaseSpear; },                                      "spear" ),
			new Kind( delegate( Item i ) { return i is BaseStaff; },                                      "staff" ),
			new Kind( delegate( Item i ) { return i is BaseRanged; },                                     "archery", "ranged" ),
			new Kind( delegate( Item i ) { return i is BaseRanged && ((BaseRanged)i).AmmoType == typeof( Arrow ); }, "bow" ),
			new Kind( delegate( Item i ) { return i is BaseRanged && ((BaseRanged)i).AmmoType == typeof( Bolt ); },  "crossbow", "xbow" ),
			new Kind( delegate( Item i ) { return i is BaseShield; },                                     "shield" ),
			new Kind( delegate( Item i ) { return i is BaseEquipableLight; },                             "light" ),
			new Kind( delegate( Item i ) { return i is Spellbook; },                                      "spellbook", "book" ),
			new Kind( delegate( Item i ) { return i is BaseWand; },                                       "wand" ),
		};

		private static bool HasSkill( Item item, SkillName skill )
		{
			BaseWeapon weapon = item as BaseWeapon;

			return weapon != null && weapon.DefSkill == skill;
		}

		/// <summary>Never picked by a general word; "wand" or "pickaxe" still finds them.</summary>
		private static bool IsTool( Item item )
		{
			return item is BaseWand || item is Pickaxe;
		}

		// -----------------------------------------------------------------
		//  SAVED SETUP
		// -----------------------------------------------------------------

		/// <summary>What one hand should hold: a word ("sword"), or one exact item.</summary>
		private class Choice
		{
			public string Word;     // "sword"; for an exact item, its type name (used if the item is lost)
			public string Label;    // what the player is shown
			public int Serial;      // the exact item, or 0 for a word
			public bool Shares;     // true if the other hand can be used too (always, except for two-handed weapons)
		}

		private class Setup
		{
			public Choice Right;
			public Choice Left;

			public bool Empty { get { return Right == null && Left == null; } }
		}

		private static Dictionary<int, Setup> m_Setups = new Dictionary<int, Setup>();

		// What .disarm last put away, so .arm works with nothing saved. Not kept over a restart.
		private static Dictionary<int, List<Item>> m_PutAway = new Dictionary<int, List<Item>>();

		private static string SavePath = Core.SavePath( "ArmCommand", "Setups.bin" );

		public static void Configure()
		{
			EventSink.WorldLoad += new WorldLoadEventHandler( OnLoad );
			EventSink.WorldSave += new WorldSaveEventHandler( OnSave );
		}

		public static void Initialize()
		{
			CommandSystem.Register( "Arm", AccessLevel.Player, new CommandEventHandler( Arm_OnCommand ) );
			CommandSystem.Register( "Disarm", AccessLevel.Player, new CommandEventHandler( Disarm_OnCommand ) );
		}

		// -----------------------------------------------------------------
		//  COMMANDS
		// -----------------------------------------------------------------

		[Usage( "Arm [weapon] | Arm <left|right> [weapon] | Arm list | Arm clear [left|right]" )]
		[Description( "Equips your saved weapons. Save one with 'arm right sword' or 'arm left shield', or use 'arm right' / 'arm left' and target the item. 'arm katana' equips one just once. 'arm list' shows what is saved, 'arm clear' forgets it." )]
		private static void Arm_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;
			string first = e.GetString( 0 );

			if ( e.Length == 0 )
			{
				ArmSaved( m );
			}
			else if ( Insensitive.Equals( first, "list" ) || Insensitive.Equals( first, "show" ) )
			{
				ShowSetup( m );
			}
			else if ( Insensitive.Equals( first, "clear" ) )
			{
				Layer hand = ParseHand( e.GetString( 1 ) );

				if ( e.Length > 1 && hand == Layer.Invalid )
					SendUsage( m );
				else
					ClearSetup( m, hand );
			}
			else if ( ParseHand( first ) != Layer.Invalid )
			{
				Layer hand = ParseHand( first );
				string word = JoinWords( e, 1 );

				if ( word.Length == 0 )
				{
					m.SendMessage( "Target the item to always arm in your {0} hand.", HandName( hand ) );
					m.Target = new ChooseTarget( hand );
				}
				else if ( word == "none" || word == "clear" )
				{
					ClearSetup( m, hand );
				}
				else
				{
					SaveWord( m, hand, word );
				}
			}
			else
			{
				string word = JoinWords( e, 0 );
				Item item = FindByWord( m, word, Layer.Invalid );

				if ( item == null )
					m.SendMessage( "You are not carrying anything called \"{0}\" to arm.", word );
				else
					Equip( m, item );
			}
		}

		[Usage( "Disarm [left|right]" )]
		[Description( "Puts what you are holding in your backpack, both hands or just one. Use Arm to take it back out." )]
		private static void Disarm_OnCommand( CommandEventArgs e )
		{
			Mobile m = e.Mobile;
			Layer hand = ParseHand( e.GetString( 0 ) );

			if ( e.Length > 0 && hand == Layer.Invalid )
			{
				m.SendMessage( "Usage: {0}disarm, {0}disarm left or {0}disarm right", CommandSystem.Prefix );
				return;
			}

			List<Item> held = new List<Item>();

			if ( hand != Layer.TwoHanded )
				AddHeld( m, Layer.OneHanded, held );

			if ( hand != Layer.OneHanded )
				AddHeld( m, Layer.TwoHanded, held );

			if ( held.Count == 0 )
			{
				m.SendMessage( hand == Layer.Invalid ? "You are not holding anything." : "You are not holding anything in that hand." );
				return;
			}

			if ( !BeginSwap( m ) )
				return;

			List<Item> putAway = new List<Item>();

			foreach ( Item item in held )
			{
				if ( PutAway( m, item ) )
					putAway.Add( item );
			}

			if ( putAway.Count > 0 )
				m_PutAway[m.Serial.Value] = putAway;
			else
				m.SendMessage( "You cannot put that away." );
		}

		private static void ArmSaved( Mobile m )
		{
			Setup setup = GetSetup( m );

			if ( setup == null )
			{
				ArmPutAway( m );
				return;
			}

			List<Item> items = new List<Item>();

			AddChoice( m, setup.Right, Layer.OneHanded, items );
			AddChoice( m, setup.Left, Layer.TwoHanded, items );

			if ( items.Count > 0 )
				Equip( m, items.ToArray() );
		}

		private static void AddChoice( Mobile m, Choice choice, Layer hand, List<Item> items )
		{
			if ( choice == null )
				return;

			Item item = FindChoice( m, choice, hand );

			if ( item != null )
				items.Add( item );
			else
				m.SendMessage( "You are not carrying your {0} hand choice: {1}.", HandName( hand ), choice.Label );
		}

		/// <summary>Nothing saved: take back out what .disarm put away.</summary>
		private static void ArmPutAway( Mobile m )
		{
			List<Item> last;
			List<Item> items = new List<Item>();

			if ( m_PutAway.TryGetValue( m.Serial.Value, out last ) )
			{
				foreach ( Item item in last )
				{
					if ( CanTake( m, item ) )
						items.Add( item );
				}
			}

			if ( items.Count == 0 )
				SendUsage( m );
			else
				Equip( m, items.ToArray() );
		}

		// -----------------------------------------------------------------
		//  SAVING A CHOICE
		// -----------------------------------------------------------------

		private static void SaveWord( Mobile m, Layer hand, string word )
		{
			// Prefer one that fits the hand asked for ("axe" can be either).
			Item item = FindByWord( m, word, hand );

			if ( item == null )
				item = FindByWord( m, word, Layer.Invalid );

			if ( item == null )
			{
				m.SendMessage( "You are not carrying anything called \"{0}\". Carry one when you set it, so it can be checked.", word );
				return;
			}

			Choice choice = new Choice();

			choice.Word = word;
			choice.Label = "any " + word;

			SaveChoice( m, hand, item, choice );
		}

		private static void SaveItem( Mobile m, Layer hand, Item item )
		{
			Choice choice = new Choice();

			choice.Word = item.GetType().Name.ToLower();
			choice.Label = DisplayName( item );
			choice.Serial = item.Serial.Value;

			SaveChoice( m, hand, item, choice );
		}

		private static void SaveChoice( Mobile m, Layer asked, Item item, Choice choice )
		{
			Setup setup = GetSetup( m );

			if ( setup == null )
				m_Setups[m.Serial.Value] = setup = new Setup();

			choice.Shares = SharesHands( item );

			if ( item.Layer == Layer.OneHanded )
			{
				setup.Right = choice;

				if ( setup.Left != null && !setup.Left.Shares )
				{
					m.SendMessage( "Your left hand choice ({0}) needs both hands, so it was cleared.", setup.Left.Label );
					setup.Left = null;
				}
			}
			else
			{
				setup.Left = choice;

				if ( setup.Right != null && !choice.Shares )
				{
					m.SendMessage( "That needs both hands, so your right hand choice ({0}) was cleared.", setup.Right.Label );
					setup.Right = null;
				}
			}

			if ( item.Layer != asked )
				m.SendMessage( "That can only be held in the {0} hand, so it was saved there.", HandName( item.Layer ) );

			m.SendMessage( "{0}arm will now always equip {1} in your {2} hand.", CommandSystem.Prefix, choice.Label, HandName( item.Layer ) );
		}

		private static void ClearSetup( Mobile m, Layer hand )
		{
			Setup setup = GetSetup( m );

			if ( setup != null )
			{
				if ( hand != Layer.TwoHanded )
					setup.Right = null;

				if ( hand != Layer.OneHanded )
					setup.Left = null;

				if ( setup.Empty )
					m_Setups.Remove( m.Serial.Value );
			}

			if ( hand == Layer.Invalid )
				m.SendMessage( "Your saved weapons have been cleared." );
			else
				m.SendMessage( "Your saved {0} hand choice has been cleared.", HandName( hand ) );
		}

		private static void ShowSetup( Mobile m )
		{
			Setup setup = GetSetup( m );

			m.SendMessage( "Right hand: {0}", setup != null && setup.Right != null ? setup.Right.Label : "nothing saved" );
			m.SendMessage( "Left hand: {0}", setup != null && setup.Left != null ? setup.Left.Label : "nothing saved" );
		}

		private static Setup GetSetup( Mobile m )
		{
			Setup setup;

			return m_Setups.TryGetValue( m.Serial.Value, out setup ) ? setup : null;
		}

		private class ChooseTarget : Target
		{
			private Layer m_Hand;

			public ChooseTarget( Layer hand ) : base( -1, false, TargetFlags.None )
			{
				m_Hand = hand;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				Item item = targeted as Item;

				if ( item == null || !item.IsChildOf( from ) )
					from.SendMessage( "That must be in your hands or your backpack." );
				else if ( !IsHandItem( item ) )
					from.SendMessage( "You cannot hold that in your hands." );
				else
					SaveItem( from, m_Hand, item );
			}
		}

		// -----------------------------------------------------------------
		//  FINDING ITEMS
		// -----------------------------------------------------------------

		private static bool IsHandItem( Item item )
		{
			return item.Layer == Layer.OneHanded || item.Layer == Layer.TwoHanded;
		}

		/// <summary>Everything but a two-handed weapon (or similar) leaves the other hand usable.</summary>
		private static bool SharesHands( Item item )
		{
			return item.Layer == Layer.OneHanded || item is BaseShield || item is BaseEquipableLight;
		}

		/// <summary>In the player's hands already, or somewhere in the backpack they could drag it from.</summary>
		private static bool CanTake( Mobile m, Item item )
		{
			if ( item == null || item.Deleted || !IsHandItem( item ) )
				return false;

			if ( item.Parent == m )
				return true;

			LRReason reject = LRReason.Inspecific;

			return m.Backpack != null && item.IsChildOf( m.Backpack ) && item.VerifyMove( m )
				&& item.IsAccessibleTo( m ) && item.CheckLift( m, item, ref reject );
		}

		private static Item FindChoice( Mobile m, Choice choice, Layer hand )
		{
			if ( choice.Serial != 0 )
			{
				Item item = World.FindItem( choice.Serial );

				if ( CanTake( m, item ) && item.Layer == hand )
					return item;
			}

			return FindByWord( m, choice.Word, hand );
		}

		/// <summary>
		/// Finds an item for a word. What is already in the hands wins, then the first in the
		/// backpack. An item with exactly that name beats one that is only of that kind.
		/// </summary>
		private static Item FindByWord( Mobile m, string word, Layer hand )
		{
			List<Item> items = new List<Item>();

			AddHeld( m, Layer.OneHanded, items );
			AddHeld( m, Layer.TwoHanded, items );

			if ( m.Backpack != null )
				items.AddRange( m.Backpack.FindItemsByType<Item>( true ) );

			Kind kind = FindKind( word );
			Item ofKind = null;

			foreach ( Item item in items )
			{
				if ( hand != Layer.Invalid && item.Layer != hand )
					continue;

				if ( !IsHandItem( item ) )
					continue;

				bool named = IsNamed( item, word );

				if ( !named && ( ofKind != null || kind == null || !kind.Match( item ) ) )
					continue;

				if ( !CanTake( m, item ) )
					continue;

				// Any one of the kind will do if it is already in hand: don't swap it out.
				if ( named || item.Parent == m )
					return item;

				ofKind = item;
			}

			return ofKind;
		}

		private static Kind FindKind( string word )
		{
			foreach ( Kind kind in m_Kinds )
			{
				foreach ( string w in kind.Words )
				{
					if ( w == word )
						return kind;
				}
			}

			return null;
		}

		private static bool IsNamed( Item item, string word )
		{
			return Squash( item.GetType().Name ) == word || Squash( item.Name ) == word || Squash( item.ItemData.Name ) == word;
		}

		private static void AddHeld( Mobile m, Layer hand, List<Item> list )
		{
			Item item = m.FindItemOnLayer( hand );

			if ( item != null )
				list.Add( item );
		}

		// -----------------------------------------------------------------
		//  EQUIPPING
		// -----------------------------------------------------------------

		/// <summary>The same limits as dragging items by hand: alive, not stoned, no trade open, action delay.</summary>
		private static bool BeginSwap( Mobile m )
		{
			if ( !m.CheckAlive() || m.Backpack == null )
				return false;

			if ( StoneSystem.IsStoned( m ) )
			{
				m.SendMessage( "You are turned to stone." );
				return false;
			}

			if ( m.AccessLevel < AccessLevel.GameMaster )
			{
				if ( m.HasTrade )
				{
					m.SendMessage( "You cannot do that while you have a trade open." );
					return false;
				}

				if ( DateTime.Now < m.NextActionTime )
				{
					m.SendActionMessage();
					return false;
				}
			}

			m.NextActionTime = DateTime.Now + Mobile.ActionDelay;
			m.DisruptiveAction();

			return true;
		}

		private static bool PutAway( Mobile m, Item item )
		{
			if ( !item.VerifyMove( m ) || !m.OnDragLift( item ) || !item.OnDragLift( m ) )
				return false;

			m.Backpack.DropItem( item );
			return true;
		}

		private static void Equip( Mobile m, params Item[] wanted )
		{
			List<Item> equip = new List<Item>();

			foreach ( Item item in wanted )
			{
				if ( item.Parent != m )
					equip.Add( item );
			}

			if ( equip.Count == 0 )
			{
				m.SendMessage( "You are already holding that." );
				return;
			}

			// Disarmed by a special move: nothing could be equipped, so don't empty the hands.
			if ( !m.CanBeginAction( typeof( BaseWeapon ) ) )
			{
				m.SendMessage( "You cannot arm yourself yet." );
				return;
			}

			PlayerMobile pm = m as PlayerMobile;

			foreach ( Item item in equip )
			{
				// Says why itself.
				if ( pm != null && pm.DuelContext != null && !pm.DuelContext.AllowItemEquip( m, item ) )
					return;
			}

			if ( !BeginSwap( m ) )
				return;

			// Clear only the hands that are in the way.
			List<Item> held = new List<Item>();
			List<Item> removed = new List<Item>();

			AddHeld( m, Layer.OneHanded, held );
			AddHeld( m, Layer.TwoHanded, held );

			foreach ( Item old in held )
			{
				bool inTheWay = false;

				foreach ( Item item in equip )
				{
					if ( old.Layer == item.Layer || !SharesHands( old ) || !SharesHands( item ) )
						inTheWay = true;
				}

				if ( !inTheWay )
					continue;

				if ( PutAway( m, old ) )
				{
					removed.Add( old );
				}
				else
				{
					m.SendMessage( "You cannot put away what you are holding." );
					PutBack( m, removed );
					return;
				}
			}

			bool failed = false;

			foreach ( Item item in equip )
			{
				if ( !m.EquipItem( item ) )
				{
					m.SendMessage( "You cannot arm {0}.", DisplayName( item ) );
					failed = true;
				}
			}

			// Too weak for the new weapon, say: take the old one back rather than stand there bare-handed.
			if ( failed )
				PutBack( m, removed );
		}

		private static void PutBack( Mobile m, List<Item> removed )
		{
			foreach ( Item old in removed )
			{
				Item right = m.FindItemOnLayer( Layer.OneHanded );
				Item left = m.FindItemOnLayer( Layer.TwoHanded );

				bool free = ( old.Layer == Layer.OneHanded ? right : left ) == null;
				bool fits = ( right == null && left == null ) || ( SharesHands( old ) && ( left == null || SharesHands( left ) ) );

				if ( free && fits )
					m.EquipItem( old );
			}
		}

		// -----------------------------------------------------------------
		//  WORDS
		// -----------------------------------------------------------------

		private static Layer ParseHand( string word )
		{
			if ( Insensitive.Equals( word, "right" ) )
				return Layer.OneHanded;

			if ( Insensitive.Equals( word, "left" ) )
				return Layer.TwoHanded;

			return Layer.Invalid;
		}

		private static string HandName( Layer hand )
		{
			return hand == Layer.OneHanded ? "right" : "left";
		}

		/// <summary>"Viking Sword" -> "vikingsword", so spaces and capitals never matter.</summary>
		private static string Squash( string text )
		{
			if ( text == null )
				return "";

			return text.Replace( " ", "" ).Replace( "'", "" ).ToLower();
		}

		private static string JoinWords( CommandEventArgs e, int start )
		{
			StringBuilder sb = new StringBuilder();

			for ( int i = start; i < e.Length; ++i )
				sb.Append( e.GetString( i ) );

			return Squash( sb.ToString() );
		}

		private static string DisplayName( Item item )
		{
			return item.Name != null ? item.Name : "your " + item.ItemData.Name;
		}

		private static void SendUsage( Mobile m )
		{
			m.SendMessage( "Save your weapons first: {0}arm right sword, {0}arm left shield, or {0}arm right / {0}arm left to target one.", CommandSystem.Prefix );
			m.SendMessage( "Then {0}arm equips them. Also: {0}arm katana (just once), {0}arm list, {0}arm clear.", CommandSystem.Prefix );
		}

		// -----------------------------------------------------------------
		//  SAVE / LOAD
		// -----------------------------------------------------------------

		private static void OnSave( WorldSaveEventArgs e )
		{
			try
			{
				string dir = Path.GetDirectoryName( SavePath );

				if ( !Directory.Exists( dir ) )
					Directory.CreateDirectory( dir );

				// Deleted characters are dropped here.
				List<int> keep = new List<int>();

				foreach ( int serial in m_Setups.Keys )
				{
					if ( World.FindMobile( serial ) != null )
						keep.Add( serial );
				}

				using ( FileStream fs = new FileStream( SavePath, FileMode.Create, FileAccess.Write ) )
				{
					BinaryWriter w = new BinaryWriter( fs );

					w.Write( (int)0 ); // version
					w.Write( keep.Count );

					foreach ( int serial in keep )
					{
						w.Write( serial );
						WriteChoice( w, m_Setups[serial].Right );
						WriteChoice( w, m_Setups[serial].Left );
					}

					w.Flush();
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "ArmCommand: failed to save setups: {0}", ex.Message );
			}
		}

		private static void OnLoad()
		{
			m_Setups.Clear();

			if ( !File.Exists( SavePath ) )
				return;

			try
			{
				using ( FileStream fs = new FileStream( SavePath, FileMode.Open, FileAccess.Read ) )
				{
					BinaryReader r = new BinaryReader( fs );

					r.ReadInt32(); // version
					int count = r.ReadInt32();

					for ( int i = 0; i < count; ++i )
					{
						int serial = r.ReadInt32();
						Setup setup = new Setup();

						setup.Right = ReadChoice( r );
						setup.Left = ReadChoice( r );

						m_Setups[serial] = setup;
					}
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "ArmCommand: failed to load setups: {0}", ex.Message );
			}
		}

		private static void WriteChoice( BinaryWriter w, Choice choice )
		{
			w.Write( choice != null );

			if ( choice == null )
				return;

			w.Write( choice.Word );
			w.Write( choice.Label );
			w.Write( choice.Serial );
			w.Write( choice.Shares );
		}

		private static Choice ReadChoice( BinaryReader r )
		{
			if ( !r.ReadBoolean() )
				return null;

			Choice choice = new Choice();

			choice.Word = r.ReadString();
			choice.Label = r.ReadString();
			choice.Serial = r.ReadInt32();
			choice.Shares = r.ReadBoolean();

			return choice;
		}
	}
}
