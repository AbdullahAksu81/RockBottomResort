using RockBottom.Core;
using RockBottom.Player;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>A sell spot on the reception desk (GDD 3.24): look at it and press [E] to sell one carried sample at Buck's Market.</summary>
    public class SellInteractable : MonoBehaviour
    {
        public ItemType type;

        /// <summary>Prompt for the local player; starts with "[E]" when a sale is possible.</summary>
        public string PromptFor(PlayerInventory inv)
        {
            if (inv == null) return "";
            int have = type == ItemType.Moss ? inv.Moss.Value : inv.Crystal.Value;
            string name = Market.ItemName(type);
            int price = Market.Price(type);
            string tag = Market.DemandTag(type);
            if (have <= 0) return $"Reception buys {name}s at ${price}{tag} - you carry none";
            return $"[E] Sell 1 {name} - ${price}{tag} ({have} carried)";
        }
    }
}
