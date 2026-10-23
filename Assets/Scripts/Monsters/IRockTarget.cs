using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>A monster a thrown rock can hit (host side). Called from Throwable on impact.</summary>
    public interface IRockTarget
    {
        void ServerRockHit(Vector3 fromPosition);
    }
}
