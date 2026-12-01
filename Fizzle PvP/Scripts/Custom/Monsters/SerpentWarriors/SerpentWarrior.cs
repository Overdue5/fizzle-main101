// =====================================================================
//  Serpent Warrior - "Xans the Serpent Warrior"
//  Male or female human in green bone armor, armed with a kryss, katana,
//  bow, war mace (with a kite shield) or spear. Has a chance to drop a
//  Serpent weapon of its type. Hits with its weapon's normal damage.
//  [add SerpentWarrior          (random weapon)
//  [add SerpentWarrior 0..4     (0 kryss, 1 katana, 2 bow, 3 war mace, 4 spear)
// =====================================================================
using System;
using Server;
using Server.Items;

namespace Server.Mobiles
{
    [CorpseName( "a serpent warrior corpse" )]
    public class SerpentWarrior : BaseCreature
    {
        // Chance the warrior drops a Serpent weapon of the type it was using.
        public static double WeaponDropChance = 0.10;

        public const int WeaponTypes = 5;

        private int m_WeaponIndex;

        [Constructable]
        public SerpentWarrior() : this( Utility.Random( WeaponTypes ) )
        {
        }

        [Constructable]
        public SerpentWarrior( int weaponIndex )
            : base( ( weaponIndex % WeaponTypes ) == 2 ? AIType.AI_Archer : AIType.AI_Melee, FightMode.Closest, 10, ( weaponIndex % WeaponTypes ) == 2 ? 8 : 1, 0.2, 0.4 )
        {
            m_WeaponIndex = weaponIndex % WeaponTypes;

            Female = Utility.RandomBool();
            Body = Female ? 0x191 : 0x190;
            Hue = SerpentWeaponConfig.BodyHue;
            Name = NameList.RandomName( Female ? "female" : "male" );
            Title = "the Serpent Warrior";

            HairItemID = Female ? Utility.RandomList( 0x203B, 0x203C, 0x203D ) : Utility.RandomList( 0x203B, 0x2044, 0x2045 );
            HairHue = SerpentWeaponConfig.HairHue;

            SetStr( 200, 250 );
            SetDex( 100, 130 );
            SetInt( 50, 70 );

            SetHits( 250, 325 );
            // No SetDamage: the warrior hits with its weapon's normal damage.

            SetDamageType( ResistanceType.Physical, 70 );
            SetDamageType( ResistanceType.Poison, 30 );

            SetResistance( ResistanceType.Physical, 40, 50 );
            SetResistance( ResistanceType.Fire, 30, 40 );
            SetResistance( ResistanceType.Cold, 30, 40 );
            SetResistance( ResistanceType.Poison, 60, 70 );
            SetResistance( ResistanceType.Energy, 30, 40 );

            SetSkill( SkillName.Fencing, 90.0, 100.0 );
            SetSkill( SkillName.Swords, 90.0, 100.0 );
            SetSkill( SkillName.Archery, 90.0, 100.0 );
            SetSkill( SkillName.Macing, 90.0, 100.0 );
            SetSkill( SkillName.Wrestling, 90.0, 100.0 );
            SetSkill( SkillName.Tactics, 90.0, 100.0 );
            SetSkill( SkillName.Anatomy, 90.0, 100.0 );
            SetSkill( SkillName.MagicResist, 80.0, 95.0 );
            SetSkill( SkillName.Parry, 70.0, 85.0 );
            SetSkill( SkillName.Poisoning, 100.0 );

            Fame = 7500;
            Karma = -7500;
            VirtualArmor = 40;

            int hue = SerpentWeaponConfig.ArmorHue;

            Wear( new BoneHelm(), hue );
            Wear( new BoneChest(), hue );
            Wear( new BoneArms(), hue );
            Wear( new BoneGloves(), hue );
            Wear( new BoneLegs(), hue );
            Wear( new Boots(), SerpentWeaponConfig.BootsHue );

            // Sometimes a kilt (women) or half apron (men), matching the boots.
            if ( Utility.RandomDouble() < SerpentWeaponConfig.ExtraClothingChance )
            {
                if ( Female )
                    Wear( new Kilt(), SerpentWeaponConfig.BootsHue );
                else
                    Wear( new HalfApron(), SerpentWeaponConfig.BootsHue );
            }

            Wear( CreateWeapon( m_WeaponIndex ), -1 );

            if ( m_WeaponIndex == 3 ) // war mace fighter carries a kite shield (never drops)
                Wear( new MetalKiteShield(), hue );

            if ( m_WeaponIndex == 2 )
                PackItem( new Arrow( Utility.RandomMinMax( 30, 60 ) ) );
        }

        private void Wear( Item item, int hue )
        {
            if ( hue >= 0 )
                item.Hue = hue;

            item.Movable = false; // worn gear does not drop
            AddItem( item );
        }

        private static BaseWeapon CreateWeapon( int index )
        {
            switch ( index )
            {
                case 0: return new SerpentKryss();
                case 1: return new SerpentKatana();
                case 2: return new SerpentBow();
                case 3: return new SerpentWarMace();
                default: return new SerpentSpear();
            }
        }

        public override bool AlwaysMurderer { get { return true; } }
        public override bool CanRummageCorpses { get { return true; } }
        public override bool ShowFameTitle { get { return false; } }

        // The warrior's own blows carry venom too.
        public override Poison HitPoison { get { return Poison.Greater; } }
        public override double HitPoisonChance { get { return 0.25; } }
        public override Poison PoisonImmune { get { return Poison.Greater; } }

        public override void GenerateLoot()
        {
            AddLoot( LootPack.Rich );
        }

        public override void OnDeath( Container c )
        {
            base.OnDeath( c );

            if ( c != null && Utility.RandomDouble() < WeaponDropChance )
                c.DropItem( CreateWeapon( m_WeaponIndex ) );
        }

        public SerpentWarrior( Serial serial ) : base( serial ) { }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int)0 ); // version
            writer.Write( m_WeaponIndex );
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            int version = reader.ReadInt();
            m_WeaponIndex = reader.ReadInt();

            // Recolor gear on warriors spawned before the hue change. Deferred until
            // the world has finished loading, since worn items load after mobiles.
            Timer.DelayCall( TimeSpan.Zero, new TimerCallback( RecolorGear ) );
        }

        private void RecolorGear()
        {
            Hue = SerpentWeaponConfig.BodyHue;
            HairHue = SerpentWeaponConfig.HairHue;

            for ( int i = 0; i < Items.Count; ++i )
            {
                Item item = Items[i];

                if ( item is ISerpentWeapon )
                    item.Hue = SerpentWeaponConfig.SerpentHue;
                else if ( item is BoneHelm || item is BoneChest || item is BoneArms || item is BoneGloves || item is BoneLegs || item is MetalKiteShield )
                    item.Hue = SerpentWeaponConfig.ArmorHue;
            }
        }
    }
}
