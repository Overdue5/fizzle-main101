// =====================================================================
//  Lord Shields - blessed, owner-bound, levels 1 - 5
// =====================================================================
using System;
using Server;

namespace Server.Items
{
    public abstract class BaseLordShield : BaseShield
    {
        private Mobile m_Owner;
        private int m_Souls;

        public abstract bool IsChaos { get; }
        public abstract string ShieldName { get; }

        [CommandProperty( AccessLevel.GameMaster )]
        public Mobile Owner { get { return m_Owner; } set { m_Owner = value; InvalidateProperties(); } }

        [CommandProperty( AccessLevel.GameMaster )]
        public int Souls
        {
            get { return m_Souls; }
            set { m_Souls = Math.Max( 0, value ); UpdateLevel(); }
        }

        [CommandProperty( AccessLevel.GameMaster )]
        public int Level
        {
            get
            {
                int level = 1;

                for ( int i = 1; i < LordShieldSystem.LevelSouls.Length; ++i )
                {
                    if ( m_Souls >= LordShieldSystem.LevelSouls[i] )
                        level = i + 1;
                }

                return level;
            }
        }

        // Souls needed for the next level, or -1 at max.
        public int NextLevelSouls
        {
            get
            {
                int level = Level;

                if ( level >= LordShieldSystem.MaxLevel )
                    return -1;

                return LordShieldSystem.LevelSouls[level];
            }
        }

        public override int ArmorBase
        {
            get
            {
                int index = Math.Min( Level, LordShieldSystem.LevelArmor.Length ) - 1;
                return LordShieldSystem.LevelArmor[index];
            }
        }

        public override int InitMinHits { get { return 255; } }
        public override int InitMaxHits { get { return 255; } }

        public BaseLordShield( int itemID, Mobile owner ) : base( itemID )
        {
            m_Owner = owner;
            LootType = LootType.Blessed;
            Weight = 5.0;
            UpdateLevel();
        }

        // ---------------- levels ----------------
        private void UpdateLevel()
        {
            Hue = 0; // no level hues -- the shield keeps its plain colour
            Name = ShieldName;

            InvalidateProperties();

            Mobile m = Parent as Mobile;

            if ( m != null )
                m.Delta( MobileDelta.Armor );
        }

        public void AddSouls( Mobile from, int amount, Mobile victim )
        {
            if ( amount <= 0 )
                return;

            int oldLevel = Level;

            if ( oldLevel >= LordShieldSystem.MaxLevel )
                return; // fully grown, nothing more to absorb

            m_Souls += amount;

            int newLevel = Level;

            from.SendMessage( "Your shield absorbs the soul of {0}. (+{1} souls, {2})",
                victim != null && victim.Name != null ? victim.Name : "your foe", amount, ProgressText() );

            from.FixedParticles( 0x374A, 1, 15, 5054, IsChaos ? 32 : 1265, 0, EffectLayer.Waist );

            if ( newLevel > oldLevel )
            {
                UpdateLevel();

                from.PlaySound( 0x1F7 );
                from.FixedParticles( 0x376A, 9, 32, 5030, IsChaos ? 32 : 1265, 0, EffectLayer.Waist );
                from.PublicOverheadMessage( Network.MessageType.Regular, 0x3B2, false,
                    String.Format( "*{0} shield grows stronger*", IsChaos ? "the Chaos" : "the Order" ) );

                from.SendMessage( "Your {0} has reached level {1}! (Armor {2})", ShieldName, newLevel, ArmorBase );

                if ( newLevel >= LordShieldSystem.CastLevel )
                    from.SendMessage( "Your shield is now bound so tightly to you that it stays on your arm while you cast." );
            }
            else
            {
                InvalidateProperties();
            }
        }

        public string ProgressText()
        {
            int next = NextLevelSouls;

            if ( next < 0 )
                return String.Format( "{0:N0} souls - max level", m_Souls );

            return String.Format( "{0:N0} / {1:N0} souls", m_Souls, next );
        }

        // ---------------- absorbing ----------------
        public override void OnDoubleClick( Mobile from )
        {
            if ( m_Owner != null && from != m_Owner && from.AccessLevel == AccessLevel.Player )
            {
                from.SendMessage( "This shield is bound to another." );
                return;
            }

            if ( Parent != from )
            {
                from.SendMessage( "You must be wielding the shield to absorb a soul." );
                return;
            }

            BeginAbsorb( from );
        }

