// =====================================================================
//  Serpent weapons - dropped by Serpent Warriors
//
//  - Kryss, katana, bow, war mace and spear. Normal stock damage.
//  - A player with GM Poisoning AND GM in the weapon's skill poisons on
//    almost every hit. The venom does not stack: the target must be clear
//    of poison before the weapon can poison them again.
//  - Serpent venom wears down: it lands Deadly, hits hard on the first
//    tick, then weakens every tick (Greater, Regular, Lesser) and fades.
//  - Poisoning skill cannot be used on these weapons.
//  - Low durability: they break after roughly 300 hits.
// =====================================================================
using System;
using System.Collections.Generic;
using Server;
using Server.Mobiles;

namespace Server.Items
{
    /// <summary>Marks Serpent weapons so the Poisoning skill refuses them.</summary>
    public interface ISerpentWeapon
    {
    }

    public static class SerpentWeaponConfig
    {
        /// <summary>Weapons saved as "a serpent spear" lose the leading "a" on load.</summary>
        public static void FixName( Item item )
        {
            if ( item.Name != null && item.Name.StartsWith( "a serpent " ) )
                item.Name = item.Name.Substring( 2 );
        }

        // Skill needed in BOTH Poisoning and the weapon's own skill.
        public static double RequiredSkill = 100.0;

        // Chance to poison on a hit when the wielder qualifies.
        public static double PoisonChance = 0.90;

        // Venom steps: one poison tick at each level, strongest first, then it fades.
        public static Poison[] VenomSteps = new Poison[] { Poison.Deadly, Poison.Greater, Poison.Regular, Poison.Lesser };

        // A step lasts just past one poison tick (first tick lands 3.5s after a poison starts).
        public static TimeSpan StepTime = TimeSpan.FromSeconds( 3.7 );

        // Durability: weapons lose 1 point on ~4% of hits and break when worn out.
        // 6 hit points / 6 max = roughly 300 hits.
        public static int Durability = 6;

        // Hue of the Serpent weapons.
        public static int SerpentHue = 1991;

        // Hue of the warriors' bone armor and kite shield.
        public static int ArmorHue = 1490;

        // Serpent Warrior skin, hair, and boots / kilt / half apron.
        public static int BodyHue = 1400;
        public static int HairHue = 1272;
        public static int BootsHue = 0x455;

        // Chance a female wears a kilt, or a male a half apron (matching the boots).
        public static double ExtraClothingChance = 0.5;

        public static void TryVenom( BaseWeapon weapon, Mobile attacker, Mobile defender )
        {
            if ( weapon == null || attacker == null || defender == null || !attacker.Player )
                return;

            if ( !defender.Alive || defender.Poisoned ) // no stacking
                return;

            if ( attacker.Skills[SkillName.Poisoning].Base < RequiredSkill )
                return;

            if ( attacker.Skills[weapon.Skill].Base < RequiredSkill )
                return;

            if ( Utility.RandomDouble() >= PoisonChance )
                return;

            SerpentVenom.Start( attacker, defender );
        }
    }

    /// <summary>Runs one dose of serpent venom down through its steps.</summary>
    public class SerpentVenom : Timer
    {
        private static Dictionary<Mobile, SerpentVenom> m_Active = new Dictionary<Mobile, SerpentVenom>();

        private Mobile m_From;
        private Mobile m_Target;
        private int m_Step;

        public static void Start( Mobile from, Mobile target )
        {
            SerpentVenom old;

            if ( m_Active.TryGetValue( target, out old ) )
                old.Stop();

            Poison first = SerpentWeaponConfig.VenomSteps[0];

            if ( target.ApplyPoison( from, first ) != ApplyPoisonResult.Poisoned )
                return;

            target.FixedParticles( 0x374A, 10, 15, 5021, EffectLayer.Waist );

            SerpentVenom venom = new SerpentVenom( from, target );
            m_Active[target] = venom;
            venom.Start();
        }

        private SerpentVenom( Mobile from, Mobile target ) : base( SerpentWeaponConfig.StepTime, SerpentWeaponConfig.StepTime )
        {
            m_From = from;
            m_Target = target;
            m_Step = 0;
            Priority = TimerPriority.TwoFiftyMS;
        }

        protected override void OnTick()
        {
            Poison[] steps = SerpentWeaponConfig.VenomSteps;

            // Cured, dead, gone, or a different poison took over: stop managing it.
            if ( m_Target == null || m_Target.Deleted || !m_Target.Alive || m_Target.Poison != steps[m_Step] )
            {
                End();
                return;
            }

            m_Step++;

            if ( m_Step >= steps.Length )
            {
                m_Target.Poison = null; // fades away
                m_Target.SendMessage( "The serpent venom fades from your blood." );
                End();
                return;
            }

            // Weaken to the next level, keeping the poisoner credited.
            m_Target.Poison = steps[m_Step];

            PoisonImpl.PoisonTimer t = m_Target.PoisonTimer as PoisonImpl.PoisonTimer;

            if ( t != null )
                t.From = m_From;
        }

