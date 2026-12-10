// =====================================================================
//  Luck clothing - hue 68, each piece rolls 1-5% luck (LuckSystem).
//  Named "luck bandana" etc.; the luck % shows on the status window (Luck).
//  Decays like wind soul gear (WindDecay, 7 days). [luck shows your total.
//  [add randomluckclothing gives a random piece; [add luckshirt etc. a set type.
// =====================================================================
using System;
using Server;
using Server.Misc;

namespace Server.Items
{
    public static class LuckClothing
    {
        private static Type[] m_Types = new Type[]
            {
                typeof(LuckShirt),
                typeof(LuckFancyShirt),
                typeof(LuckDoublet),
                typeof(LuckTunic),
                typeof(LuckSurcoat),
                typeof(LuckRobe),
                typeof(LuckCloak),
                typeof(LuckKilt),
                typeof(LuckSkirt),
                typeof(LuckLongPants),
                typeof(LuckShortPants),
                typeof(LuckBandana),
                typeof(LuckSkullCap),
                typeof(LuckFloppyHat),
                typeof(LuckBoots),
                typeof(LuckSandals),
                typeof(LuckBodySash),
                typeof(LuckHalfApron),
            };

        public static Item CreateRandom()
        {
            return (Item)Activator.CreateInstance(m_Types[Utility.Random(m_Types.Length)]);
        }
    }

    // [add randomluckclothing -> drops a random luck piece where you target / in your pack
    public class RandomLuckClothing : Item
    {
        [Constructable]
        public RandomLuckClothing() : base(0x1517)
        {
            Timer.DelayCall(TimeSpan.Zero, new TimerCallback(Replace));
        }

        private void Replace()
        {
            if (Deleted)
                return;

            Item item = LuckClothing.CreateRandom();

            if (Parent is Container)
                ((Container)Parent).DropItem(item);
            else if (Parent is Mobile)
                ((Mobile)Parent).AddToBackpack(item);
            else
                item.MoveToWorld(Location, Map);

            Delete();
        }

        public RandomLuckClothing(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.WriteEncodedInt(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); reader.ReadEncodedInt(); Timer.DelayCall(TimeSpan.Zero, new TimerCallback(Delete)); }
    }

    public class LuckShirt : Shirt, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckShirt() : base(LuckSystem.ClothingHue)
        {
            Name = "luck shirt";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckShirt(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckFancyShirt : FancyShirt, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckFancyShirt() : base(LuckSystem.ClothingHue)
        {
            Name = "luck fancy shirt";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckFancyShirt(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckDoublet : Doublet, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckDoublet() : base(LuckSystem.ClothingHue)
        {
            Name = "luck doublet";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckDoublet(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckTunic : Tunic, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckTunic() : base(LuckSystem.ClothingHue)
        {
            Name = "luck tunic";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckTunic(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckSurcoat : Surcoat, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckSurcoat() : base(LuckSystem.ClothingHue)
        {
            Name = "luck surcoat";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckSurcoat(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckRobe : Robe, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckRobe() : base(LuckSystem.ClothingHue)
        {
            Name = "luck robe";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckRobe(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckCloak : Cloak, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckCloak() : base(LuckSystem.ClothingHue)
        {
            Name = "luck cloak";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckCloak(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckKilt : Kilt, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckKilt() : base(LuckSystem.ClothingHue)
        {
            Name = "luck kilt";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckKilt(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckSkirt : Skirt, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckSkirt() : base(LuckSystem.ClothingHue)
        {
            Name = "luck skirt";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckSkirt(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckLongPants : LongPants, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckLongPants() : base(LuckSystem.ClothingHue)
        {
            Name = "luck long pants";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckLongPants(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckShortPants : ShortPants, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckShortPants() : base(LuckSystem.ClothingHue)
        {
            Name = "luck short pants";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckShortPants(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckBandana : Bandana, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckBandana() : base(LuckSystem.ClothingHue)
        {
            Name = "luck bandana";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckBandana(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckSkullCap : SkullCap, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckSkullCap() : base(LuckSystem.ClothingHue)
        {
            Name = "luck skull cap";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckSkullCap(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckFloppyHat : FloppyHat, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckFloppyHat() : base(LuckSystem.ClothingHue)
        {
            Name = "luck floppy hat";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckFloppyHat(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckBoots : Boots, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckBoots() : base(LuckSystem.ClothingHue)
        {
            Name = "luck boots";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckBoots(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckSandals : Sandals, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckSandals() : base(LuckSystem.ClothingHue)
        {
            Name = "luck sandals";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckSandals(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckBodySash : BodySash, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckBodySash() : base(LuckSystem.ClothingHue)
        {
            Name = "luck body sash";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckBodySash(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }

    public class LuckHalfApron : HalfApron, ILuckItem, IWindDecay
    {
        private int m_Luck;

        [CommandProperty(AccessLevel.GameMaster)]
        public int LuckBonus { get { return m_Luck; } set { m_Luck = LuckSystem.ClampPiece(value); InvalidateProperties(); } }

        private DateTime m_DecayEnd;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DecayEnd { get { return m_DecayEnd; } set { m_DecayEnd = value; InvalidateProperties(); } }

        [Constructable]
        public LuckHalfApron() : base(LuckSystem.ClothingHue)
        {
            Name = "luck half apron";
            m_Luck = LuckSystem.RollPieceLuck();
            m_DecayEnd = WindDecay.NewGearEnd(); // same 7-day decay as wind soul gear
            WindDecay.Track(this);
        }

        public override void OnSingleClick(Mobile from) { WindDecay.Label(this, from); base.OnSingleClick(from); }

        public override void OnAdded(object parent) { base.OnAdded(parent); LuckSystem.OnLuckChanged(parent); }
        public override void OnRemoved(object parent) { base.OnRemoved(parent); LuckSystem.OnLuckChanged(parent); }

        public override void GetProperties(ObjectPropertyList list) { WindDecay.AddProperty(this, list); base.GetProperties(list); }

        public LuckHalfApron(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.WriteEncodedInt(1); // version 1: decay
            writer.Write(m_Luck);
            writer.Write(m_DecayEnd);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadEncodedInt();
            m_Luck = reader.ReadInt();
            m_DecayEnd = version >= 1 ? reader.ReadDateTime() : WindDecay.NewGearEnd();
            if (Name == null) Name = LuckSystem.DefaultName(this);
            WindDecay.Track(this);
        }
    }
}
