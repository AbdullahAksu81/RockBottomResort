using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Anything a pickaxe swing can hit that is not one of the older hard-wired monsters (Spider, Bellboy, Crab).
    /// Host side only: <see cref="ServerPickaxeHit"/> runs after the server accepted the swing (reach, cooldown, energy already checked).
    /// </summary>
    public interface IPickaxeTarget
    {
        /// <summary>False while the monster ignores hits (dead, hidden underground, already breaking...).</summary>
        bool CanBePickaxed { get; }

        /// <summary>Camera-kick strength on the swinger's screen when the swing lands (1 = normal, spider uses 1.3).</summary>
        float HitFeedbackPower { get; }

        /// <summary>The swing landed. attackerClientId is the player who swung; fromPosition is where they stood.</summary>
        void ServerPickaxeHit(ulong attackerClientId, Vector3 fromPosition);
    }
}
