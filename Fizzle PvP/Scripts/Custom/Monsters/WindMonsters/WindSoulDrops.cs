// =====================================================================
//  Wind Souls - loot items (all show "(decay: X minutes)" and crumble)
// =====================================================================
using System;
using System.Collections.Generic;
using Server;
using Server.Mobiles;

namespace Server.Items
{
    // =================================================================
    //  SKILL BOOK - double click to gain skill
    // =================================================================
    public class WindSkillBook : Item
    {
        private SkillName m_Skill;
        private double m_Gain;

        [CommandProperty(AccessLevel.GameMaster)]
        public SkillName Skill { get { return m_Skill; } set { m_Skill = value; UpdateName(); } }

        [CommandProperty(AccessLevel.GameMaster)]
        public double Gain { get { return m_Gain; } set { m_Gain = value; UpdateName(); } }

        [Constructable]
        public WindSkillBook() : this(SkillName.Tinkering)
        {
        }

        [Constructable]
        public WindSkillBook(SkillName skill) : base(0xFF1)
        {
            m_Skill = skill;
            m_Gain = Math.Round(WindSoulConfig.SkillBookMinGain + (Utility.RandomDouble() * (WindSoulConfig.SkillBookMaxGain - WindSoulConfig.SkillBookMinGain)), 1);
            Hue = 1153;
            Weight = 1.0;
            UpdateName();
        }

        public static WindSkillBook RandomFrom(SkillName[] pool)
        {
            return new WindSkillBook(pool[Utility.Random(pool.Length)]);
        }

        private void UpdateName()
        {
            Name = String.Format("skill book of {0} (+{1:F1})", SkillInfo.Table[(int)m_Skill].Name, m_Gain);
            InvalidateProperties();
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
                return;
            }

            Skill sk = from.Skills[m_Skill];

            if (sk == null)
                return;

            if (sk.Base >= sk.Cap)
            {
                from.SendMessage("You have already mastered {0}.", sk.Name);
                return;
            }

            double gain = Math.Min(m_Gain, sk.Cap - sk.Base);

            if (from.SkillsTotal + (int)(gain * 10) > from.SkillsCap)
            {
                from.SendMessage("You are at your total skill cap. Lower another skill first.");
                return;
            }

            sk.Base += gain;
            from.SendMessage(0x59, "The winds whisper secrets of {0}. (+{1:F1})", sk.Name, gain);
            from.PlaySound(0x1F7);
            from.FixedParticles(0x376A, 9, 32, 5005, EffectLayer.Waist);
            Delete();
        }

