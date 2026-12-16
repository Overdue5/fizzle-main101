using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Custom.Shrink;

namespace Server.Events
{
	/* Fizzle: keeping a player's own gear safe during an event.
	 *
	 * When someone joins, everything they wear (except backpack, bank and
	 * mount) and everything in their backpack goes into a hidden storage
	 * container, and a hidden "event items deed" goes in their bank box (so it
	 * takes no backpack space). When they are knocked out, or the event ends,
	 * the event kit is deleted and every stored item goes back exactly where it
	 * was: worn items back on, pack items back in the same spots.
	 *
	 * Nothing is lost over a restart: the storage container and the deed are
	 * saved. If a player still has the deed when they're not in an event (say
	 * the server restarted mid-event), their items come back when they log in.
	 *
	 * Mounts: a player who joins on a mount gets off it. A living mount is
	 * shrunk into its statue and put in the bank; an ethereal goes in with the
	 * stored items. When their items come back they are put straight back on it.
	 */
	public class EventItemsDeed : Item
	{
		private Mobile m_Owner;
		private EventItemsStorage m_Storage;
		private List<Item> m_Equipped = new List<Item>();	// worn when stored
		private List<Item> m_Kit = new List<Item>();		// event gear to delete on restore
		private Item m_OwnMount;	// their ethereal, or the shrunk statue of their living mount

		[CommandProperty( AccessLevel.GameMaster )]
		public Mobile Owner { get { return m_Owner; } }

		[CommandProperty( AccessLevel.GameMaster )]
		public EventItemsStorage Storage { get { return m_Storage; } }

		public EventItemsDeed( Mobile owner ) : base( 0x14F0 )
		{
			m_Owner = owner;

			Name = "event items deed";
			Hue = 0x35;
			Weight = 0;
			LootType = LootType.Blessed;
			Movable = false;
			Visible = false;	// players don't see it in their bank

			m_Storage = new EventItemsStorage();
			m_Storage.Internalize();
		}

		public EventItemsDeed( Serial serial ) : base( serial )
		{
		}

		/// <summary>Moves the player's worn items and backpack contents into storage and puts this deed in their bank.</summary>
		public static EventItemsDeed StoreFrom( Mobile m )
		{
			Container pack = m.Backpack;
			BankBox bank = m.BankBox;

			if ( pack == null || bank == null )
				return null;

			EventItemsDeed deed = new EventItemsDeed( m );

			deed.StoreMount( m, bank );

			List<Item> worn = new List<Item>( m.Items );

			foreach ( Item item in worn )
			{
				if ( item == pack || item.Layer == Layer.Backpack || item.Layer == Layer.Bank || item.Layer == Layer.Mount
					|| item.Layer == Layer.Hair || item.Layer == Layer.FacialHair )
					continue;

				deed.m_Equipped.Add( item );
				deed.m_Storage.AddItem( item );
			}

			List<Item> carried = new List<Item>( pack.Items );

			foreach ( Item item in carried )
				deed.m_Storage.AddItem( item );

			bank.DropItem( deed );
			return deed;
		}

		/// <summary>Gets the player off their mount: an ethereal drops into the pack (stored with it), a living mount is shrunk into the bank.</summary>
		private void StoreMount( Mobile m, BankBox bank )
		{
			IMount mount = m.Mount;

			if ( mount is EtherealMount )
			{
				EtherealMount ethy = (EtherealMount)mount;

				ethy.Rider = null;	// back to its statue, in the backpack
				m_OwnMount = ethy;
			}
			else if ( mount is BaseMount )
			{
				BaseMount bm = (BaseMount)mount;

				bm.Rider = null;

				ShrunkPet statue = ShrinkHelper.Shrink( m, bm );

				if ( statue != null )
				{
					bank.DropItem( statue );
					m_OwnMount = statue;
				}
			}
		}

