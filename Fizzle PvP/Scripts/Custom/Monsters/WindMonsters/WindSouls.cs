// =====================================================================
//  Wind Souls - the monsters
//  [add TinkerWindSoul, BlacksmithWindSoul, MinerWindSoul,
//       CarpenterWindSoul, MapMakerWindSoul, FishermanWindSoul,
//       MageWindSoul, AlchemistWindSoul, FarmerWindSoul, JesterWindSoul
// =====================================================================
using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Network;

namespace Server.Mobiles
{
    // =================================================================
    //  BASE - strong human soul with a "Wind Gust" area attack
    // =================================================================
    public abstract class BaseWindSoul : BaseCreature
    {
        private int m_ThemeHue;
        private DateTime m_NextGust;

        [CommandProperty(AccessLevel.GameMaster)]
        public int ThemeHue { get { return m_ThemeHue; } set { m_ThemeHue = value; } }

        public BaseWindSoul(AIType ai, string name, int themeHue)
            : base(ai, FightMode.Closest, 10, 1, 0.2, 0.4)
        {
            m_ThemeHue = themeHue;

            Name = name;
            Female = Utility.RandomBool();
            Body = Female ? 0x191 : 0x190;
            Hue = WindSoulConfig.BodyHue;

            HairItemID = Utility.RandomList(0x203B, 0x203C, 0x203D, 0x2044, 0x2045);
            HairHue = 1153;

            SetStr(850, 1000);
            SetDex(150, 200);
            SetInt(250, 350);

            SetHits(2200, 2800);
            SetStam(300, 400);

            SetDamage(22, 30);

            SetDamageType(ResistanceType.Physical, 60);
            SetDamageType(ResistanceType.Energy, 40);

            SetResistance(ResistanceType.Physical, 65, 75);
            SetResistance(ResistanceType.Fire, 55, 65);
            SetResistance(ResistanceType.Cold, 55, 65);
            SetResistance(ResistanceType.Poison, 55, 65);
            SetResistance(ResistanceType.Energy, 60, 70);

            SetSkill(SkillName.Wrestling, 115.0, 120.0);
            SetSkill(SkillName.Swords, 115.0, 120.0);
            SetSkill(SkillName.Macing, 115.0, 120.0);
            SetSkill(SkillName.Fencing, 115.0, 120.0);
            SetSkill(SkillName.Tactics, 115.0, 120.0);
            SetSkill(SkillName.Anatomy, 110.0, 120.0);
            SetSkill(SkillName.MagicResist, 115.0, 120.0);
            SetSkill(SkillName.Parry, 100.0, 110.0);

            Fame = 22000;
            Karma = -22000;
            VirtualArmor = 60;
        }

        // ---------------- behaviour ----------------
        public override bool AlwaysMurderer { get { return true; } }
        public override bool BardImmune { get { return true; } }
        public override bool AutoDispel { get { return true; } }
        public override bool CanRummageCorpses { get { return false; } }
        public override bool ShowFameTitle { get { return false; } }

        public override void GenerateLoot()
        {
            AddLoot(LootPack.UltraRich);
            AddLoot(LootPack.Rich);
        }

        // ---------------- equipment helper ----------------
        protected void WearGear(Item item, int hue)
        {
            if (hue >= 0)
                item.Hue = hue;

            item.Movable = false; // worn gear does not drop
            AddItem(item);
        }

        // ---------------- drops ----------------
        protected abstract void AddWindDrops(Container c);

        protected void TryDrop(Container c, double chance, Item item)
        {
            if (LuckRoll(chance))
                c.DropItem(item);
            else
                item.Delete();
        }

        protected void TrySkillBook(Container c, SkillName[] pool)
        {
            if (LuckRoll(WindSoulConfig.SkillBookChance))
                c.DropItem(WindSkillBook.RandomFrom(pool));
        }

        // Killer's luck % for this death's drops (see Server.Misc.LuckSystem).
        private int m_DropLuck;