        public void BeginAbsorb( Mobile from )
        {
            from.SendMessage( "Target the corpse whose soul you wish to absorb." );
            from.Target = new SoulTarget( this );
        }

        private class SoulTarget : Server.Targeting.Target
        {
            private BaseLordShield m_Shield;

            public SoulTarget( BaseLordShield shield ) : base( LordShieldSystem.AbsorbRange, false, Server.Targeting.TargetFlags.None )
            {
                m_Shield = shield;
            }

            protected override void OnTarget( Mobile from, object targeted )
            {
                LordShieldSystem.TryAbsorb( from, m_Shield, targeted );
            }
        }

        // ---------------- rules ----------------

        // Level 5 stays on while casting.
        public override bool AllowEquipedCast( Mobile from )
        {
            if ( Level >= LordShieldSystem.CastLevel )
                return true;

            return base.AllowEquipedCast( from );
        }

        // Only the owner may wear it.
        public override bool OnEquip( Mobile from )
        {
            if ( from.AccessLevel == AccessLevel.Player && m_Owner != null && from != m_Owner )
            {
                from.SendMessage( "This shield is bound to another and refuses you." );
                return false;
            }

            return base.OnEquip( from );
        }

        // ---------------- display ----------------
        // Hide the usual "(blessed)" tag; it shows "(soulbound)" instead.
        public override bool DisplayLootType { get { return false; } }

        public override void GetProperties( ObjectPropertyList list )
        {
            base.GetProperties( list );

            list.Add( 1042971, "(soulbound)" ); // ~1_NOTHING~
            list.Add( 1060663, "{0}\t{1}", "Level", Level ); // ~1_val~: ~2_val~

            list.Add( 1060658, "{0}\t{1}", "Souls", ProgressText() );       // ~1_val~: ~2_val~
            list.Add( 1060659, "{0}\t{1}", "Feeds on", IsChaos ? "good creatures" : "evil creatures" );
            list.Add( 1060662, "{0}\t{1}", "Use", "wield, double-click, target a corpse" );

            if ( Level >= LordShieldSystem.CastLevel )
                list.Add( 1060660, "{0}\t{1}", "Casting", "may be worn" );
        }

        public override void OnSingleClick( Mobile from )
        {
            LabelTo( from, "(soulbound)" );
            LabelTo( from, String.Format( "[level {0}]", Level ) );

            base.OnSingleClick( from );
        }

        // ---------------- save ----------------
        public BaseLordShield( Serial serial ) : base( serial ) { }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );

            writer.Write( (int)0 ); // version
            writer.Write( m_Owner );
            writer.Write( m_Souls );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );

            int version = reader.ReadInt();

            m_Owner = reader.ReadMobile();
            m_Souls = reader.ReadInt();

            Name = ShieldName; // older saves had the level in the name
            Hue = 0;           // older shields were hued by level
        }
    }

    // =================================================================
    //  CHAOS - feeds on good creatures, plain
    // =================================================================
    public class LordChaosShield : BaseLordShield
    {
        public override bool IsChaos { get { return true; } }
        public override string ShieldName { get { return "Lord's Chaos Shield"; } }

        [Constructable]
        public LordChaosShield() : this( null )
        {
        }

        public LordChaosShield( Mobile owner ) : base( 0x1BC3, owner )
        {
        }

        public LordChaosShield( Serial serial ) : base( serial ) { }

        public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int)0 ); }
        public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); int version = reader.ReadInt(); }
    }

    // =================================================================
    //  ORDER - feeds on evil creatures, plain
    // =================================================================
    public class LordOrderShield : BaseLordShield
    {
        public override bool IsChaos { get { return false; } }
        public override string ShieldName { get { return "Lord's Order Shield"; } }

        [Constructable]
        public LordOrderShield() : this( null )
        {
        }

        public LordOrderShield( Mobile owner ) : base( 0x1BC4, owner )
        {
        }

        public LordOrderShield( Serial serial ) : base( serial ) { }

        public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int)0 ); }
        public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); int version = reader.ReadInt(); }
    }
}
