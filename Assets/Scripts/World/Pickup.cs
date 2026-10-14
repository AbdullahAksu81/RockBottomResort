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

        public override void OnNetworkSpawn()
        {
            // A single crystal shard (4 shapes, picked by id); moss keeps its primitive.
            if (type == ItemType.Crystal) ModelVisual.Attach(transform, "NatureModels/CrystalShard_" + (int)(NetworkObjectId % 4));
        }
    }
}