		/// <summary>Puts the player back on the mount they joined with.</summary>
		private void RemountOwn( Mobile m )
		{
			Item own = m_OwnMount;
			m_OwnMount = null;

			if ( own == null || own.Deleted || !m.Alive )
				return;

			if ( own is EtherealMount )
			{
				if ( m.Mount == null )
					( (EtherealMount)own ).Rider = m;
			}
			else if ( own is ShrunkPet )
			{
				ShrunkPet statue = (ShrunkPet)own;
				BaseCreature pet = statue.Pet;

				if ( pet == null || pet.Deleted )
					return;

				statue.Release( m, true );	// out of the statue, beside them (no message)

				if ( pet is BaseMount && m.Mount == null )
					( (BaseMount)pet ).Rider = m;
			}
		}

		/// <summary>Remembers an item of event gear, so it is deleted when the player gets their own items back.</summary>
		public void AddKit( Item item )
		{
			if ( item != null && !m_Kit.Contains( item ) )
				m_Kit.Add( item );
		}

		/// <summary>Deletes all event gear handed out so far (worn, in the pack, or anywhere else).</summary>
		public void ClearKit()
		{
			foreach ( Item kit in m_Kit )
			{
				if ( kit != null && !kit.Deleted )
					kit.Delete();
			}

			m_Kit.Clear();
		}

		/// <summary>Deletes the event gear and gives every stored item back. Deletes the deed.</summary>
		public void Restore()
		{
			Restore( true );
		}

		/// <summary>quiet: no "items returned" message (the event sends its own).</summary>
		public void Restore( bool tell )
		{
			Mobile m = m_Owner;

			if ( m == null || m.Deleted )
				return;

			ClearKit();

			// The robe you get when resurrected would block your own robe or cloak.
			Item robe = m.FindItemOnLayer( Layer.OuterTorso );

			if ( robe is DeathRobe )
				robe.Delete();

			Container pack = m.Backpack;

			if ( m_Storage != null && !m_Storage.Deleted )
			{
				List<Item> stored = new List<Item>( m_Storage.Items );

				foreach ( Item item in stored )
				{
					if ( m_Equipped.Contains( item ) && m.EquipItem( item ) )
						continue;

					if ( pack != null )
						pack.AddItem( item );	// keeps its old spot in the pack
					else
						item.MoveToWorld( m.Location, m.Map );
				}

				m_Storage.Delete();
			}

			m_Storage = null;
			m_Equipped.Clear();

			m.Blessed = false;
			m.Frozen = false;

			RemountOwn( m );

			if ( tell )
				m.SendMessage( 0x35, "Your event items have been returned." );

			Delete();
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from != m_Owner )
				return;

			if ( OneVsOne.IsJoiner( from ) )
				from.SendMessage( 0x35, "Your items are stored safely. You get them back when you're knocked out or the event ends." );
			else
				Restore();
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 1 ); // version 1: own mount

			writer.Write( m_OwnMount );

			writer.Write( m_Owner );
			writer.Write( m_Storage );
			writer.Write( m_Equipped, true );
			writer.Write( m_Kit, true );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			if ( version >= 1 )
				m_OwnMount = reader.ReadItem();

