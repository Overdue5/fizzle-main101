// =====================================================================
//  Wind Souls - shared system
//  Config, decay timer ("(decay: X minutes)" label) and skill-bonus gear
// =====================================================================
using System;
using System.Collections.Generic;
using Server;
using Server.Items;

namespace Server.Items
{
    // -----------------------------------------------------------------
    //  CONFIG - tweak drop rates / decay here
    // -----------------------------------------------------------------
    public static class WindSoulConfig
    {
        // How long the +skill gear (aprons, gloves, pickaxe, rod, crook) lasts.
        // Every new drop gets a fresh timer of this length.
        public static int GearDecayDays = 7;

        // How long the consumables (reg bag, total manas, shrunk horse) last, in minutes.
        public static int DecayMinutes = 120;

        // Drop chances (0.05 = 5%). Each item is rolled separately.
        public static double SkillBookChance   = 0.10;
        public static double ApronChance       = 0.04;
        public static double GlovesChance      = 0.04;
        public static double ToolChance        = 0.03; // +5 pickaxe, +5 fishing rod
        public static double CrookChance       = 0.02; // +10 taming crook
        public static double HorseChance       = 0.03; // shrunk horse
        public static double RegBagChance      = 0.10; // 50 of each reg
        public static double TManaChance       = 0.08; // 5 total mana potions
        public static double JesterClothChance = 0.05; // rare-hued clothing

        // Skill book gain range (random per book).
        public static double SkillBookMinGain = 1.0;
        public static double SkillBookMaxGain = 5.0;

        // Seconds between total mana potions.
        public static int TManaCooldownSeconds = 10;

        // Skin hue for the souls (961 = pale white).
        public static int BodyHue = 961;

        // "Nice" hues used for jester clothing drops.
        public static int[] JesterHues = new int[]
        {
            1153, 1150, 1161, 1157, 1172, 1175, 1266, 1281, 1289, 1194, 1109, 1260
        };

        public static bool Roll(double chance)
        {
            return Utility.RandomDouble() < chance;
        }
    }

    // -----------------------------------------------------------------
    //  DECAY - every item implementing IWindDecay shows
    //      (decay: 102 minutes)
    //      taming crook +10
    //  and is deleted when the time runs out.
    // -----------------------------------------------------------------
    public interface IWindDecay
    {
        DateTime DecayEnd { get; set; }
    }

    public static class WindDecay
    {
        private static List<Item> m_Items = new List<Item>();

        public static void Initialize()
        {
            Timer.DelayCall(TimeSpan.FromMinutes(1.0), TimeSpan.FromMinutes(1.0), new TimerCallback(OnTick));
        }

        public static DateTime NewEnd()
        {
            return DateTime.UtcNow + TimeSpan.FromMinutes(WindSoulConfig.DecayMinutes);
        }

        public static DateTime NewGearEnd()
        {
            return DateTime.UtcNow + TimeSpan.FromDays(WindSoulConfig.GearDecayDays);
        }

        // "6 days 23 hours", "5 hours 12 minutes" or "42 minutes"
        public static string TimeLeftText(Item item)
        {
            int mins = MinutesLeft(item);

            if (mins >= 1440)
            {
                int days = mins / 1440;
                int hours = (mins % 1440) / 60;
                return String.Format("{0} day{1} {2} hour{3}", days, days == 1 ? "" : "s", hours, hours == 1 ? "" : "s");
            }

            if (mins >= 60)
            {
                int hours = mins / 60;
                int rem = mins % 60;
                return String.Format("{0} hour{1} {2} minute{3}", hours, hours == 1 ? "" : "s", rem, rem == 1 ? "" : "s");
            }

            return String.Format("{0} minute{1}", mins, mins == 1 ? "" : "s");
        }

        public static void Track(Item item)
        {
            if (item != null && !m_Items.Contains(item))
                m_Items.Add(item);
        }

        public static int MinutesLeft(Item item)
        {
            IWindDecay d = item as IWindDecay;

            if (d == null)
                return 0;

            double mins = (d.DecayEnd - DateTime.UtcNow).TotalMinutes;
            return Math.Max(1, (int)Math.Ceiling(mins));
        }

        // Call FIRST in GetProperties so the line sits above the item name.
        public static void AddProperty(Item item, ObjectPropertyList list)
        {
            list.Add(1060658, "{0}\t{1}", "(decay", TimeLeftText(item) + ")"); // ~1_val~: ~2_val~
        }

        // Pre-AOS single click label (shown above the name).
        public static void Label(Item item, Mobile from)
        {
            item.LabelTo(from, String.Format("(decay: {0})", TimeLeftText(item)));
        }

        private static void OnTick()
        {
            DateTime now = DateTime.UtcNow;

            for (int i = m_Items.Count - 1; i >= 0; --i)
            {
                Item item = m_Items[i];

                if (item == null || item.Deleted)
                {
                    m_Items.RemoveAt(i);
                    continue;
                }

                IWindDecay d = item as IWindDecay;

                if (d == null || now >= d.DecayEnd)
                {
                    m_Items.RemoveAt(i);

                    Mobile owner = item.RootParent as Mobile;

                    if (owner != null && owner.Player)
                        owner.SendMessage(0x22, "Your {0} crumbles away on the wind.", item.Name != null ? item.Name : "item");

                    item.Delete();
                }
                else
                {
                    item.InvalidateProperties();
                }
            }
        }
    }

    // -----------------------------------------------------------------
    //  GEAR DATA - skill bonus + decay, works pre-AOS and AOS
    //  (uses a SkillMod, so the bonus works on any era)
    // -----------------------------------------------------------------
    public class WindGearData
    {
        public SkillName Skill;
        public double Bonus;
        public DateTime DecayEnd;

        private SkillMod m_Mod;

        public WindGearData(SkillName skill, double bonus)
        {
            Skill = skill;
            Bonus = bonus;
            DecayEnd = WindDecay.NewGearEnd();
        }

        public WindGearData(GenericReader reader)
        {
            int version = reader.ReadEncodedInt();

            Skill = (SkillName)reader.ReadEncodedInt();
            Bonus = reader.ReadDouble();
            DecayEnd = reader.ReadDateTime();
        }

        public void Serialize(GenericWriter writer)
        {
            writer.WriteEncodedInt(0); // version

            writer.WriteEncodedInt((int)Skill);
            writer.Write(Bonus);
            writer.Write(DecayEnd);
        }

        public void Apply(Item item)
        {
            Remove();

            Mobile m = item.Parent as Mobile;

            if (m == null || Bonus <= 0)
                return;

            m_Mod = new DefaultSkillMod(Skill, true, Bonus);
            m_Mod.ObeyCap = true;
            m.AddSkillMod(m_Mod);
        }

        public void Remove()
        {
            if (m_Mod != null)
            {
                m_Mod.Remove();
                m_Mod = null;
            }
        }

        public void AddSkillProperty(ObjectPropertyList list)
        {
            if (Bonus > 0)
                list.Add(1060451, "#{0}\t{1}", 1044060 + (int)Skill, Bonus); // ~1_skillname~ +~2_val~
        }
    }
}
