using System;
using System.Collections;
using System.Collections.Generic;
using Server;
using Server.ContextMenus;
using Server.Engines.PartySystem;
using Server.Engines.Quests;
using Server.Engines.Quests.Doom;
using Server.Engines.Quests.Haven;
using Server.Guilds;
using Server.Misc;
using Server.Mobiles;
using Server.Network;

namespace Server.Items
{
	public interface IDevourer
	{
		bool Devour( Corpse corpse );
	}

	[Flags]
	public enum CorpseFlag
	{
		None					= 0x00000000,

		/// <summary>
		/// Has this corpse been carved?
		/// </summary>
		Carved					= 0x00000001,

		/// <summary>
		/// If true, this corpse will not turn into bones
		/// </summary>
		NoBones					= 0x00000002,

		/// <summary>
		/// If true, the corpse has turned into bones
		/// </summary>
		IsBones					= 0x00000004,

		/// <summary>
		/// Has this corpse yet been visited by a taxidermist?
		/// </summary>
		VisitedByTaxidermist	= 0x00000008,

		/// <summary>
		/// Has this corpse yet been used to channel spiritual energy? (AOS Spirit Speak)
		/// </summary>
		Channeled				= 0x00000010,

		/// <summary>
		/// Was the owner criminal when he died?
		/// </summary>
		Criminal				= 0x00000020,

		/// <summary>
		/// Has this corpse been animated?
		/// </summary>
		Animated				= 0x00000040,

		/// <summary>
		/// Has this corpse been self looted?
		/// </summary>
		SelfLooted				= 0x00000080,
	}

	public class Corpse : Container, ICarvable
	{
		private Mobile				m_Owner;				// Whos corpse is this?
		private Mobile				m_Killer;				// Who killed the owner?
		private CorpseFlag			m_Flags;				// @see CorpseFlag

		private List<Mobile>		m_Looters;				// Who's looted this corpse?
		private List<Item>			m_EquipItems;			// List of dropped equipment when the owner died. Ingame, these items display /on/ the corpse, not just inside
		private List<Item>			m_RestoreEquip;			// List of items equipped when the owner died. Includes insured and blessed items.
		private List<Mobile>		m_Aggressors;			// Anyone from this list will be able to loot this corpse; we attacked them, or they attacked us when we were freely attackable

		private string				m_CorpseName;			// Value of the CorpseNameAttribute attached to the owner when he died -or- null if the owner had no CorpseNameAttribute; use "the remains of ~name~"
		private IDevourer			m_Devourer;				// The creature that devoured this corpse

		// For notoriety:
		private AccessLevel			m_AccessLevel;			// Which AccessLevel the owner had when he died
		private Guild				m_Guild;				// Which Guild the owner was in when he died
		private int					m_Kills;				// How many kills the owner had when he died

		private DateTime			m_TimeOfDeath;			// What time was this corpse created?

		private HairInfo			m_Hair;					// This contains the hair of the owner
		private FacialHairInfo		m_FacialHair;			// This contains the facial hair of the owner

		// For Forensics Evaluation
		public string				m_Forensicist;			// Name of the first PlayerMobile who used Forensic Evaluation on the corpse

		public static readonly TimeSpan MonsterLootRightSacrifice = TimeSpan.FromMinutes( 2.0 );

		public static readonly TimeSpan InstancedCorpseTime = TimeSpan.FromMinutes( 3.0 );

		[CommandProperty( AccessLevel.GameMaster )]
		public virtual bool InstancedCorpse
		{
			get
			{
				if ( !Core.SE )
					return false;

				return ( DateTime.Now < (m_TimeOfDeath + InstancedCorpseTime) );
			}
		}

		private Dictionary<Item, InstancedItemInfo> m_InstancedItems;

		private class InstancedItemInfo
		{
			private Mobile m_Mobile;
			private Item m_Item;

			private bool m_Perpetual;   //Needed for Rummaged stuff.  CONTRARY to the Patchlog, cause a later FoF contradicts it.  Verify on OSI.
			public bool Perpetual { get { return m_Perpetual; } set { m_Perpetual = value; } }

			public InstancedItemInfo( Item i, Mobile m )
			{
				m_Item = i;
				m_Mobile = m;
			}

			public bool IsOwner( Mobile m )
			{
				if ( m_Item.LootType == LootType.Cursed )   //Cursed Items are part of everyone's instanced corpse... (?)
					return true;

				if ( m == null )
					return false;   //sanity

				if ( m_Mobile == m )
					return true;

				Party myParty = Party.Get( m_Mobile );

				return (myParty != null && myParty == Party.Get( m ));
			}
		}

		public override bool IsChildVisibleTo( Mobile m, Item child )
		{
			if ( !m.Player || m.AccessLevel > AccessLevel.Player )   //Staff and creatures not subject to instancing.
				return true;

			if ( m_InstancedItems != null )
			{
				InstancedItemInfo info;

				if ( m_InstancedItems.TryGetValue( child, out info ) && (InstancedCorpse || info.Perpetual) )
				{
					return info.IsOwner( m );   //IsOwner checks Party stuff.
				}
			}

			return true;
		}

