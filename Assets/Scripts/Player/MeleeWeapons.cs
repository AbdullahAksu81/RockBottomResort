using RockBottom.Core;

namespace RockBottom.Player
{
    /// <summary>Numbers that make a melee weapon what it is. PlayerPickaxe swings whatever definition it is given; new weapons are new entries here.</summary>
    public sealed class MeleeWeaponDef
    {
        public string Id;
        public int Damage;
        public float Reach, Cooldown, Noise;
    }

    public static class MeleeWeapons
    {
        /// <summary>The pickaxe, read live from the balance profile so tuning in the inspector still works.</summary>
        public static MeleeWeaponDef Pickaxe => new MeleeWeaponDef
        {
            Id = "pickaxe", Damage = Balance.P.pickaxeDamage,
            Reach = Balance.P.pickaxeReach, Cooldown = Balance.P.pickaxeCooldown, Noise = Balance.P.pickaxeNoise,
        };
        // Shovel, stick and the rest get added here (or loaded from a table) when their models arrive.
    }
}
