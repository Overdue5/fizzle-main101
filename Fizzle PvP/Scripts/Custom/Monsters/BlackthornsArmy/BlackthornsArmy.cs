// =====================================================================
//  Blackthorn's Army - warriors, archers and mages of Lord Blackthorn.
//
//  As strong as a dragon (dragon stats, hit points, resists, fame and
//  loot). Warriors and archers hit with their weapon or bow, plus
//  extra damage on top (WeaponDamageBonus). Mages cast spells with a
//  large mana pool and carry a spellbook.
//
//  Warriors and archers spawn in one random plate set:
//      rusty plate, old copper plate, copper plate or bronze plate.
//  Rusty and old copper plate are their own armor: it can only be
//  found on these soldiers (hue 1455).
//  Warriors carry a chaos shield that never drops.
//  Mages wear standard (iron) plate and carry a bag of reagents.
//
//  Armor drop on every kill: 65% one random piece of the plate the
//  soldier wore, 35% two different pieces. Worn gear itself is locked
//  and never drops; the dropped pieces are fresh copies.
//
//  [add BlackthornWarrior      [add BlackthornWarrior 0..3   (set)
//  [add BlackthornArcher       [add BlackthornArcher 0..3
//  [add BlackthornMage
//  Sets: 0 rusty, 1 old copper, 2 copper, 3 bronze (4 standard = mage)
// =====================================================================
using System;
using Server;
using Server.Items;

namespace Server.Mobiles
{
    public enum BlackthornArmorSet
    {
        Rusty,
        OldCopper,
        Copper,
        Bronze,
        Standard
    }

    public static class BlackthornArmor
    {
        // Every kill drops armor: two different pieces this often,
        // otherwise (1 - TwoPieceChance = 65%) one piece.
        public static double TwoPieceChance = 0.35;

        // Warriors and archers: weapon / bow damage is multiplied by this (1.5 = +50%).
        public static double WeaponDamageBonus = 1.5;

        // Hue of the army's own plate (rusty and old copper).
        public static int RustyHue = 1455;
        public static int OldCopperHue = 1455;

        // Sets the warriors and archers pick from.
        public const int SoldierSets = 4;

        public const int Pieces = 6;

        private static readonly string[] m_PieceNames = new string[]
            {
                "plate helm",
                "platemail gorget",
                "platemail tunic",
                "platemail arms",
                "platemail gloves",
                "platemail legs"
            };

        /// <summary>One plate piece of the given set. piece: 0 helm, 1 gorget, 2 tunic, 3 arms, 4 gloves, 5 legs.</summary>
        public static BaseArmor CreatePiece( BlackthornArmorSet set, int piece )
        {
            BaseArmor armor;

            switch ( piece % Pieces )
            {
                case 0: armor = new PlateHelm(); break;
                case 1: armor = new PlateGorget(); break;
                case 2: armor = new PlateChest(); break;
                case 3: armor = new PlateArms(); break;
                case 4: armor = new PlateGloves(); break;
                default: armor = new PlateLegs(); break;
            }

            switch ( set )
            {
                case BlackthornArmorSet.Rusty:
                    armor.Name = "rusty " + m_PieceNames[piece % Pieces];
                    armor.Hue = RustyHue;
                    break;
                case BlackthornArmorSet.OldCopper:
                    armor.Name = "old copper " + m_PieceNames[piece % Pieces];
                    armor.Hue = OldCopperHue;
                    break;
                case BlackthornArmorSet.Copper:
                    armor.Resource = CraftResource.Copper;
                    armor.Hue = CraftResources.GetHue( CraftResource.Copper );
                    break;
                case BlackthornArmorSet.Bronze:
                    armor.Resource = CraftResource.Bronze;
                    armor.Hue = CraftResources.GetHue( CraftResource.Bronze );
                    break;
                case BlackthornArmorSet.Standard:
                    // The mage's plate: Guarding on every piece, worn and dropped.
                    armor.ProtectionLevel = ArmorProtectionLevel.Guarding;
                    break;
            }

            return armor;
        }
    }

    /// <summary>Shared body, dragon-strength stats, gear and armor drop for every Blackthorn soldier.</summary>
    public abstract class BlackthornSoldier : BaseCreature
    {
        private BlackthornArmorSet m_ArmorSet;

        [CommandProperty( AccessLevel.GameMaster )]
        public BlackthornArmorSet ArmorSet
        {
            get { return m_ArmorSet; }
            set { m_ArmorSet = value; }
        }

