using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>One landed melee swing, as the host sees it. Whatever the weapon (pickaxe, shovel, stick...), monsters only see this.</summary>
    public readonly struct MeleeHit
    {
        public readonly ulong Attacker;      // client id of the swinger
        public readonly Vector3 From;        // where the swinger stood
        public readonly int Damage;          // hit points taken off
        public readonly string WeaponId;     // e.g. "pickaxe"; lets a monster react to the kind of weapon if it wants to

        public MeleeHit(ulong attacker, Vector3 from, int damage, string weaponId)
        { Attacker = attacker; From = from; Damage = Mathf.Max(1, damage); WeaponId = weaponId; }
    }

    /// <summary>
    /// Anything a melee swing can hit that is not one of the older hard-wired monsters (Spider, Bellboy, Crab).
    /// Host side only: <see cref="ServerMeleeHit"/> runs after the server accepted the swing (reach, cooldown, energy already checked).
    /// </summary>
    public interface IMeleeTarget
    {
        /// <summary>False while the monster ignores hits (dead, hidden underground, already breaking...).</summary>
        bool CanBeHit { get; }

        /// <summary>Camera-kick strength on the swinger's screen when the swing lands (1 = normal, spider uses 1.3).</summary>
        float HitFeedbackPower { get; }

        /// <summary>The swing landed: take hit.Damage hit points off.</summary>
        void ServerMeleeHit(in MeleeHit hit);
    }
}
