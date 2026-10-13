using RockBottom.Core;
using RockBottom.Player;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>The front-desk button (GDD 3.24): in the evening a guest settles the rent here and the room door unlocks.</summary>
    public class PayRentInteractable : MonoBehaviour
    {
        public string PromptFor(PlayerLedger led)
        {
            if (led == null) return "";
            if (CabinController.Current != CabinController.DayPhase.Evening) return "Front desk: rent is settled in the evening.";
            if (led.RoomOpen.Value) return "Front desk: your room is already unlocked.";
            int rent = Market.RentTonight();
            if (led.Money.Value >= rent) return $"[E] Pay tonight's rent (${rent}) and unlock your room";
            return $"[E] \"Insufficient funds\" - unlock your room anyway, without a bed (rent ${rent}, you have ${led.Money.Value})";
        }
    }
}