        public BlackthornSoldier( AIType ai, int rangeFight, BlackthornArmorSet set, string name )
            : base( ai, FightMode.Closest, 10, rangeFight, 0.2, 0.4 )
        {
            m_ArmorSet = set;

            Female = Utility.RandomBool();
            Body = Female ? 0x191 : 0x190;
            Hue = Utility.RandomSkinHue();
            Name = name; // e.g. "the Mage of Blackthorn's Army", no personal name or title
            SpeechHue = Utility.RandomDyedHue();

            Utility.AssignRandomHair( this );

            // Dragon strength (see Mobiles/Monsters/Reptile/Magic/Dragon.cs).
            SetStr( 796, 825 );
            SetDex( 86, 105 );
            SetInt( 436, 475 );
            SetHits( 478, 495 );

            SetDamageType( ResistanceType.Physical, 100 );

            SetResistance( ResistanceType.Physical, 55, 65 );
            SetResistance( ResistanceType.Fire, 60, 70 );
            SetResistance( ResistanceType.Cold, 30, 40 );
            SetResistance( ResistanceType.Poison, 25, 35 );
            SetResistance( ResistanceType.Energy, 35, 45 );

            SetSkill( SkillName.MagicResist, 99.1, 100.0 );
            SetSkill( SkillName.Tactics, 97.6, 100.0 );
            SetSkill( SkillName.Wrestling, 90.1, 92.5 );
            SetSkill( SkillName.Anatomy, 90.0, 100.0 );

            Fame = 15000;
            Karma = -15000;
            VirtualArmor = 60;

            for ( int i = 0; i < BlackthornArmor.Pieces; ++i )
                Wear( BlackthornArmor.CreatePiece( set, i ) );

            Wear( new Cloak( 0x455 ) ); // Blackthorn black
            Wear( new Boots( 0x455 ) );
        }

        protected void Wear( Item item )
        {
            item.Movable = false; // worn gear never drops
            AddItem( item );
        }

        public override bool AlwaysMurderer { get { return true; } }
        public override bool CanRummageCorpses { get { return true; } }
        public override bool ShowFameTitle { get { return false; } }

        public override void GenerateLoot()
        {
            AddLoot( LootPack.FilthyRich, 2 ); // same as a dragon
        }

        public override void OnDeath( Container c )
        {
            base.OnDeath( c );

            if ( c == null )
                return;

            // 65%: one random piece of the plate this soldier wore. 35%: two different pieces.
            int first = Utility.Random( BlackthornArmor.Pieces );
            c.DropItem( BlackthornArmor.CreatePiece( m_ArmorSet, first ) );

            // Killer's luck raises the two-piece chance (Server.Misc.LuckSystem).
            if ( Utility.RandomDouble() < Server.Misc.LuckSystem.Boost( BlackthornArmor.TwoPieceChance, Server.Misc.LuckSystem.GetKillerLuck( this ) ) )
            {
                int second = ( first + 1 + Utility.Random( BlackthornArmor.Pieces - 1 ) ) % BlackthornArmor.Pieces;
                c.DropItem( BlackthornArmor.CreatePiece( m_ArmorSet, second ) );
            }
        }

