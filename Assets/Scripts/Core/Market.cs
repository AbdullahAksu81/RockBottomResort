using RockBottom.Player;
using RockBottom.World;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Buck's Market (GDD 3.24): guests sell samples at the reception. One shared market per day: every unit of the same item sold
    /// lowers its price, and Buck lists one item as "in demand" each morning. State lives in CaveProgress (replicated).
    /// </summary>
    public static class Market
    {
        static int BasePrice(ItemType t) => t == ItemType.Moss ? GameRules.MossPrice : GameRules.CrystalPrice;
        public static string ItemName(ItemType t) => t == ItemType.Moss ? "moss sample" : "crystal";

        static int Sold(ItemType t)
        {
            var p = CaveProgress.Instance;
            if (p == null) return 0;
            return t == ItemType.Moss ? p.MossSold.Value : p.CrystalSold.Value;
        }

        public static bool InDemand(ItemType t) { var p = CaveProgress.Instance; return p != null && p.Demand.Value == (byte)t; }
        public static string DemandTag(ItemType t) => InDemand(t) ? " (in demand!)" : "";

        static int PriceAfter(ItemType t, int sold)
        {
            var b = Balance.P;
            float f = Mathf.Max(1f - b.marketMaxDrop, 1f - b.marketDropPerSale * sold);
            if (InDemand(t)) f *= 1f + b.marketDemandBonus;
            return Mathf.Max(1, Mathf.RoundToInt(BasePrice(t) * f));
        }

        public static int Price(ItemType t) => PriceAfter(t, Sold(t));

        /// <summary>What a stack of samples would fetch if sold one after the other at today's falling price.</summary>
        public static int Worth(ItemType t, int count)
        {
            int sum = 0, sold = Sold(t);
            for (int i = 0; i < count; i++) sum += PriceAfter(t, sold + i);
            return sum;
        }

        public static int Worth(PlayerInventory inv) => inv == null ? 0 : Worth(ItemType.Moss, inv.Moss.Value) + Worth(ItemType.Crystal, inv.Crystal.Value);

        /// <summary>Host: sell one unit; money goes to the guest and the price drops for everyone.</summary>
        public static bool ServerSell(PlayerInventory inv, PlayerLedger led, ItemType t, out int price)
        {
            price = 0;
            var p = CaveProgress.Instance;
            if (p == null || inv == null || led == null || !p.IsServer) return false;
            price = Price(t);
            if (!inv.ServerTryTake(t, 1)) return false;
            led.Money.Value += price;
            if (t == ItemType.Moss) p.MossSold.Value++; else p.CrystalSold.Value++;
            return true;
        }

        /// <summary>Tonight's rent for the level being played (morning: the floor the lever points at).</summary>
        public static int RentTonight()
        {
            var p = CaveProgress.Instance; var c = DayClock.Instance;
            if (p == null || c == null) return 0;
            int level = (c.DayOver.Value || c.Started.Value) ? p.Level : p.LevelFor(p.SelectedFloor.Value);
            return GameRules.Rent(level, c.Day.Value);
        }
    }
}
