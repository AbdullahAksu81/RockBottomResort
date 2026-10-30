using RockBottom.Player;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>Reception sell spot for lost items (GDD 3.28): carry one here and press [E] to sell it for its (worn) value.</summary>
    public class SellItemInteractable : MonoBehaviour
    {
        /// <summary>Prompt for the local player; starts with "[E]" when the carried lost item can be sold.</summary>
        public string PromptFor(ulong clientId, PlayerLedger led)
        {
            var held = PartItem.HeldPartOf(clientId);
            bool item = held != null && held.IsCollectible;
            int pending = led != null ? led.LostEarnings.Value : 0, count = led != null ? led.LostItemsCount.Value : 0;
            if (pending <= 0 && !item) return "Reception pays for lost items - put them in the basket by the cave elevator";
            string s = "[E] ";
            if (pending > 0) s += $"Collect ${pending} for {count} lost item{(count == 1 ? "" : "s")}";
            if (item) s += (pending > 0 ? " and sell " : "Sell ") + $"{held.DisplayName} (${held.SellPrice})";
            return s;
        }
    }
}