        protected bool LuckRoll(double chance)
        {
            return WindSoulConfig.Roll(Server.Misc.LuckSystem.Boost(chance, m_DropLuck));
        }

        public override void OnDeath(Container c)
        {
            base.OnDeath(c);

            if (c != null)
            {
                m_DropLuck = Server.Misc.LuckSystem.GetKillerLuck(this);
                AddWindDrops(c);
                m_DropLuck = 0;
            }
        }

        // ---------------- Wind Gust ----------------
        public override void OnThink()
        {
            base.OnThink();

            if (Combatant == null || Map == null || Map == Map.Internal || DateTime.UtcNow < m_NextGust)
                return;

            if (!InRange(Combatant, 8))
                return;

            m_NextGust = DateTime.UtcNow + TimeSpan.FromSeconds(Utility.RandomMinMax(15, 25));
            DoWindGust();
        }

        public virtual void DoWindGust()
        {
            List<Mobile> targets = new List<Mobile>();

            IPooledEnumerable eable = GetMobilesInRange(6);

            foreach (Mobile m in eable)
            {
                if (m == this || !m.Alive || !CanBeHarmful(m))
                    continue;

                if (m.Player || (m is BaseCreature && ((BaseCreature)m).Controlled))
                    targets.Add(m);
            }

            eable.Free();

            if (targets.Count == 0)
                return;

            PublicOverheadMessage(MessageType.Regular, 0x480, false, "*a howling gust of wind tears through the area*");
            PlaySound(655);

            for (int i = 0; i < targets.Count; ++i)
            {
                Mobile m = targets[i];

                DoHarmful(m);
                m.FixedParticles(0x3728, 10, 15, 9955, EffectLayer.Waist);
                AOS.Damage(m, this, Utility.RandomMinMax(25, 40), 0, 0, 0, 0, 100);
                m.Stam -= Utility.RandomMinMax(15, 25);
            }
        }

        public BaseWindSoul(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(0);
            writer.Write(m_ThemeHue);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_ThemeHue = reader.ReadInt();
        }
    }

    // =================================================================
    //  TINKER
    // =================================================================
    public class TinkerWindSoul : BaseWindSoul
    {
        [Constructable]
        public TinkerWindSoul() : base(AIType.AI_Melee, "a tinker's wind soul", 1266)
        {
            WearGear(new FancyShirt(), ThemeHue);
            WearGear(new LongPants(), Utility.RandomNeutralHue());
            WearGear(new Shoes(), Utility.RandomNeutralHue());
            WearGear(new FullApron(), ThemeHue);
            WearGear(new SkullCap(), ThemeHue);
            WearGear(new LeatherGloves(), ThemeHue);
            WearGear(new TinkerTools(), -1);

            SetSkill(SkillName.Tinkering, 120.0);
        }

        protected override void AddWindDrops(Container c)
        {
            TrySkillBook(c, new SkillName[] { SkillName.Tinkering });
            TryDrop(c, WindSoulConfig.ApronChance, new WindCraftApron(SkillName.Tinkering, 5.0, "tinker's apron", ThemeHue));
            TryDrop(c, WindSoulConfig.GlovesChance, new WindCraftGloves(SkillName.Tinkering, 5.0, "tinker's gloves", ThemeHue));
        }

        public TinkerWindSoul(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadEncodedInt(); }
    }

    // =================================================================
    //  BLACKSMITH - hits harder
    // =================================================================
    public class BlacksmithWindSoul : BaseWindSoul
    {
        [Constructable]
        public BlacksmithWindSoul() : base(AIType.AI_Melee, "a blacksmith's wind soul", 1109)
        {
            WearGear(new Shirt(), Utility.RandomNeutralHue());
            WearGear(new LongPants(), Utility.RandomNeutralHue());
            WearGear(new ThighBoots(), ThemeHue);
            WearGear(new FullApron(), ThemeHue);
            WearGear(new Bandana(), ThemeHue);
            WearGear(new LeatherGloves(), ThemeHue);
            WearGear(new WarHammer(), ThemeHue);

            SetStr(1000, 1150);
            SetDamage(28, 36);
            SetSkill(SkillName.Blacksmith, 120.0);
        }

