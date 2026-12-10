// =====================================================================
//  Fizzle luck system
//
//  Luck is an AOS stat and does nothing on a T2A core, so Fizzle has its
//  own: luck clothing (hue 68) gives a random 1-5% luck per piece, worn
//  pieces add up (capped) and show as Luck on the status window. Luck belongs to the top damager with looting
//  rights (a pet's damage counts for its owner) and gives, kept small:
//    - Gold:   luck% chance that the corpse gold is raised by 10-25%.
//    - Weapons: luck% chance to roll a looted magic weapon's damage level
//              and accuracy level twice and keep the better one.
//    - Rares:  monster rare-drop chances (wind souls, Blackthorn plate)
//              are multiplied by (1 + luck%), e.g. 4% -> 5% at 25 luck.
//  Strong monsters (fame >= 10,000) can drop luck clothing.
// =====================================================================
using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;

namespace Server.Misc
{
    public interface ILuckItem
    {
        int LuckBonus { get; set; }
    }

    public static class LuckSystem
    {
        // ---------------- config ----------------
        public static bool Enabled = true;

        public static int ClothingHue = 68;

        public static int PieceMinLuck = 1;    // luck % per piece
        public static int PieceMaxLuck = 5;
        public static int MaxLuck = 25;        // cap on total worn luck %

        public static int GoldBonusMinPct = 10; // gold raised by 10-25% when luck procs
        public static int GoldBonusMaxPct = 25;

        // Luck clothing drops: monsters with at least DropMinFame fame.
        public static int DropMinFame = 10000;
        public static double DropChance = 0.01;        // fame 10,000-19,999
        public static int DropHighFame = 20000;
        public static double DropChanceHigh = 0.02;    // fame 20,000+

        // ---------------- luck ----------------
        public static void Initialize()
        {
            CommandSystem.Register("Luck", AccessLevel.Player, new CommandEventHandler(Luck_OnCommand));
        }

        [Usage("Luck")]
        [Description("Shows your luck from worn luck clothing.")]
        private static void Luck_OnCommand(CommandEventArgs e)
        {
            e.Mobile.SendMessage("Your luck is {0}% (max {1}%).", GetLuck(e.Mobile), MaxLuck);
        }

        public static int RollPieceLuck()
        {
            return Utility.RandomMinMax(PieceMinLuck, PieceMaxLuck);
        }

        public static int ClampPiece(int value)
        {
            return Math.Max(0, Math.Min(100, value));
        }

        // Total luck % from worn luck items, capped.
        public static int GetLuck(Mobile m)
        {
            if (!Enabled || m == null)
                return 0;

            int luck = 0;
            List<Item> items = m.Items;

            for (int i = 0; i < items.Count; ++i)
            {
                ILuckItem li = items[i] as ILuckItem;

                if (li != null)
                    luck += li.LuckBonus;
            }

            return Math.Max(0, Math.Min(MaxLuck, luck));
        }

        // Luck of the player who gets the loot: top damager with looting rights.
        public static int GetKillerLuck(Mobile dead)
        {
            if (!Enabled || dead == null)
                return 0;

            List<DamageStore> list = BaseCreature.GetLootingRights(dead.DamageEntries, dead.HitsMax);
            DamageStore highest = null;

            for (int i = 0; i < list.Count; ++i)
            {
                DamageStore ds = list[i];

                if (ds.m_HasRight && (highest == null || ds.m_Damage > highest.m_Damage))
                    highest = ds;
            }

            if (highest == null)
                return 0;

            Mobile m = highest.m_Mobile;

            if (m is BaseCreature)
            {
                BaseCreature bc = (BaseCreature)m;

                if (bc.Controlled && bc.ControlMaster != null)
                    m = bc.ControlMaster;
                else if (bc.Summoned && bc.SummonMaster != null)
                    m = bc.SummonMaster;
            }

            return GetLuck(m);
        }

        // True with a luck% chance.
        public static bool Proc(int luck)
        {
            return luck > 0 && luck > Utility.Random(100);
        }

        // Rare-drop chance raised by luck%: chance * (1 + luck/100).
        public static double Boost(double chance, int luck)
        {
            if (luck <= 0)
                return chance;

            return chance * (1.0 + luck / 100.0);
        }

        // ---------------- on monster death ----------------
        // Called from BaseCreature.OnBeforeDeath after the loot is generated.
        public static void OnLootGenerated(BaseCreature bc)
        {
            if (!Enabled || bc == null || bc.Summoned || bc.Controlled)
                return;

            Container pack = bc.Backpack;

            if (pack == null)
                return;

            int luck = GetKillerLuck(bc);

            // Gold
            if (Proc(luck))
            {
                List<Gold> golds = pack.FindItemsByType<Gold>(false);

                for (int i = 0; i < golds.Count; ++i)
                {
                    Gold g = golds[i];
                    int extra = g.Amount * Utility.RandomMinMax(GoldBonusMinPct, GoldBonusMaxPct) / 100;

                    if (extra > 0)
                        g.Amount = Math.Min(60000, g.Amount + extra);
                }
            }

            // Luck clothing
            if (bc.Fame >= DropMinFame)
            {
                double chance = bc.Fame >= DropHighFame ? DropChanceHigh : DropChance;

                if (Utility.RandomDouble() < chance)
                    pack.DropItem(LuckClothing.CreateRandom());
            }
        }

        // ---------------- display ----------------
        // Luck shows on the status window (PlayerMobile.Luck), so refresh it
        // when a luck piece is put on or taken off.
        public static void OnLuckChanged(object parent)
        {
            Mobile m = parent as Mobile;

            if (m != null)
                m.Delta(MobileDelta.Stat);
        }

        // "LuckFancyShirt" -> "luck fancy shirt"
        public static string DefaultName(Item item)
        {
            string type = item.GetType().Name;

            if (type.StartsWith("Luck"))
                type = type.Substring(4);

            System.Text.StringBuilder sb = new System.Text.StringBuilder("luck");

            for (int i = 0; i < type.Length; ++i)
            {
                if (Char.IsUpper(type[i]))
                    sb.Append(' ');

                sb.Append(Char.ToLower(type[i]));
            }

            return sb.ToString();
        }
    }
}