        private void End()
        {
            Stop();

            SerpentVenom current;

            if ( m_Target != null && m_Active.TryGetValue( m_Target, out current ) && current == this )
                m_Active.Remove( m_Target );
        }
    }

    // ---------------------------------------------------------------
    public class SerpentKryss : Kryss, ISerpentWeapon
    {
        public override int InitMinHits { get { return SerpentWeaponConfig.Durability; } }
        public override int InitMaxHits { get { return SerpentWeaponConfig.Durability; } }

        [Constructable]
        public SerpentKryss() : base()
        {
            Name = "serpent kryss";
            Hue = SerpentWeaponConfig.SerpentHue;
        }

        public override void OnHit( Mobile attacker, Mobile defender, double damageBonus )
        {
            base.OnHit( attacker, defender, damageBonus );
            SerpentWeaponConfig.TryVenom( this, attacker, defender );
        }

        public SerpentKryss( Serial serial ) : base( serial ) { }
        public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int)0 ); }
        public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); int version = reader.ReadInt(); Hue = SerpentWeaponConfig.SerpentHue; SerpentWeaponConfig.FixName( this ); }
    }

    // ---------------------------------------------------------------
    public class SerpentKatana : Katana, ISerpentWeapon
    {
        public override int InitMinHits { get { return SerpentWeaponConfig.Durability; } }
        public override int InitMaxHits { get { return SerpentWeaponConfig.Durability; } }

        [Constructable]
        public SerpentKatana() : base()
        {
            Name = "serpent katana";
            Hue = SerpentWeaponConfig.SerpentHue;
        }

        public override void OnHit( Mobile attacker, Mobile defender, double damageBonus )
        {
            base.OnHit( attacker, defender, damageBonus );
            SerpentWeaponConfig.TryVenom( this, attacker, defender );
        }

        public SerpentKatana( Serial serial ) : base( serial ) { }
        public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int)0 ); }
        public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); int version = reader.ReadInt(); Hue = SerpentWeaponConfig.SerpentHue; SerpentWeaponConfig.FixName( this ); }
    }

    // ---------------------------------------------------------------
    public class SerpentBow : Bow, ISerpentWeapon
    {
        public override int InitMinHits { get { return SerpentWeaponConfig.Durability; } }
        public override int InitMaxHits { get { return SerpentWeaponConfig.Durability; } }

        [Constructable]
        public SerpentBow() : base()
        {
            Name = "serpent bow";
            Hue = SerpentWeaponConfig.SerpentHue;
        }

        public override void OnHit( Mobile attacker, Mobile defender, double damageBonus )
        {
            base.OnHit( attacker, defender, damageBonus );
            SerpentWeaponConfig.TryVenom( this, attacker, defender );
        }

        public SerpentBow( Serial serial ) : base( serial ) { }
        public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int)0 ); }
        public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); int version = reader.ReadInt(); Hue = SerpentWeaponConfig.SerpentHue; SerpentWeaponConfig.FixName( this ); }
    }

    // ---------------------------------------------------------------
    public class SerpentWarMace : WarMace, ISerpentWeapon
    {
        public override int InitMinHits { get { return SerpentWeaponConfig.Durability; } }
        public override int InitMaxHits { get { return SerpentWeaponConfig.Durability; } }

        [Constructable]
        public SerpentWarMace() : base()
        {
            Name = "serpent war mace";
            Hue = SerpentWeaponConfig.SerpentHue;
        }

        public override void OnHit( Mobile attacker, Mobile defender, double damageBonus )
        {
            base.OnHit( attacker, defender, damageBonus );
            SerpentWeaponConfig.TryVenom( this, attacker, defender );
        }

        public SerpentWarMace( Serial serial ) : base( serial ) { }
        public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int)0 ); }
        public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); int version = reader.ReadInt(); Hue = SerpentWeaponConfig.SerpentHue; SerpentWeaponConfig.FixName( this ); }
    }

    // ---------------------------------------------------------------
    public class SerpentSpear : Spear, ISerpentWeapon
    {
        public override int InitMinHits { get { return SerpentWeaponConfig.Durability; } }
        public override int InitMaxHits { get { return SerpentWeaponConfig.Durability; } }

        [Constructable]
        public SerpentSpear() : base()
        {
            Name = "serpent spear";
            Hue = SerpentWeaponConfig.SerpentHue;
        }

        public override void OnHit( Mobile attacker, Mobile defender, double damageBonus )
        {
            base.OnHit( attacker, defender, damageBonus );
            SerpentWeaponConfig.TryVenom( this, attacker, defender );
        }

        public SerpentSpear( Serial serial ) : base( serial ) { }
        public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int)0 ); }
        public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); int version = reader.ReadInt(); Hue = SerpentWeaponConfig.SerpentHue; SerpentWeaponConfig.FixName( this ); }
    }
}
