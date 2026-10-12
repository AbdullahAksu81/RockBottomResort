using RockBottom.Core;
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
        public Supplement supplement;   // spa bottle (instead of a minibar item)

        public static int StartCredit => Balance.P.startCredit;

        /// <summary>Prompt for the local player; starts with "[E]" when the action is possible.</summary>
        public string PromptFor(PlayerLedger led, PlayerHotbar hotbar, PlayerSupplement sup)
        {
            if (led == null) return "";
            if (supplement != Supplement.None)
            {
                if (sup == null || sup.Profile == null) return "";
                string h = $"{PlayerSupplement.Name(supplement)} - ${sup.Profile.Price(supplement)} ({sup.Describe(supplement)})";
                if (sup.Current != Supplement.None) return h + " - you already took today's supplement";
                if (led.Money.Value < sup.Profile.Price(supplement)) return h + " - not enough money";
                return "[E] Drink " + h;
            }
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