			m_Owner = reader.ReadMobile();
			m_Storage = reader.ReadItem() as EventItemsStorage;
			m_Equipped = reader.ReadStrongItemList();
			m_Kit = reader.ReadStrongItemList();
		}

		// -----------------------------------------------------------------
		//  GETTING ITEMS BACK AFTER A RESTART
		// -----------------------------------------------------------------

		public static void Initialize()
		{
			EventSink.Login += new LoginEventHandler( OnLogin );
		}

		/// <summary>Finds a player's deed (in their bank, or their backpack from before it moved), if they have one.</summary>
		public static EventItemsDeed Find( Mobile m )
		{
			if ( m == null )
				return null;

			EventItemsDeed deed = null;

			if ( m.BankBox != null )
				deed = m.BankBox.FindItemByType( typeof( EventItemsDeed ), false ) as EventItemsDeed;

			if ( deed == null && m.Backpack != null )
				deed = m.Backpack.FindItemByType( typeof( EventItemsDeed ), false ) as EventItemsDeed;

			return deed;
		}

		private static void OnLogin( LoginEventArgs e )
		{
			Mobile m = e.Mobile;

			if ( OneVsOne.IsJoiner( m ) )
				return;

			EventItemsDeed deed = Find( m );

			if ( deed != null && deed.Owner == m )
				Timer.DelayCall( TimeSpan.FromSeconds( 1.0 ), new TimerCallback( deed.Restore ) );
		}
	}

	/// <summary>Hidden container on the internal map that holds a player's own items during an event.</summary>
	public class EventItemsStorage : Container
	{
		public override int DefaultMaxWeight { get { return 0; } }
		public override int DefaultMaxItems { get { return 0; } }

		public EventItemsStorage() : base( 0xE75 )
		{
			Movable = false;
			Name = "event item storage";
		}

		public EventItemsStorage( Serial serial ) : base( serial )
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

	/* The gear every 1v1 fighter gets. Everything is blessed (nothing drops on
	 * death) and the bags and supplies weigh nothing, so nobody is overloaded.
	 */
	public static class EventKit
	{
		public const int Bandages = 50;
		public const int TotalMana = 25;
		public const int GreaterHeals = 25;
		public const int DeadlyPoisons = 5;
		public const int Invisibility = 5;
		public const int LesserExplosions = 25;
		public const int Refreshes = 10;
		public const int ScrollsEach = 25;
		public const ArmorProtectionLevel PlateProtection = ArmorProtectionLevel.Defense;
		public const WeaponDamageLevel WeaponDamage = WeaponDamageLevel.Power;	// "mid high": Ruin, Might, Force, [Power], Vanq
		public const int ReagentsEach = 100;
		public const int Arrows = 200;
		public const int Bolts = 200;

		/// <summary>Deletes any event gear the player still has and gives a fresh set.</summary>
		public static void Give( Mobile m, EventItemsDeed deed )
		{
			if ( m == null || deed == null )
				return;

			Container pack = m.Backpack;

			if ( pack == null )
				return;

			deed.ClearKit();

			// Full normal plate, worn.
			Wear( m, deed, Plate( m.Female ? (BaseArmor)new FemalePlateChest() : (BaseArmor)new PlateChest() ) );
			Wear( m, deed, Plate( new PlateLegs() ) );
			Wear( m, deed, Plate( new PlateArms() ) );
			Wear( m, deed, Plate( new PlateGloves() ) );
			Wear( m, deed, Plate( new PlateGorget() ) );
			Wear( m, deed, Plate( new PlateHelm() ) );

			// A surcoat in this player's own colour, so everyone can tell fighters apart.
			Surcoat surcoat = new Surcoat();
			surcoat.Hue = OneVsOne.SurcoatHue( m );
			Wear( m, deed, surcoat );

			if ( surcoat.Parent == m )
				surcoat.Movable = false;	// can't be taken off; deleted with the rest of the kit

			// 100 of each reagent.
			Bag regs = NewBag( deed, "reagents", 68 );	// green
			Fill( regs, deed, new BlackPearl( ReagentsEach ) );
			Fill( regs, deed, new Bloodmoss( ReagentsEach ) );
			Fill( regs, deed, new Garlic( ReagentsEach ) );
			Fill( regs, deed, new Ginseng( ReagentsEach ) );
			Fill( regs, deed, new MandrakeRoot( ReagentsEach ) );
			Fill( regs, deed, new Nightshade( ReagentsEach ) );
			Fill( regs, deed, new SpidersSilk( ReagentsEach ) );
			Fill( regs, deed, new SulfurousAsh( ReagentsEach ) );
			Put( pack, deed, regs );

			// 25 each of Flamestrike, Lightning, Greater Heal and Energy Bolt scrolls.
			Bag scrolls = NewBag( deed, "scrolls", 0 );
			Fill( scrolls, deed, new FlamestrikeScroll( ScrollsEach ) );
			Fill( scrolls, deed, new LightningScroll( ScrollsEach ) );
			Fill( scrolls, deed, new GreaterHealScroll( ScrollsEach ) );
			Fill( scrolls, deed, new EnergyBoltScroll( ScrollsEach ) );
			Put( pack, deed, scrolls );

			// A short PvP set (two or three per fighting style), all at Power damage, plus bows, ammo and two shields.
			Bag weapons = NewBag( deed, "weapons", 0x455 );
			BaseWeapon[] arms = new BaseWeapon[]
				{
					new Katana(), new Longsword(), new Halberd(), new Bardiche(),	// swords
					new Kryss(), new WarFork(), new ShortSpear(),					// fencing
					new WarMace(), new WarHammer(), new QuarterStaff(),			// mace fighting
					new Bow(), new Crossbow(), new HeavyCrossbow()					// archery
				};

			foreach ( BaseWeapon weapon in arms )
			{
				weapon.DamageLevel = WeaponDamage;
				weapon.Identified = true;
				weapon.Weight = 1;
				Fill( weapons, deed, weapon );
			}

			Fill( weapons, deed, new Buckler() );
			Fill( weapons, deed, new HeaterShield() );

			Fill( weapons, deed, new Arrow( Arrows ) );
			Fill( weapons, deed, new Bolt( Bolts ) );
			Put( pack, deed, weapons );

			// Potions.
			Bag potions = NewBag( deed, "potions", 0x2C );
			AddStack( potions, deed, new TotalManaPotion(), TotalMana );
			AddStack( potions, deed, new GreaterHealPotion(), GreaterHeals );
			AddStack( potions, deed, new DeadlyPoisonPotion(), DeadlyPoisons );
			AddStack( potions, deed, new InvisPotion(), Invisibility );	// the alchemy-crafted one
			AddStack( potions, deed, new LesserExplosionPotion(), LesserExplosions );
			AddStack( potions, deed, new RefreshPotion(), Refreshes );
			Put( pack, deed, potions );

			// Spellbook and bandages loose in the pack.
			Put( pack, deed, new FullSpellbook() );
			Put( pack, deed, new Bandage( Bandages ) );
		}

		private static Bag NewBag( EventItemsDeed deed, string name, int hue )
		{
			Bag bag = new Bag();
			bag.Name = name;
			bag.Hue = hue;
			bag.Weight = 0;
			bag.LootType = LootType.Blessed;
			deed.AddKit( bag );
			return bag;
		}

		private static void Prepare( EventItemsDeed deed, Item item )
		{
			item.LootType = LootType.Blessed;

			if ( !( item is BaseArmor ) && !( item is BaseWeapon ) )
				item.Weight = 0;

			deed.AddKit( item );
		}

		/// <summary>Kit plate is magic: Defense protection, already identified.</summary>
		private static BaseArmor Plate( BaseArmor armor )
		{
			armor.ProtectionLevel = PlateProtection;
			armor.Identified = true;
			return armor;
		}

		private static void Wear( Mobile m, EventItemsDeed deed, Item item )
		{
			Prepare( deed, item );

			// Someone too weak to wear a piece gets it in their pack instead.
			if ( !m.EquipItem( item ) && m.Backpack != null )
				m.Backpack.DropItem( item );
		}

		private static void Fill( Container bag, EventItemsDeed deed, Item item )
		{
			Prepare( deed, item );
			bag.DropItem( item );
		}

		private static void Put( Container pack, EventItemsDeed deed, Item item )
		{
			Prepare( deed, item );
			pack.DropItem( item );
		}

		/// <summary>One stack of potions in the bag.</summary>
		private static void AddStack( Container bag, EventItemsDeed deed, Item potion, int count )
		{
			potion.Stackable = true;
			potion.Amount = count;
			Fill( bag, deed, potion );
		}
	}
}