        protected override void AddWindDrops(Container c)
        {
            TrySkillBook(c, new SkillName[] { SkillName.Blacksmith });
            TryDrop(c, WindSoulConfig.ApronChance, new WindCraftApron(SkillName.Blacksmith, 5.0, "blacksmith's apron", ThemeHue));
            TryDrop(c, WindSoulConfig.GlovesChance, new WindCraftGloves(SkillName.Blacksmith, 5.0, "blacksmith's gloves", ThemeHue));
        }

        public BlacksmithWindSoul(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadEncodedInt(); }
    }

    // =================================================================
    //  MINER - extra tough
    // =================================================================
    public class MinerWindSoul : BaseWindSoul
    {
        [Constructable]
        public MinerWindSoul() : base(AIType.AI_Melee, "a miner's wind soul", 2213)
        {
            WearGear(new Shirt(), Utility.RandomNeutralHue());
            WearGear(new ShortPants(), Utility.RandomNeutralHue());
            WearGear(new Boots(), Utility.RandomNeutralHue());
            WearGear(new HalfApron(), ThemeHue);
            WearGear(new LeatherCap(), ThemeHue);
            WearGear(new LeatherGloves(), ThemeHue);
            WearGear(new Pickaxe(), ThemeHue);

            SetHits(2800, 3200);
            SetResistance(ResistanceType.Physical, 75, 85);
            SetSkill(SkillName.Mining, 120.0);
        }

        protected override void AddWindDrops(Container c)
        {
            TrySkillBook(c, new SkillName[] { SkillName.Mining });
            TryDrop(c, WindSoulConfig.ToolChance, new WindPickaxe(ThemeHue));
            TryDrop(c, WindSoulConfig.GlovesChance, new WindCraftGloves(SkillName.Mining, 5.0, "miner's gloves", ThemeHue));
            TryDrop(c, WindSoulConfig.ApronChance, new WindCraftApron(SkillName.Mining, 5.0, "miner's apron", ThemeHue));
        }

        public MinerWindSoul(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadEncodedInt(); }
    }

    // =================================================================
    //  CARPENTER
    // =================================================================
    public class CarpenterWindSoul : BaseWindSoul
    {
        [Constructable]
        public CarpenterWindSoul() : base(AIType.AI_Melee, "a carpenter's wind soul", 2418)
        {
            WearGear(new Shirt(), Utility.RandomNeutralHue());
            WearGear(new LongPants(), Utility.RandomNeutralHue());
            WearGear(new Boots(), Utility.RandomNeutralHue());
            WearGear(new FullApron(), ThemeHue);
            WearGear(new StrawHat(), ThemeHue);
            WearGear(new Hatchet(), ThemeHue);

            SetSkill(SkillName.Carpentry, 120.0);
            SetSkill(SkillName.Lumberjacking, 120.0);
        }

        protected override void AddWindDrops(Container c)
        {
            TrySkillBook(c, new SkillName[] { SkillName.Carpentry });
            TryDrop(c, WindSoulConfig.ApronChance, new WindCraftApron(SkillName.Carpentry, 5.0, "carpenter's apron", ThemeHue));
        }

        public CarpenterWindSoul(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadEncodedInt(); }
    }

