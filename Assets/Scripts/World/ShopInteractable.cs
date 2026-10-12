using RockBottom.Player;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Tag on a hotel collider the player can look at and press [E] on: either a minibar item (buy it onto the hotbar)
    /// or the reception desk (claim the one-time complimentary resort credit).
    /// </summary>
    public class ShopInteractable : MonoBehaviour
    {
        public bool credit;
        public GearKind kind;

        public const int StartCredit = 20;

        /// <summary>Prompt for the local player; starts with "[E]" when the action is possible.</summary>
        public string PromptFor(PlayerLedger led, PlayerHotbar hotbar)
        {
            if (led == null) return "";
            if (credit)
                return led.CreditClaimed.Value ? "Reception: your complimentary credit was already claimed"
                                               : $"[E] Claim your complimentary resort credit (${StartCredit}, once)";
            int price = Gear.Price(kind);
            string head = $"{Gear.Name(kind)} - ${price} ({Gear.Blurb(kind)})";
            if (led.Money.Value < price) return head + " - not enough money";
            if (hotbar == null || !hotbar.CanFit(kind)) return head + " - hotbar full";
            return $"[E] Buy {head}";
        }
    }
}