        public BlackthornSoldier( Serial serial ) : base( serial ) { }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)0 ); // version
            writer.Write( (int)m_ArmorSet );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            int version = reader.ReadInt();
            m_ArmorSet = (BlackthornArmorSet)reader.ReadInt();

            // Soldiers saved before the rename had a random name plus a "the Mage of Blackthorn" title.
            if ( Title != null && Title.EndsWith( " of Blackthorn" ) )
            {
                Name = Title + "'s Army";
                Title = null;
            }
        }
    }

    /// <summary>Warriors and archers: weapon or bow damage plus WeaponDamageBonus.</summary>
    public abstract class BlackthornFighter : BlackthornSoldier
    {
        public BlackthornFighter( AIType ai, int rangeFight, BlackthornArmorSet set, string name )
            : base( ai, rangeFight, set, name )
        {
        }

        public override void AlterMeleeDamageTo( Mobile to, ref int damage )
        {
            base.AlterMeleeDamageTo( to, ref damage );
            damage = (int)( damage * BlackthornArmor.WeaponDamageBonus );
        }

        public BlackthornFighter( Serial serial ) : base( serial ) { }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)0 );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            int version = reader.ReadInt();
        }
    }

    [CorpseName( "a blackthorn warrior corpse" )]
    public class BlackthornWarrior : BlackthornFighter
    {
        [Constructable]
        public BlackthornWarrior() : this( Utility.Random( BlackthornArmor.SoldierSets ) ) { }

        [Constructable]
        public BlackthornWarrior( int set )
            : base( AIType.AI_Melee, 1, (BlackthornArmorSet)( set % BlackthornArmor.SoldierSets ), "the Warrior of Blackthorn's Army" )
        {
            SetSkill( SkillName.Swords, 97.6, 100.0 );
            SetSkill( SkillName.Macing, 97.6, 100.0 );
            SetSkill( SkillName.Parry, 90.0, 100.0 );

            switch ( Utility.Random( 4 ) )
            {
                case 0: Wear( new Broadsword() ); break;
                case 1: Wear( new Longsword() ); break;
                case 2: Wear( new Mace() ); break;
                default: Wear( new WarAxe() ); break;
            }

            Wear( new ChaosShield() ); // never drops
        }

        public BlackthornWarrior( Serial serial ) : base( serial ) { }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)0 );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            int version = reader.ReadInt();
        }
    }

    [CorpseName( "a blackthorn archer corpse" )]
    public class BlackthornArcher : BlackthornFighter
    {
        [Constructable]
        public BlackthornArcher() : this( Utility.Random( BlackthornArmor.SoldierSets ) ) { }

        [Constructable]
        public BlackthornArcher( int set )
            : base( AIType.AI_Archer, 8, (BlackthornArmorSet)( set % BlackthornArmor.SoldierSets ), "the Archer of Blackthorn's Army" )
        {
            SetSkill( SkillName.Archery, 97.6, 100.0 );

            // Bows take both hands, so archers carry no chaos shield.
            if ( Utility.RandomBool() )
            {
                Wear( new Bow() );
                PackItem( new Arrow( Utility.RandomMinMax( 30, 60 ) ) );
            }
            else
            {
                Wear( new Crossbow() );
                PackItem( new Bolt( Utility.RandomMinMax( 30, 60 ) ) );
            }
        }

        public BlackthornArcher( Serial serial ) : base( serial ) { }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)0 );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            int version = reader.ReadInt();
        }
    }

    [CorpseName( "a blackthorn mage corpse" )]
    public class BlackthornMage : BlackthornSoldier
    {
        [Constructable]
        public BlackthornMage()
            : base( AIType.AI_Mage, 1, BlackthornArmorSet.Standard, "the Mage of Blackthorn's Army" )
        {
            SetDamage( 16, 22 ); // dragon's melee, for when it is cornered

            // Full caster: high Magery and Eval Int, big mana pool.
            SetMana( 900, 1000 );

            SetSkill( SkillName.Magery, 100.0, 110.0 );
            SetSkill( SkillName.EvalInt, 100.0, 110.0 );
            SetSkill( SkillName.Meditation, 100.0, 110.0 );

            Wear( new FullSpellbook() ); // carried in hand, never drops
            PackItem( new BagOfReagents( 50 ) ); // lootable
        }

        // Chance the dropped spellbook is full; otherwise it is half (circles 1-4).
        public static double FullSpellbookChance = 0.5;

        // Fire Field on the player every 20-60 seconds while fighting one.
        public static int FireFieldMinSeconds = 20;
        public static int FireFieldMaxSeconds = 60;
        public static int FireFieldRange = 10;

        private DateTime m_NextFireField = DateTime.MinValue;

        private static TimeSpan RandomFireFieldDelay()
        {
            return TimeSpan.FromSeconds( Utility.RandomMinMax( FireFieldMinSeconds, FireFieldMaxSeconds ) );
        }

        public override void OnThink()
        {
            base.OnThink();

            Mobile target = Combatant;

            if ( target == null || !target.Player || !target.Alive )
                return;

            // First sight of a player: start the countdown instead of casting at once.
            if ( m_NextFireField == DateTime.MinValue )
            {
                m_NextFireField = DateTime.Now + RandomFireFieldDelay();
                return;
            }

            if ( DateTime.Now < m_NextFireField )
                return;

            // Wait for a free moment: not mid-cast, not held, target in sight.
            if ( Spell != null || Paralyzed || Frozen || Target != null )
                return;

            if ( target.Map != Map || !InRange( target, FireFieldRange ) || !CanSee( target ) || !InLOS( target ) )
                return;

            new Server.Spells.Fourth.FireFieldSpell( this, null ).Cast();
            m_NextFireField = DateTime.Now + RandomFireFieldDelay();
        }

        public override void OnDeath( Container c )
        {
            base.OnDeath( c );

            // Every mage drops a spellbook: half (first 32 spells) or full.
            if ( c != null )
            {
                if ( Utility.RandomDouble() < FullSpellbookChance )
                    c.DropItem( new FullSpellbook() );
                else
                    c.DropItem( new Spellbook( 0xFFFFFFFFUL ) );
            }
        }

        public BlackthornMage( Serial serial ) : base( serial ) { }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)0 );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            int version = reader.ReadInt();
        }
    }
}
