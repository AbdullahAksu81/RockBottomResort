using Unity.Netcode;
using UnityEngine;

namespace RockBottom.World
{
    public enum ItemType { Moss, Crystal }

    /// <summary>A collectible cave sample. Spawned/despawned by the host.</summary>
    public class Pickup : NetworkBehaviour
    {
        public ItemType type;
        public string DisplayName => type == ItemType.Moss ? "Moss sample" : "Crystal";
    }
}