    // =================================================================
    //  MAP MAKER
    // =================================================================
    public class MapMakerWindSoul : BaseWindSoul
    {
        [Constructable]
        public MapMakerWindSoul() : base(AIType.AI_Melee, "a map maker's wind soul", 1172)
        {
            WearGear(new Doublet(), ThemeHue);
            WearGear(new LongPants(), Utility.RandomNeutralHue());
            WearGear(new Boots(), Utility.RandomNeutralHue());
            WearGear(new Cloak(), ThemeHue);
            WearGear(new FeatheredHat(), ThemeHue);
            WearGear(new HalfApron(), Utility.RandomNeutralHue());
            WearGear(new QuarterStaff(), ThemeHue);

            SetSkill(SkillName.Cartography, 120.0);
        }

        protected override void AddWindDrops(Container c)
        {
            TrySkillBook(c, new SkillName[] { SkillName.Cartography });
            TryDrop(c, WindSoulConfig.ApronChance, new WindCraftApron(SkillName.Cartography, 5.0, "cartographer's apron", ThemeHue));
        }

        public MapMakerWindSoul(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadEncodedInt(); }
    }

    // =================================================================
    //  FISHERMAN - cold damage
    // =================================================================
    public class FishermanWindSoul : BaseWindSoul
    {
        [Constructable]
        public FishermanWindSoul() : base(AIType.AI_Melee, "a fisherman's wind soul", 1365)
        {
            WearGear(new Shirt(), Utility.RandomNeutralHue());
            WearGear(new ShortPants(), Utility.RandomNeutralHue());
            WearGear(new Sandals(), Utility.RandomNeutralHue());
            WearGear(new FloppyHat(), ThemeHue);
            WearGear(new HalfApron(), ThemeHue);
            WearGear(new FishingPole(), ThemeHue);

            SetDamageType(ResistanceType.Physical, 40);
            SetDamageType(ResistanceType.Energy, 0);
            SetDamageType(ResistanceType.Cold, 60);
            SetSkill(SkillName.Fishing, 120.0);
        }

        protected override void AddWindDrops(Container c)
        {
            TrySkillBook(c, new SkillName[] { SkillName.Fishing });
            TryDrop(c, WindSoulConfig.ToolChance, new WindFishingPole(ThemeHue));
            TryDrop(c, WindSoulConfig.ApronChance, new WindCraftApron(SkillName.Fishing, 5.0, "fisherman's apron", ThemeHue));
        }

        public FishermanWindSoul(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadEncodedInt(); }
    }

    // =================================================================
    //  MAGE - casts 120 magery
    // =================================================================
    public class MageWindSoul : BaseWindSoul
    {
        [Constructable]
        public MageWindSoul() : base(AIType.AI_Mage, "a mage's wind soul", 1266)
        {
            WearGear(new Robe(), ThemeHue);
            WearGear(new WizardsHat(), ThemeHue);
            WearGear(new Sandals(), ThemeHue);
            WearGear(new GnarledStaff(), ThemeHue);

            SetStr(600, 700);
            SetInt(900, 1000);
            SetMana(1500, 1800);
            SetDamage(15, 22);

            SetSkill(SkillName.Magery, 120.0);
            SetSkill(SkillName.EvalInt, 120.0);
            SetSkill(SkillName.Meditation, 120.0);
            SetSkill(SkillName.MagicResist, 120.0);
        }

        protected override void AddWindDrops(Container c)
        {
            TryDrop(c, WindSoulConfig.RegBagChance, new WindRegBag(50));
            TrySkillBook(c, new SkillName[] { SkillName.Magery, SkillName.EvalInt, SkillName.Meditation });
            TryDrop(c, WindSoulConfig.ApronChance, new WindCraftApron(SkillName.Magery, 5.0, "mage's apron", ThemeHue));
        }

        public MageWindSoul(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadEncodedInt(); }
    }