		private void AssignInstancedLoot()
		{
			if ( m_Aggressors.Count == 0 || this.Items.Count == 0 )
				return;

			if ( m_InstancedItems == null )
				m_InstancedItems = new Dictionary<Item, InstancedItemInfo>();

			List<Item> m_Stackables = new List<Item>();
			List<Item> m_Unstackables = new List<Item>();

			for ( int i = 0; i < this.Items.Count; i++ )
			{
				Item item = this.Items[i];

				if ( item.LootType != LootType.Cursed ) //Don't have curesd items take up someone's item spot.. (?)
				{
					if ( item.Stackable )
						m_Stackables.Add( item );
					else
						m_Unstackables.Add( item );
				}
			}

			List<Mobile> attackers = new List<Mobile>( m_Aggressors );

			for ( int i = 1; i < attackers.Count -1; i++ )  //randomize
			{
				int rand = Utility.Random( i + 1 );

				Mobile temp = attackers[rand];
				attackers[rand] = attackers[i];
				attackers[i] = temp;
			}

			//stackables first, for the remaining stackables, have those be randomly added after

			for ( int i = 0; i < m_Stackables.Count; i++ )
			{
				Item item = m_Stackables[i];

				if ( item.Amount >= attackers.Count )
				{
					int amountPerAttacker = (item.Amount / attackers.Count);
					int remainder = (item.Amount % attackers.Count);

					for ( int j = 0; j < ((remainder == 0) ? attackers.Count -1 : attackers.Count); j++ )
					{
						Item splitItem = Mobile.LiftItemDupe( item, item.Amount - amountPerAttacker );  //LiftItemDupe automagically adds it as a child item to the corpse

						m_InstancedItems.Add( splitItem, new InstancedItemInfo( splitItem, attackers[j] ) );

						//What happens to the remaining portion?  TEMP FOR NOW UNTIL OSI VERIFICATION:  Treat as Single Item.
					}

					if ( remainder == 0 )
					{
						m_InstancedItems.Add( item, new InstancedItemInfo( item, attackers[attackers.Count - 1] ) );
						//Add in the original item (which has an equal amount as the others) to the instance for the last attacker, cause it wasn't added above.
					}
					else
					{
						m_Unstackables.Add( item );
					}
				}
				else
				{
					//What happens in this case?  TEMP FOR NOW UNTIL OSI VERIFICATION:  Treat as Single Item.
					m_Unstackables.Add( item );
				}
			}

			for ( int i = 0; i < m_Unstackables.Count; i++ )
			{
				Mobile m = attackers[i % attackers.Count];
				Item item = m_Unstackables[i];

				m_InstancedItems.Add( item, new InstancedItemInfo( item, m ) );
			}
		}

		public void AddCarvedItem( Item carved, Mobile carver )
		{
			this.DropItem( carved );

			if ( this.InstancedCorpse )
			{
				if ( m_InstancedItems == null )
					m_InstancedItems = new Dictionary<Item, InstancedItemInfo>();

				m_InstancedItems.Add( carved, new InstancedItemInfo( carved, carver ) );
			}
		}