        public WindSkillBook(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: no decay
            writer.WriteEncodedInt((int)m_Skill);
            writer.Write(m_Gain);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Skill = (SkillName)reader.ReadEncodedInt();
            m_Gain = reader.ReadDouble();

            if (version < 1)
                reader.ReadDateTime(); // old decay time, discarded
        }
    }

    // =================================================================
    //  APRON +X (any crafting skill)
    // =================================================================
    public class WindCraftApron : HalfApron, IWindDecay
    {
        private WindGearData m_Data;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_Data.DecayEnd; } set { m_Data.DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public WindCraftApron() : this(SkillName.Tinkering, 5.0, "tinker's apron", 1153)
        {
        }

        [Constructable]
        public WindCraftApron(SkillName skill, double bonus, string name, int hue) : base(hue)
        {
            m_Data = new WindGearData(skill, bonus);
            Name = String.Format("{0} +{1}", name, bonus);
            WindDecay.Track(this);
        }

        public override void OnAdded(object parent) { base.OnAdded(parent); m_Data.Apply(this); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); m_Data.Remove(); }

        public override void GetProperties(ObjectPropertyList list)
        {
            WindDecay.AddProperty(this, list);
            base.GetProperties(list);
            m_Data.AddSkillProperty(list);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public WindCraftApron(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(0);
            m_Data.Serialize(writer);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Data = new WindGearData(reader);
            m_Data.Apply(this);
            WindDecay.Track(this);
        }
    }

    // =================================================================
    //  GLOVES +X
    // =================================================================
    public class WindCraftGloves : LeatherGloves, IWindDecay
    {
        private WindGearData m_Data;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_Data.DecayEnd; } set { m_Data.DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public WindCraftGloves() : this(SkillName.Tinkering, 5.0, "tinker's gloves", 1153)
        {
        }

        [Constructable]
        public WindCraftGloves(SkillName skill, double bonus, string name, int hue) : base()
        {
            m_Data = new WindGearData(skill, bonus);
            Name = String.Format("{0} +{1}", name, bonus);
            Hue = hue;
            WindDecay.Track(this);
        }

        public override void OnAdded(object parent) { base.OnAdded(parent); m_Data.Apply(this); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); m_Data.Remove(); }

        public override void GetProperties(ObjectPropertyList list)
        {
            WindDecay.AddProperty(this, list);
            base.GetProperties(list);
            m_Data.AddSkillProperty(list);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public WindCraftGloves(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(0);
            m_Data.Serialize(writer);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Data = new WindGearData(reader);
            m_Data.Apply(this);
            WindDecay.Track(this);
        }
    }

    // =================================================================
    //  MINING PICKAXE +5
    // =================================================================
    public class WindPickaxe : Pickaxe, IWindDecay
    {
        private WindGearData m_Data;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_Data.DecayEnd; } set { m_Data.DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public WindPickaxe() : this(1153)
        {
        }

        [Constructable]
        public WindPickaxe(int hue) : base()
        {
            m_Data = new WindGearData(SkillName.Mining, 5.0);
            Name = "mining pickaxe +5";
            Hue = hue;
            UsesRemaining = 500;
            WindDecay.Track(this);
        }

        public override void OnAdded(object parent) { base.OnAdded(parent); m_Data.Apply(this); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); m_Data.Remove(); }

        public override void GetProperties(ObjectPropertyList list)
        {
            WindDecay.AddProperty(this, list);
            base.GetProperties(list);
            m_Data.AddSkillProperty(list);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public WindPickaxe(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(0);
            m_Data.Serialize(writer);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Data = new WindGearData(reader);
            m_Data.Apply(this);
            WindDecay.Track(this);
        }
    }

    // =================================================================
    //  FISHING ROD +5
    // =================================================================
    public class WindFishingPole : FishingPole, IWindDecay
    {
        private WindGearData m_Data;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_Data.DecayEnd; } set { m_Data.DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public WindFishingPole() : this(1153)
        {
        }

        [Constructable]
        public WindFishingPole(int hue) : base()
        {
            m_Data = new WindGearData(SkillName.Fishing, 5.0);
            Name = "fishing rod +5";
            Hue = hue;
            WindDecay.Track(this);
        }

        public override void OnAdded(object parent) { base.OnAdded(parent); m_Data.Apply(this); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); m_Data.Remove(); }

        public override void GetProperties(ObjectPropertyList list)
        {
            WindDecay.AddProperty(this, list);
            base.GetProperties(list);
            m_Data.AddSkillProperty(list);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public WindFishingPole(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(0);
            m_Data.Serialize(writer);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Data = new WindGearData(reader);
            m_Data.Apply(this);
            WindDecay.Track(this);
        }
    }

    // =================================================================
    //  TAMING CROOK +10
    // =================================================================
    public class WindTamingCrook : ShepherdsCrook, IWindDecay
    {
        private WindGearData m_Data;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_Data.DecayEnd; } set { m_Data.DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public WindTamingCrook() : this(1153)
        {
        }

        [Constructable]
        public WindTamingCrook(int hue) : base()
        {
            m_Data = new WindGearData(SkillName.AnimalTaming, 10.0);
            Name = "taming crook +10";
            Hue = hue;
            WindDecay.Track(this);
        }

        public override void OnAdded(object parent) { base.OnAdded(parent); m_Data.Apply(this); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); m_Data.Remove(); }

        public override void GetProperties(ObjectPropertyList list)
        {
            WindDecay.AddProperty(this, list);
            base.GetProperties(list);
            m_Data.AddSkillProperty(list);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public WindTamingCrook(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(0);
            m_Data.Serialize(writer);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Data = new WindGearData(reader);
            m_Data.Apply(this);
            WindDecay.Track(this);
        }
    }

    // =================================================================
    //  BAG OF REAGENTS (50 of each)
    // =================================================================
    public class WindRegBag : Bag, IWindDecay
    {
        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public WindRegBag() : this(50)
        {
        }

        [Constructable]
        public WindRegBag(int amount) : base()
        {
            Name = "a bag of wind reagents";
            Hue = 1266;

            DropItem(new BlackPearl(amount));
            DropItem(new Bloodmoss(amount));
            DropItem(new Garlic(amount));
            DropItem(new Ginseng(amount));
            DropItem(new MandrakeRoot(amount));
            DropItem(new Nightshade(amount));
            DropItem(new SulfurousAsh(amount));
            DropItem(new SpidersSilk(amount));

            m_DecayEnd = WindDecay.NewEnd();
            WindDecay.Track(this);
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            WindDecay.AddProperty(this, list);
            base.GetProperties(list);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public WindRegBag(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(0);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_DecayEnd = reader.ReadDateTime();
            WindDecay.Track(this);
        }
    }

    // =================================================================
    //  TOTAL MANA POTION
    // =================================================================
    public class WindTotalManaPotion : Item, IWindDecay
    {
        private static Dictionary<Mobile, DateTime> m_Cooldown = new Dictionary<Mobile, DateTime>();

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public WindTotalManaPotion() : base(0xF08)
        {
            Name = "Total Mana potion";
            Hue = 1266;
            Weight = 1.0;
            m_DecayEnd = WindDecay.NewEnd();
            WindDecay.Track(this);
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001);
                return;
            }

            DateTime next;

            if (m_Cooldown.TryGetValue(from, out next) && DateTime.UtcNow < next)
            {
                from.SendMessage("You must wait a moment before drinking another.");
                return;
            }

            if (from.Mana >= from.ManaMax)
            {
                from.SendMessage("You are already at full mana.");
                return;
            }

            from.Mana = from.ManaMax;
            from.PlaySound(0x2D6);

            if (from.Body.IsHuman && !from.Mounted)
                from.Animate(34, 5, 1, true, false, 0);

            from.FixedParticles(0x375A, 10, 15, 5018, 1266, 0, EffectLayer.Waist);
            from.AddToBackpack(new Bottle());

            m_Cooldown[from] = DateTime.UtcNow + TimeSpan.FromSeconds(WindSoulConfig.TManaCooldownSeconds);
            Delete();
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            WindDecay.AddProperty(this, list);
            base.GetProperties(list);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public WindTotalManaPotion(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(0);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_DecayEnd = reader.ReadDateTime();
            WindDecay.Track(this);
        }
    }

    // =================================================================
    //  SHRUNK HORSE - double click to release a tamed horse
    // =================================================================
    public class WindShrunkHorse : Item, IWindDecay
    {
        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public WindShrunkHorse() : base(0x211F)
        {
            Name = "a shrunken horse";
            Weight = 1.0;
            m_DecayEnd = WindDecay.NewEnd();
            WindDecay.Track(this);
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001);
                return;
            }

            if (from.Followers + 1 > from.FollowersMax)
            {
                from.SendLocalizedMessage(1049611); // You have too many followers to control that creature.
                return;
            }

            Horse horse = new Horse();

            if (!horse.SetControlMaster(from))
            {
                horse.Delete();
                from.SendMessage("You cannot control that creature.");
                return;
            }

            horse.IsBonded = false;
            horse.MoveToWorld(from.Location, from.Map);
            horse.ControlTarget = from;
            horse.ControlOrder = OrderType.Follow;

            from.PlaySound(0x1F2);
            from.SendMessage(0x59, "The horse grows back to full size!");
            Delete();
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            WindDecay.AddProperty(this, list);
            base.GetProperties(list);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public WindShrunkHorse(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(0);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_DecayEnd = reader.ReadDateTime();
            WindDecay.Track(this);
        }
    }

    // =================================================================
    //  JESTER CLOTHING - random piece, rare hue
    // =================================================================
    public class WindJesterGarment : BaseClothing
    {
        private static int[] m_IDs = new int[] { 0x171C, 0x1F9F, 0x1515, 0x1541, 0x170D, 0x1EFD, 0x1537 };
        private static Layer[] m_Layers = new Layer[] { Layer.Helm, Layer.OuterTorso, Layer.Cloak, Layer.MiddleTorso, Layer.Shoes, Layer.Shirt, Layer.OuterLegs };
        private static string[] m_Names = new string[] { "jester's hat", "jester's suit", "cloak", "body sash", "sandals", "fancy shirt", "kilt" };

        [Constructable]
        public WindJesterGarment() : this(Utility.Random(m_IDs.Length))
        {
        }

        [Constructable]
        public WindJesterGarment(int index) : base(m_IDs[index % m_IDs.Length], m_Layers[index % m_IDs.Length], Utility.RandomList(WindSoulConfig.JesterHues))
        {
            Name = "windswept " + m_Names[index % m_IDs.Length];
        }

        public WindJesterGarment(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: no decay
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();

            if (version < 1)
                reader.ReadDateTime(); // old decay time, discarded
        }
    }
}
