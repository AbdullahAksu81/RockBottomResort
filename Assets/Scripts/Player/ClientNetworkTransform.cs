using Unity.Netcode.Components;

namespace RockBottom.Player
{
    /// <summary>
    /// Owner-authoritative transform sync: the owning client moves its own player,
    /// the host and other clients receive the result (GDD: movement is owner-authoritative).
    /// </summary>
    public class ClientNetworkTransform : NetworkTransform
    {
        protected override bool OnIsServerAuthoritative() => false;
    }
}