		public override bool IsDecoContainer
		{
			get{ return false; }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public DateTime TimeOfDeath
		{
			get{ return m_TimeOfDeath; }
			set{ m_TimeOfDeath = value; }
		}

		public override bool DisplayWeight { get { return false; } }

		public HairInfo Hair { get { return m_Hair; } }
		public FacialHairInfo FacialHair { get { return m_FacialHair; } }

		[CommandProperty( AccessLevel.GameMaster )]
		public bool IsBones
		{
			get { return GetFlag( CorpseFlag.IsBones ); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public bool Devoured
		{
			get { return (m_Devourer != null); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public bool Carved
		{
			get{ return GetFlag( CorpseFlag.Carved ); }
			set { SetFlag( CorpseFlag.Carved, value ); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public bool VisitedByTaxidermist
		{
			get { return GetFlag( CorpseFlag.VisitedByTaxidermist ); }
			set { SetFlag( CorpseFlag.VisitedByTaxidermist, value ); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public bool Channeled
		{
			get { return GetFlag( CorpseFlag.Channeled ); }
			set { SetFlag( CorpseFlag.Channeled, value ); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public bool Animated
		{
			get { return GetFlag( CorpseFlag.Animated ); }
			set { SetFlag( CorpseFlag.Animated, value ); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public bool SelfLooted
		{
			get { return GetFlag( CorpseFlag.SelfLooted ); }
			set { SetFlag( CorpseFlag.SelfLooted, value ); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public AccessLevel AccessLevel
		{
			get{ return m_AccessLevel; }
		}

		public List<Mobile> Aggressors
		{
			get{ return m_Aggressors; }
		}

		public List<Mobile> Looters
		{
			get{ return m_Looters; }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public Mobile Killer
		{
			get{ return m_Killer; }
		}

		public List<Item> EquipItems
		{
			get{ return m_EquipItems; }
		}

		public List<Item> RestoreEquip
		{
			get { return m_RestoreEquip; }
			set { m_RestoreEquip = value; }
		}

		public Guild Guild
		{
			get{ return m_Guild; }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public int Kills
		{
			get{ return m_Kills; }
			set{ m_Kills = value; }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public bool Criminal
		{
			get { return GetFlag( CorpseFlag.Criminal ); }
			set { SetFlag( CorpseFlag.Criminal, value ); }
		}

		[CommandProperty( AccessLevel.GameMaster )]
		public Mobile Owner
		{
			get{ return m_Owner; }
		}

		public void TurnToBones()
		{
			if ( Deleted )
				return;

			ProcessDelta();
			SendRemovePacket();
			ItemID = Utility.Random( 0xECA, 9 ); // bone graphic
			Hue = 0;
			ProcessDelta();

			SetFlag( CorpseFlag.NoBones, true );
			SetFlag( CorpseFlag.IsBones, true );

			BeginDecay( m_BoneDecayTime );
		}

		private static TimeSpan m_DefaultDecayTime = TimeSpan.FromMinutes( 7.0 );
		private static TimeSpan m_BoneDecayTime = TimeSpan.FromMinutes( 7.0 );

		private Timer m_DecayTimer;
		private DateTime m_DecayTime;

		public void BeginDecay( TimeSpan delay )
		{
			if ( m_DecayTimer != null )
				m_DecayTimer.Stop();

			m_DecayTime = DateTime.Now + delay;

			m_DecayTimer = new InternalTimer( this, delay );
			m_DecayTimer.Start();
		}

		public override void OnAfterDelete()
		{
			if ( m_DecayTimer != null )
				m_DecayTimer.Stop();

			m_DecayTimer = null;
		}

		private class InternalTimer : Timer
		{
			private Corpse m_Corpse;

			public InternalTimer( Corpse c, TimeSpan delay ) : base( delay )
			{
				m_Corpse = c;
				Priority = TimerPriority.FiveSeconds;
			}

			protected override void OnTick()
			{
				if ( !m_Corpse.GetFlag( CorpseFlag.NoBones ) )
					m_Corpse.TurnToBones();
				else
					m_Corpse.Delete();
			}
		}

		public static string GetCorpseName( Mobile m )
		{
			if ( m is BaseCreature )
			{
				BaseCreature bc = (BaseCreature)m;

				if ( bc.CorpseNameOverride != null )
					return bc.CorpseNameOverride;
			}

			Type t = m.GetType();

			object[] attrs = t.GetCustomAttributes( typeof( CorpseNameAttribute ), true );

			if ( attrs != null && attrs.Length > 0 )
			{
				CorpseNameAttribute attr = attrs[0] as CorpseNameAttribute;

				if ( attr != null )
					return attr.Name;
			}

			return null;
		}

		public static void Initialize()
		{
			Mobile.CreateCorpseHandler += new CreateCorpseHandler( Mobile_CreateCorpseHandler );
		}

		public static Container Mobile_CreateCorpseHandler( Mobile owner, HairInfo hair, FacialHairInfo facialhair, List<Item> initialContent, List<Item> equipItems )
		{
			// Fizzle: a stoned mobile gets its real colours back before the corpse
			// copies them -- body, hair, beard and every worn item.
			if ( Server.Custom.StoneSystem.ReleaseOnDeath( owner ) )
			{
				if ( hair != null )
					hair.Hue = owner.HairHue;

				if ( facialhair != null )
					facialhair.Hue = owner.FacialHairHue;
			}

			bool shouldFillCorpse = true;

			//if ( owner is BaseCreature )
			//	shouldFillCorpse = !((BaseCreature)owner).IsBonded;

			Corpse c;
			if( owner is MilitiaFighter )
				c = new MilitiaFighterCorpse( owner, hair, facialhair, shouldFillCorpse ? equipItems : new List<Item>() );
			else
				c = new Corpse( owner, hair, facialhair, shouldFillCorpse ? equipItems : new List<Item>() );

			owner.Corpse = c;

			if ( shouldFillCorpse )
			{
				for ( int i = 0; i < initialContent.Count; ++i )
				{
					Item item = initialContent[i];

					if ( owner.Player && item.Parent == owner.Backpack )
						c.AddItem( item );
					else
						c.DropItem( item );

					/* Record where everything came from, on every expansion.
					 *
					 * Stock only did this under Core.AOS, so on a pre-AoS shard
					 * the corpse remembered nothing -- SelfLoot skips any item
					 * with no restore info, which meant gathering your own corpse
					 * silently moved nothing at all.
					 */
					if ( owner.Player )
						c.SetRestoreInfo( item, item.Location );
				}

				if ( Core.SE && !owner.Player )
				{
					c.AssignInstancedLoot();
				}
				else
				{
					// Likewise: without this the corpse cannot re-equip anything,
					// because RestoreEquip stays null.
					PlayerMobile pm = owner as PlayerMobile;

					if ( pm != null )
						c.RestoreEquip = pm.EquipSnapshot;
				}
			}
			else
			{
				c.Carved = true; // TODO: Is it needed?
			}

			Point3D loc = owner.Location;
			Map map = owner.Map;

			if ( map == null || map == Map.Internal )
			{
				loc = owner.LogoutLocation;
				map = owner.LogoutMap;
			}

			c.MoveToWorld( loc, map );

			return c;
		}

		// Why was this public?
		// public override bool IsPublicContainer{ get{ return true; } }

		public Corpse( Mobile owner, List<Item> equipItems ) : this( owner, null, null, equipItems )
		{
		}

		public Corpse( Mobile owner, HairInfo hair, FacialHairInfo facialhair, List<Item> equipItems )
			: base( 0x2006 )
		{
			// To supress console warnings, stackable must be true
			Stackable = true;
			Amount = owner.Body; // protocol defines that for itemid 0x2006, amount=body
			Stackable = false;

			Movable = false;
			Hue = owner.Hue;
			Direction = owner.Direction;
			Name = owner.Name;

			m_Owner = owner;

			m_CorpseName = GetCorpseName( owner );

			m_TimeOfDeath = DateTime.Now;

			m_AccessLevel = owner.AccessLevel;
			m_Guild = owner.Guild as Guild;
			m_Kills = owner.Kills;
			SetFlag( CorpseFlag.Criminal, owner.Criminal );

			m_Hair = hair;
			m_FacialHair = facialhair;

			// This corpse does not turn to bones if: the owner is not a player
			SetFlag( CorpseFlag.NoBones, !owner.Player );

			m_Looters = new List<Mobile>();
			m_EquipItems = equipItems;

			m_Aggressors = new List<Mobile>( owner.Aggressors.Count + owner.Aggressed.Count );
			//bool addToAggressors = !( owner is BaseCreature );

			bool isBaseCreature = (owner is BaseCreature);

			TimeSpan lastTime = TimeSpan.MaxValue;

			for ( int i = 0; i < owner.Aggressors.Count; ++i )
			{
				AggressorInfo info = owner.Aggressors[i];

				if ( (DateTime.Now - info.LastCombatTime) < lastTime )
				{
					m_Killer = info.Attacker;
					lastTime = (DateTime.Now - info.LastCombatTime);
				}

				if ( !isBaseCreature && !info.CriminalAggression )
					m_Aggressors.Add( info.Attacker );
			}

			for ( int i = 0; i < owner.Aggressed.Count; ++i )
			{
				AggressorInfo info = owner.Aggressed[i];

				if ( (DateTime.Now - info.LastCombatTime) < lastTime )
				{
					m_Killer = info.Defender;
					lastTime = (DateTime.Now - info.LastCombatTime);
				}

				if ( !isBaseCreature )
					m_Aggressors.Add( info.Defender );
			}

			if ( isBaseCreature )
			{
				BaseCreature bc = (BaseCreature)owner;

				Mobile master = bc.GetMaster();
				if( master != null )
					m_Aggressors.Add( master );

				List<DamageStore> rights = BaseCreature.GetLootingRights( bc.DamageEntries, bc.HitsMax );
				for ( int i = 0; i < rights.Count; ++i )
				{
					DamageStore ds = rights[i];

					if ( ds.m_HasRight )
						m_Aggressors.Add( ds.m_Mobile );
				}
			}

			BeginDecay( m_DefaultDecayTime );

			DevourCorpse();
		}

		public Corpse( Serial serial ) : base( serial )
		{
		}

		protected bool GetFlag( CorpseFlag flag )
		{
			return ((m_Flags & flag) != 0);
		}

		protected void SetFlag( CorpseFlag flag, bool on )
		{
			m_Flags = (on ? m_Flags | flag : m_Flags & ~flag);
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 12 ); // version

			if ( m_RestoreEquip == null )
			{
				writer.Write( false );
			}
			else
			{
				writer.Write( true );
				writer.Write( m_RestoreEquip );
			}

			writer.Write( (int)m_Flags );

			writer.WriteDeltaTime( m_TimeOfDeath );

			List<KeyValuePair<Item, Point3D>> list = ( m_RestoreTable == null ? null : new List<KeyValuePair<Item, Point3D>>( m_RestoreTable ) );
			int count = ( list == null ? 0 : list.Count );

			writer.Write( count );

			for ( int i = 0; i < count; ++i )
			{
				KeyValuePair<Item, Point3D> kvp = list[i];
				Item item = kvp.Key;
				Point3D loc = kvp.Value;

				writer.Write( item );

				if ( item.Location == loc )
				{
					writer.Write( false );
				}
				else
				{
					writer.Write( true );
					writer.Write( loc );
				}
			}

			writer.Write( m_DecayTimer != null );

			if ( m_DecayTimer != null )
				writer.WriteDeltaTime( m_DecayTime );

			writer.Write( m_Looters );
			writer.Write( m_Killer );

			writer.Write( m_Aggressors );

			writer.Write( m_Owner );

			writer.Write( (string) m_CorpseName );

			writer.Write( (int) m_AccessLevel );
			writer.Write( (Guild) m_Guild );
			writer.Write( (int) m_Kills );

			writer.Write( m_EquipItems );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			switch ( version )
			{
				case 12:
				{
					if ( reader.ReadBool() )
						m_RestoreEquip = reader.ReadStrongItemList();

					goto case 11;
				}
				case 11:
				{
					// Version 11, we move all bools to a CorpseFlag
					m_Flags = (CorpseFlag)reader.ReadInt();

					m_TimeOfDeath = reader.ReadDeltaTime();

					int count = reader.ReadInt();

					for( int i = 0; i < count; ++i )
					{
						Item item = reader.ReadItem();

						if( reader.ReadBool() )
							SetRestoreInfo( item, reader.ReadPoint3D() );
						else if( item != null )
							SetRestoreInfo( item, item.Location );
					}

					if( reader.ReadBool() )
						BeginDecay( reader.ReadDeltaTime() - DateTime.Now );

					m_Looters = reader.ReadStrongMobileList();
					m_Killer = reader.ReadMobile();

					m_Aggressors = reader.ReadStrongMobileList();
					m_Owner = reader.ReadMobile();

					m_CorpseName = reader.ReadString();

					m_AccessLevel = (AccessLevel)reader.ReadInt();
					reader.ReadInt(); // guild reserve
					m_Kills = reader.ReadInt();

					m_EquipItems = reader.ReadStrongItemList();
					break;
				}
				case 10:
				{
					m_TimeOfDeath = reader.ReadDeltaTime();

					goto case 9;
				}
				case 9:
				{
					int count = reader.ReadInt();

					for ( int i = 0; i < count; ++i )
					{
						Item item = reader.ReadItem();

						if ( reader.ReadBool() )
							SetRestoreInfo( item, reader.ReadPoint3D() );
						else if ( item != null )
							SetRestoreInfo( item, item.Location );
					}

					goto case 8;
				}
				case 8:
				{
					SetFlag( CorpseFlag.VisitedByTaxidermist, reader.ReadBool() );

					goto case 7;
				}
				case 7:
				{
					if ( reader.ReadBool() )
						BeginDecay( reader.ReadDeltaTime() - DateTime.Now );

					goto case 6;
				}
				case 6:
				{
					m_Looters = reader.ReadStrongMobileList();
					m_Killer = reader.ReadMobile();

					goto case 5;
				}
				case 5:
				{
					SetFlag( CorpseFlag.Carved, reader.ReadBool() );

					goto case 4;
				}
				case 4:
				{
					m_Aggressors = reader.ReadStrongMobileList();

					goto case 3;
				}
				case 3:
				{
					m_Owner = reader.ReadMobile();

					goto case 2;
				}
				case 2:
				{
					SetFlag( CorpseFlag.NoBones, reader.ReadBool() );

					goto case 1;
				}
				case 1:
				{
					m_CorpseName = reader.ReadString();

					goto case 0;
				}
				case 0:
				{
					if ( version < 10 )
						m_TimeOfDeath = DateTime.Now;

					if ( version < 7 )
						BeginDecay( m_DefaultDecayTime );

					if ( version < 6 )
						m_Looters = new List<Mobile>();

					if ( version < 4 )
						m_Aggressors = new List<Mobile>();

					m_AccessLevel = (AccessLevel)reader.ReadInt();
					reader.ReadInt(); // guild reserve
					m_Kills = reader.ReadInt();
					SetFlag( CorpseFlag.Criminal, reader.ReadBool() );

					m_EquipItems = reader.ReadStrongItemList();

					break;
				}
			}
		}

		public bool DevourCorpse()
		{
			if( Devoured || Deleted || m_Killer == null || m_Killer.Deleted || !m_Killer.Alive || !(m_Killer is IDevourer) || m_Owner == null || m_Owner.Deleted )
				return false;

			m_Devourer = (IDevourer)m_Killer; // Set the devourer the killer
			return m_Devourer.Devour( this ); // Devour the corpse if it hasn't
		}

		public override void SendInfoTo( NetState state, bool sendOplPacket )
		{
			base.SendInfoTo( state, sendOplPacket );

			if (((Body)Amount).IsHuman && ItemID == 0x2006)
			{
				if (state.ContainerGridLines)
				{
					state.Send(new CorpseContent6017(state.Mobile, this));
				}
				else
				{
					state.Send(new CorpseContent(state.Mobile, this));
				}

				state.Send(new CorpseEquip(state.Mobile, this));
			}
		}

		public bool IsCriminalAction( Mobile from )
		{
			if ( from == m_Owner || from.AccessLevel >= AccessLevel.GameMaster )
				return false;

			Party p = Party.Get( m_Owner );

			if ( p != null && p.Contains( from ) )
			{
				PartyMemberInfo pmi = p[m_Owner];

				if ( pmi != null && pmi.CanLoot )
					return false;
			}

			return ( NotorietyHandlers.CorpseNotoriety( from, this ) == Notoriety.Innocent );
		}

		public override bool CheckItemUse( Mobile from, Item item )
		{
			if ( !base.CheckItemUse( from, item ) )
				return false;

			if ( item != this )
				return CanLoot( from, item );

			return true;
		}

		public override bool CheckLift( Mobile from, Item item, ref LRReason reject )
		{
			if ( !base.CheckLift( from, item, ref reject ) )
				return false;

			return CanLoot( from,item );
		}

		public override void OnItemUsed( Mobile from, Item item )
		{
			base.OnItemUsed( from, item );

			if ( item is Food )
				from.RevealingAction();

			if ( item != this && IsCriminalAction( from ) )
				from.CriminalAction( true );

			if ( !m_Looters.Contains( from ) )
				m_Looters.Add( from );

			if ( m_InstancedItems != null && m_InstancedItems.ContainsKey( item ) )
				m_InstancedItems.Remove( item );
		}

		public override void OnItemLifted( Mobile from, Item item )
		{
			base.OnItemLifted( from, item );

			if ( item != this && from != m_Owner )
				from.RevealingAction();

			if ( item != this && IsCriminalAction( from ) )
				from.CriminalAction( true );

			if ( !m_Looters.Contains( from ) )
				m_Looters.Add( from );

			if ( m_InstancedItems != null && m_InstancedItems.ContainsKey( item ) )
				m_InstancedItems.Remove( item );
		}

		private class OpenCorpseEntry : ContextMenuEntry
		{
			public OpenCorpseEntry() : base( 6215, 2 )
			{
			}

			public override void OnClick()
			{
				Corpse corpse = Owner.Target as Corpse;

				if ( corpse != null && Owner.From.CheckAlive() )
					corpse.Open( Owner.From, false );
			}
		}

		public override void GetContextMenuEntries( Mobile from, List<ContextMenuEntry> list )
		{
			base.GetContextMenuEntries( from, list );

			if ( Core.AOS && m_Owner == from && from.Alive )
				list.Add( new OpenCorpseEntry() );
		}

		private Dictionary<Item, Point3D> m_RestoreTable;

		public bool GetRestoreInfo( Item item, ref Point3D loc )
		{
			if ( m_RestoreTable == null || item == null )
				return false;

			return m_RestoreTable.TryGetValue( item, out loc );
		}

		public void SetRestoreInfo( Item item, Point3D loc )
		{
			if ( item == null )
				return;

			if ( m_RestoreTable == null )
				m_RestoreTable = new Dictionary<Item, Point3D>();

			m_RestoreTable[item] = loc;
		}

		public void ClearRestoreInfo( Item item )
		{
			if ( m_RestoreTable == null || item == null )
				return;

			m_RestoreTable.Remove( item );

			if ( m_RestoreTable.Count == 0 )
				m_RestoreTable = null;
		}

		public bool CanLoot( Mobile from, Item item )
		{
			if ( !IsCriminalAction( from ) )
				return true;

			Map map = this.Map;

			if ( map == null || (map.Rules & MapRules.HarmfulRestrictions) != 0 )
				return false;

			return true;
		}

		public bool CheckLoot( Mobile from, Item item )
		{
			if ( !CanLoot( from, item ) )
			{
				if ( m_Owner == null || !m_Owner.Player )
					from.SendLocalizedMessage( 1005035 ); // You did not earn the right to loot this creature!
				else
					from.SendLocalizedMessage( 1010049 ); // You may not loot this corpse.

				return false;
			}
			else if ( IsCriminalAction( from ) )
			{
				if ( m_Owner == null || !m_Owner.Player )
					from.SendLocalizedMessage( 1005036 ); // Looting this monster corpse will be a criminal act!
				else
					from.SendLocalizedMessage( 1005038 ); // Looting this corpse will be a criminal act!
			}

			return true;
		}

		#region Rejoin on resurrect

		/// <summary>Gather your corpse automatically when resurrected on top of it.</summary>
		public static bool RejoinOnResurrect = true;

		/// <summary>How close the corpse must be to count as "resurrected on it".</summary>
		public static int RejoinRange = 2;

		/// <summary>
		/// Called after a mobile is resurrected. Pulls its own nearby corpse back
		/// onto it, re-equipping whatever was worn at the moment of death.
		/// </summary>
		public static void RejoinOwner( Mobile m )
		{
			if ( !RejoinOnResurrect || m == null || m.Deleted || !m.Alive )
				return;

			if ( m.Map == null || m.Map == Map.Internal )
				return;

			/* Collect first, act second. SelfLoot reparents items and can change
			 * the corpse, which is not safe to do while walking the map sector.
			 */
			List<Corpse> corpses = new List<Corpse>();

			/* Already-looted corpses are included on purpose. SelfLoot is a no-op
			 * for those, but they still need removing so no bones are left behind.
			 * Desecrated ones are skipped entirely -- see IsDesecrated.
			 */
			foreach ( Item item in m.Map.GetItemsInRange( m.Location, RejoinRange ) )
			{
				Corpse c = item as Corpse;

				if ( c != null && !c.Deleted && c.Owner == m && !IsDesecrated( c ) )
					corpses.Add( c );
			}

			for ( int i = 0; i < corpses.Count; ++i )
			{
				Corpse c = corpses[i];

				/* Snapshot before looting: SelfLoot empties the corpse and may
				 * turn it to bones, so the item graphics and the location have to
				 * be captured while they still exist.
				 */
				Point3D loc = c.GetWorldLocation();
				Map map = c.Map;

				List<int> graphics = new List<int>();

				for ( int j = 0; j < c.Items.Count && graphics.Count < RejoinEffectItems; ++j )
				{
					Item content = c.Items[j];

					if ( content != null && !content.Deleted && content.ItemID > 0 )
						graphics.Add( content.ItemID );
				}

				c.SelfLoot( m );

				/* Played whether or not anything was gathered. An empty corpse --
				 * staff, young players, or an all-newbied inventory -- still gets
				 * the body rejoining you, rather than nothing happening at all.
				 */
				PlayRejoinEffect( m, loc, map, graphics );

				/* Remove the corpse outright. SelfLoot turns an emptied corpse
				 * into a bone graphic and leaves it lying there; rejoining should
				 * take the body with it and leave the ground clean.
				 *
				 * Only when it is actually empty. Deleting a container destroys
				 * everything inside it, and SelfLoot leaves items behind whenever
				 * the pack was too full to take them -- deleting then would
				 * quietly wipe the player's gear.
				 */
				if ( DeleteCorpseOnRejoin && !c.Deleted && c.Items.Count == 0 )
					c.Delete();
			}
		}

		/// <summary>Remove the corpse entirely on rejoin, rather than leaving bones.</summary>
		public static bool DeleteCorpseOnRejoin = true;

		/// <summary>Block rejoining from a body that has been cut open or reduced to bones.</summary>
		public static bool BlockRejoinWhenDesecrated = true;

		/// <summary>
		/// True once the body is no longer intact -- carved open with a blade, or
		/// decayed down to bones. Nothing can be recovered from it.
		///
		/// Carved alone is not enough to judge by: SelfLoot also sets that flag
		/// when it empties a corpse the owner gathered themselves. Those are still
		/// eligible, so that resurrecting cleans up the leftover bones rather than
		/// leaving them lying about. Only a corpse carved by someone else -- Carved
		/// without SelfLooted -- counts as desecrated.
		/// </summary>
		public static bool IsDesecrated( Corpse c )
		{
			if ( !BlockRejoinWhenDesecrated || c == null )
				return false;

			if ( c.IsBones )
				return true;

			return ( c.Carved && !c.SelfLooted );
		}

		/// <summary>Show the belongings streaming back out of the corpse.</summary>
		public static bool ShowRejoinEffect = true;

		/// <summary>Play the rise-up character animation on rejoin.</summary>
		public static bool RiseAnimation = true;

		/// <summary>Animation action used for the rise. 32 is the bow, run in reverse.</summary>
		public static int RiseAction = 32;

		/// <summary>How many items are drawn flying back. Purely cosmetic.</summary>
		public static int RejoinEffectItems = 5;

		/// <summary>Gap between each item taking off, in milliseconds.</summary>
		public static int RejoinEffectStagger = 120;

		/// <summary>
		/// Set while something resurrects a player that wants no effect on them
		/// (the resurrection stone, which plays its own rise-up animation). The
		/// corpse is still gathered, just without any visuals or sounds.
		/// </summary>
		public static bool SuppressRejoinEffect;

		/// <summary>The rise-up animation (a bow run backwards), for human bodies on foot.</summary>
		public static void PlayRiseAnimation( Mobile m )
		{
			if ( RiseAnimation && m != null && m.Body.IsHuman && !m.Mounted )
				m.Animate( RiseAction, 5, 1, false, false, 0 );
		}

		private static void PlayRejoinEffect( Mobile m, Point3D loc, Map map, List<int> graphics )
		{
			if ( !ShowRejoinEffect || SuppressRejoinEffect || m == null || map == null || map == Map.Internal )
				return;

			/* The character plays a bow in reverse, so they look like they are
			 * straightening up off the ground.
			 *
			 * Action 32 is the bow, and Animate's fourth argument is "forward" --
			 * passing false runs the frames backwards, which turns the bend-down
			 * into a rise-up. Only human bodies have this animation, so anything
			 * else just skips it.
			 */
			PlayRiseAnimation( m );

			/* No sparkle here: ResurrectGump (healers, the Resurrection spell)
			 * already plays one on the player, and that one is all a res should show.
			 * Just the sound of the body rising.
			 */
			Effects.PlaySound( loc, map, 0x1F2 );

			/* Then each item, staggered so they arrive one after another rather
			 * than all on the same frame. SendMovingEffect needs an entity to
			 * travel from, hence the throwaway EffectItem at the corpse position.
			 */
			for ( int i = 0; i < graphics.Count; ++i )
			{
				int itemID = graphics[i];
				TimeSpan delay = TimeSpan.FromMilliseconds( 150 + ( i * RejoinEffectStagger ) );

				Timer.DelayCall( delay, delegate
				{
					if ( m.Deleted || m.Map != map )
						return;

					IEntity source = EffectItem.Create( loc, map, TimeSpan.FromSeconds( 1.0 ) );

					Effects.SendMovingEffect( source, m, itemID, 8, 0, false, false );
				} );
			}

			// Sound once everything has landed. No second sparkle: one per resurrection is enough.
			Timer.DelayCall( TimeSpan.FromMilliseconds( 300 + ( graphics.Count * RejoinEffectStagger ) ), delegate
			{
				if ( m.Deleted || !m.Alive )
					return;

				m.PlaySound( 0x1E3 );
			} );
		}

		#endregion

		/// <summary>
		/// Moves the owner's belongings off this corpse and back onto them,
		/// re-equipping anything that was worn at death. Split out of Open so it
		/// can also run on resurrection without opening the corpse container.
		/// </summary>
		public virtual bool SelfLoot( Mobile from )
		{
			if ( from != m_Owner || GetFlag( CorpseFlag.SelfLooted ) || this.Items.Count == 0 )
				return false;

			DeathRobe robe = from.FindItemOnLayer( Layer.OuterTorso ) as DeathRobe;

			if ( robe != null )
			{
				Map map = from.Map;

				if ( map != null && map != Map.Internal )
				{
					robe.MoveToWorld( from.Location, map );
					robe.BeginDecay();
				}
			}

			Container pack = from.Backpack;

			if ( m_RestoreEquip != null && pack != null )
			{
				List<Item> packItems = new List<Item>( pack.Items ); // Only items in the top-level pack are re-equipped

				for ( int i = 0; i < packItems.Count; i++ )
				{
					Item packItem = packItems[i];

					if ( m_RestoreEquip.Contains( packItem ) && packItem.Movable )
						from.EquipItem( packItem );
				}
			}

			List<Item> items = new List<Item>( this.Items );

			bool didntFit = false;

			for ( int i = 0; !didntFit && i < items.Count; ++i )
			{
				Item item = items[i];
				Point3D loc = item.Location;

				if ( ( item.Layer == Layer.Hair || item.Layer == Layer.FacialHair ) || !item.Movable || !GetRestoreInfo( item, ref loc ) )
					continue;

				if ( pack != null && pack.CheckHold( from, item, false, true ) )
				{
					item.Location = loc;
					pack.AddItem( item );

					if ( m_RestoreEquip != null && m_RestoreEquip.Contains( item ) )
						from.EquipItem( item );
				}
				else
				{
					didntFit = true;
				}
			}

			from.PlaySound( 0x3E3 );

			if ( this.Items.Count != 0 )
			{
				from.SendLocalizedMessage( 1062472 ); // You gather some of your belongings. The rest remain on the corpse.
			}
			else
			{
				SetFlag( CorpseFlag.Carved, true );

				if ( ItemID == 0x2006 )
				{
					ProcessDelta();
					SendRemovePacket();
					ItemID = Utility.Random( 0xECA, 9 ); // bone graphic
					Hue = 0;
					ProcessDelta();
				}

				from.SendLocalizedMessage( 1062471 ); // You quickly gather all of your belongings.
			}

			SetFlag( CorpseFlag.SelfLooted, true );

			return true;
		}

		public virtual void Open( Mobile from, bool checkSelfLoot )
		{
			if ( from.AccessLevel > AccessLevel.Player || from.InRange( this.GetWorldLocation(), 2 ) )
			{
				if ( checkSelfLoot )
					SelfLoot( from );

				if ( !CheckLoot( from, null ) )
					return;

				#region Quests
				PlayerMobile player = from as PlayerMobile;

				if ( player != null )
				{
					QuestSystem qs = player.Quest;

					if ( qs is UzeraanTurmoilQuest )
					{
						GetDaemonBoneObjective obj = qs.FindObjective( typeof( GetDaemonBoneObjective ) ) as GetDaemonBoneObjective;

						if ( obj != null && obj.CorpseWithBone == this && ( !obj.Completed || UzeraanTurmoilQuest.HasLostDaemonBone( player ) ) )
						{
							Item bone = new QuestDaemonBone();

							if ( player.PlaceInBackpack( bone ) )
							{
								obj.CorpseWithBone = null;
								player.SendLocalizedMessage( 1049341, "", 0x22 ); // You rummage through the bones and find a Daemon Bone!  You quickly place the item in your pack.

								if ( !obj.Completed )
									obj.Complete();
							}
							else
							{
								bone.Delete();
								player.SendLocalizedMessage( 1049342, "", 0x22 ); // Rummaging through the bones you find a Daemon Bone, but can't pick it up because your pack is too full.  Come back when you have more room in your pack.
							}

							return;
						}
					}
					else if ( qs is TheSummoningQuest )
					{
						VanquishDaemonObjective obj = qs.FindObjective( typeof( VanquishDaemonObjective ) ) as VanquishDaemonObjective;

						if ( obj != null && obj.Completed && obj.CorpseWithSkull == this )
						{
							GoldenSkull sk = new GoldenSkull();

							if ( player.PlaceInBackpack( sk ) )
							{
								obj.CorpseWithSkull = null;
								player.SendLocalizedMessage( 1050022 ); // For your valor in combating the devourer, you have been awarded a golden skull.
								qs.Complete();
							}
							else
							{
								sk.Delete();
								player.SendLocalizedMessage( 1050023 ); // You find a golden skull, but your backpack is too full to carry it.
							}
						}
					}
				}

				#endregion

				base.OnDoubleClick( from );
			}
			else
			{
				from.SendLocalizedMessage( 500446 ); // That is too far away.
				return;
			}
		}

		public override void OnDoubleClick( Mobile from )
		{
			Open( from, Core.AOS );
		}

		public override bool CheckContentDisplay( Mobile from )
		{
			return false;
		}

		public override bool DisplaysContent{ get{ return false; } }

		public override void AddNameProperty( ObjectPropertyList list )
		{
			if ( ItemID == 0x2006 ) // Corpse form
			{
				if ( m_CorpseName != null )
					list.Add( m_CorpseName );
				else
					list.Add( 1046414, this.Name ); // the remains of ~1_NAME~
			}
			else // Bone form
			{
				list.Add( 1046414, this.Name ); // the remains of ~1_NAME~
			}
		}

		/// <summary>
		/// Fizzle: a creature's corpse is labelled in the colour its name had in
		/// life -- red for murderous monsters, blue for innocents (wisps, healers),
		/// grey for everything else. Player corpses keep the notoriety colour.
		/// Only the label colour changes; looting rules still use CorpseNotoriety.
		/// </summary>
		public int GetLabelHue( Mobile from )
		{
			BaseCreature bc = m_Owner as BaseCreature;

			if ( bc == null )
				return Notoriety.GetHue( NotorietyHandlers.CorpseNotoriety( from, this ) );

			if ( bc.AlwaysMurderer || bc.IsAnimatedDead || ( bc.Body.IsMonster && bc.Summoned ) )
				return Notoriety.GetHue( Notoriety.Murderer );

			if ( bc.InitialInnocent )
				return Notoriety.GetHue( Notoriety.Innocent );

			return Notoriety.GetHue( Notoriety.CanBeAttacked );
		}

		public override void OnAosSingleClick( Mobile from )
		{
			int hue = GetLabelHue( from );
			ObjectPropertyList opl = this.PropertyList;

			if ( opl.Header > 0 )
				from.Send( new MessageLocalized( Serial, ItemID, MessageType.Label, hue, 3, opl.Header, Name, opl.HeaderArgs ) );
		}

		/// <summary>Whether the label carries the contents tally.</summary>
		public static bool ShowContents = true;

		/// <summary>
		/// The corpse label: "The remains of Gavin (7 items, 8 stones)".
		///
		/// Cliloc 1046414 used to supply the wording for anything without a
		/// CorpseNameAttribute, which meant those corpses arrived as a localised
		/// packet and rendered in a different font from the rest of the shard.
		/// The text is built here instead so every corpse reads the same way.
		/// </summary>
		/// <summary>Shared by Corpse and DecayedCorpse so both read identically.</summary>
		public static string FormatRemains( string name, int items, int stones )
		{
			if ( name == null || name.Length == 0 )
				name = "someone";

			string label = String.Concat( "The remains of ", name );

			if ( !ShowContents )
				return label;

			/* The tally is always shown, including "(0 items, 0 stones)" on an
			 * empty corpse -- an absent tally is indistinguishable from the label
			 * not working, which is exactly the confusion it caused.
			 */
			return String.Format( "{0} ({1} item{2}, {3} stone{4})",
				label,
				items, items == 1 ? "" : "s",
				stones, stones == 1 ? "" : "s" );
		}

		public virtual string GetCorpseLabel()
		{
			string name = Name;

			if ( name == null || name.Length == 0 )
				name = m_CorpseName;

			/* TotalItems and TotalWeight rather than Items.Count: these are the
			 * running totals Container maintains, they count through nested bags,
			 * and they are what every other container's label reports.
			 */
			return FormatRemains( name, TotalItems, TotalWeight );
		}

		public override void OnSingleClick( Mobile from )
		{
			int hue = GetLabelHue( from );

			/* Player corpses stay notoriety-based -- a red corpse marking a
			 * murderer is information. Creature corpses use their colour in life.
			 */
			from.Send( new AsciiMessage( Serial, ItemID, MessageType.Label, hue, 3, "", GetCorpseLabel() ) );
		}

		/// <summary>
		/// Swing and sound played when someone actually cuts into a corpse. Uses
		/// the carving tool's own swing animation where there is one, so a dagger
		/// and a butcher knife each look like themselves, and falls back to a
		/// plain one-handed slash for anything else.
		/// </summary>
		public static void PlayCarveEffect( Mobile from, Item with )
		{
			BaseWeapon weapon = with as BaseWeapon;

			if ( weapon != null )
			{
				weapon.PlaySwingAnimation( from );
			}
			else if ( from.Body.IsHuman && !from.Mounted )
			{
				from.Animate( (int)WeaponAnimation.Slash1H, 7, 1, true, false, 0 );
			}

			from.PlaySound( 0x3E3 );
		}

		public void Carve( Mobile from, Item item )
		{
			if ( IsCriminalAction( from ) && this.Map != null && (this.Map.Rules & MapRules.HarmfulRestrictions) != 0 )
			{
				if ( m_Owner == null || !m_Owner.Player )
					from.SendLocalizedMessage( 1005035 ); // You did not earn the right to loot this creature!
				else
					from.SendLocalizedMessage( 1010049 ); // You may not loot this corpse.

				return;
			}

			Mobile dead = m_Owner;

			if ( GetFlag( CorpseFlag.Carved ) || dead == null )
			{
				from.SendLocalizedMessage( 500485 ); // You see nothing useful to carve from the corpse.
			}
			else if ( ((Body)Amount).IsHuman && ItemID == 0x2006 )
			{
				PlayCarveEffect( from, item );

				new Blood( 0x122D ).MoveToWorld( Location, Map );

				new Torso().MoveToWorld( Location, Map );
				new LeftLeg().MoveToWorld( Location, Map );
				new LeftArm().MoveToWorld( Location, Map );
				new RightLeg().MoveToWorld( Location, Map );
				new RightArm().MoveToWorld( Location, Map );
				// Fizzle: carved human heads use graphic 0x1CE1.
				Head head = new Head( dead.Name );
				head.ItemID = 0x1CE1;
				head.MoveToWorld( Location, Map );

				SetFlag( CorpseFlag.Carved, true );

				ProcessDelta();
				SendRemovePacket();
				ItemID = Utility.Random( 0xECA, 9 ); // bone graphic
				Hue = 0;
				ProcessDelta();

				if ( IsCriminalAction( from ) )
					from.CriminalAction( true );
			}
			else if ( dead is BaseCreature )
			{
				((BaseCreature)dead).OnCarve( from, this, item );
			}
			else
			{
				from.SendLocalizedMessage( 500485 ); // You see nothing useful to carve from the corpse.
			}
		}
	}
}