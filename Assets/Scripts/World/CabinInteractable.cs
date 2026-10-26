using UnityEngine;

namespace RockBottom.World
{
    public enum CabinPart { Lever = 0, Button = 1, Bed = 2, Door = 3, FloorButton = 4, LobbyButton = 5, AlarmButton = 6 }

    /// <summary>Tag on a collider the player can look at and press [E] on (elevator lever, elevator button, bed, guest room door).</summary>
    public class CabinInteractable : MonoBehaviour
    {
        public CabinPart part;
        public bool inHotel = true;
        /// <summary>Bed and Door: which guest room (0-5) this belongs to. FloorButton: the floor number (1..5; -1 = 1).</summary>
        public int room;
    }
}