    // =================================================================
    //  ALCHEMIST - deadly poison hits
    // =================================================================
    public class AlchemistWindSoul : BaseWindSoul
    {
        [Constructable]
        public AlchemistWindSoul() : base(AIType.AI_Melee, "an alchemist's wind soul", 1272)
        {
            WearGear(new FancyShirt(), Utility.RandomNeutralHue());
            WearGear(new LongPants(), Utility.RandomNeutralHue());
            WearGear(new Shoes(), Utility.RandomNeutralHue());
            WearGear(new FullApron(), ThemeHue);
            WearGear(new WideBrimHat(), ThemeHue);
            WearGear(new Dagger(), ThemeHue);

            SetSkill(SkillName.Alchemy, 120.0);
            SetSkill(SkillName.Poisoning, 120.0);
        }

        public override Poison HitPoison { get { return Poison.Deadly; } }
        public override Poison PoisonImmune { get { return Poison.Lethal; } }

        protected override void AddWindDrops(Container c)
        {
            if (LuckRoll(WindSoulConfig.TManaChance))
            {
                for (int i = 0; i < 5; ++i)
                    c.DropItem(new WindTotalManaPotion());
            }

            TrySkillBook(c, new SkillName[] { SkillName.Alchemy });
            TryDrop(c, WindSoulConfig.ApronChance, new WindCraftApron(SkillName.Alchemy, 5.0, "alchemist's apron", ThemeHue));
        }

        public AlchemistWindSoul(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadEncodedInt(); }
    }

    // =================================================================
    //  FARMER (tamer)
    // =================================================================
    public class FarmerWindSoul : BaseWindSoul
    {
        [Constructable]
        public FarmerWindSoul() : base(AIType.AI_Melee, "a farmer's wind soul", 1435)
        {
            WearGear(new Shirt(), Utility.RandomNeutralHue());
            WearGear(new ShortPants(), Utility.RandomNeutralHue());
            WearGear(new Boots(), Utility.RandomNeutralHue());
            WearGear(new HalfApron(), ThemeHue);
            WearGear(new StrawHat(), ThemeHue);
            WearGear(new BodySash(), ThemeHue);
            WearGear(new ShepherdsCrook(), ThemeHue);

            SetSkill(SkillName.AnimalTaming, 120.0);
            SetSkill(SkillName.AnimalLore, 120.0);
            SetSkill(SkillName.Veterinary, 120.0);
        }

        protected override void AddWindDrops(Container c)
        {
            TryDrop(c, WindSoulConfig.HorseChance, new WindShrunkHorse());
            TrySkillBook(c, new SkillName[] { SkillName.AnimalTaming, SkillName.AnimalLore, SkillName.Veterinary });
            TryDrop(c, WindSoulConfig.CrookChance, new WindTamingCrook(ThemeHue));
            TryDrop(c, WindSoulConfig.ApronChance, new WindCraftApron(SkillName.AnimalTaming, 5.0, "taming apron", ThemeHue));
        }

        public FarmerWindSoul(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadEncodedInt(); }
    }

    // =================================================================
    //  JESTER - fast and slippery
    // =================================================================
    public class JesterWindSoul : BaseWindSoul
    {
        [Constructable]
        public JesterWindSoul() : base(AIType.AI_Melee, "a jester's wind soul", Utility.RandomList(WindSoulConfig.JesterHues))
        {
            WearGear(new JesterSuit(), ThemeHue);
            WearGear(new JesterHat(), Utility.RandomList(WindSoulConfig.JesterHues));
            WearGear(new Shoes(), ThemeHue);

            SetDex(250, 300);
            SetHits(2000, 2400);
            SetSkill(SkillName.Musicianship, 120.0);
            SetSkill(SkillName.Provocation, 120.0);
            SetSkill(SkillName.Peacemaking, 120.0);
            SetSkill(SkillName.Discordance, 120.0);
        }

        protected override void AddWindDrops(Container c)
        {
            TrySkillBook(c, new SkillName[] { SkillName.Musicianship, SkillName.Provocation, SkillName.Peacemaking, SkillName.Discordance });
            TryDrop(c, WindSoulConfig.JesterClothChance, new WindJesterGarment());
        }

        public JesterWindSoul(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadEncodedInt(); }
    }
}
