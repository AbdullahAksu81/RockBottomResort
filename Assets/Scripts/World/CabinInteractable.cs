using UnityEngine;

namespace RockBottom.World
{
    public enum CabinPart { Lever = 0, Button = 1, Bed = 2 }

    /// <summary>Tag on a collider the player can look at and press [E] on (elevator lever, elevator button, bed).</summary>
    public class CabinInteractable : MonoBehaviour
    {
        public CabinPart part;
        public bool inHotel = true;
        /// <summary>Bed only: which guest room (0-3) this bed belongs to.</summary>
        public int room;
    }
}
