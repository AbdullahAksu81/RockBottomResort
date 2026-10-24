using RockBottom.Core;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>Numbers that make a melee weapon what it is. PlayerPickaxe swings whatever definition it is given; new weapons are new entries in <see cref="MeleeWeapons.Of"/>.</summary>
    public sealed class MeleeWeaponDef
    {
        public string Id;
        /// <summary>Hit points per landed swing. Fractions average out (the host carries the remainder), so 0.5 = one point every second hit.</summary>
        public float Damage;
        public float Reach, Cooldown, Noise;
        /// <summary>Can break crystal clusters.</summary>
        public bool Mines;
        /// <summary>Swing animation: wind-up and strike angle in degrees, and how far the tool lunges forward (1 = pickaxe).</summary>
        public float WindupAngle = -70f, StrikeAngle = 125f, Lunge = 1f;
        /// <summary>Heavy swing: hold the click to wind up (at least ChargeMin seconds), release to strike. Light weapons strike on the click.</summary>
        public bool Charged;
        public float ChargeMin = 0.35f;
        /// <summary>The left hand holds the tool too.</summary>
        public bool TwoHanded;
        /// <summary>Where the right hand (the tool's pivot) sits in camera space when two hands hold it; near the middle so the left arm reaches.</summary>
        public Vector3 TwoHandBase = new Vector3(0.10f, -0.09f, 0.42f);
        /// <summary>Thickness of the swing hit volume in metres (a fat sphere along the view, not a thin ray).</summary>
        public float HitRadius = 0.4f;
        /// <summary>Camera kick strength when the swing lands (1 = pickaxe).</summary>
        public float Kick = 1f;
    }

    /// <summary>Where a weapon model sits in the hand. Measured from the model files (principal axis), see MeleeWeapons.Spec.</summary>
    public sealed class HeldWeaponSpec
    {
        public string Resource;                 // Resources path of the model prefab
        public Vector3 Centroid, Axis, Thin;    // model space: vertex centroid, long axis, thin axis (blade normal)
        public float HandleAt;                  // handle end, as a distance from the centroid along Axis
        public float TipSign;                   // +1 if the business end lies toward +Axis, -1 if toward -Axis
        public float Length;                    // model length along Axis
        public float HeldLength;                // length in the player's hand (metres)
        public float GripFrac;                  // where the right hand holds, as a share of Length measured from the handle end
        public float LeftReach;                 // two-handed: the left hand holds this many metres further down the shaft, towards the handle end (0 = one-handed)
    }

    public static class MeleeWeapons
    {
        /// <summary>Fists (empty hand) and every weapon that swings with the left click.</summary>
        public static bool IsMelee(GearKind k)
        {
            switch (k)
            {
                case GearKind.None: case GearKind.Pickaxe: case GearKind.Bat:
                case GearKind.Shovel: case GearKind.Mop: case GearKind.Vacuum: return true;
                default: return false;
            }
        }

        /// <summary>Weapon in hand for a hotbar item (None = bare fists). Pickaxe numbers come live from the balance profile; the others are multiples of it.</summary>
        public static MeleeWeaponDef Of(GearKind k)
        {
            var b = Balance.P;
            float dmg = b.pickaxeDamage, reach = b.pickaxeReach, cd = b.pickaxeCooldown, noise = b.pickaxeNoise;
            switch (k)
            {
                case GearKind.Pickaxe: return new MeleeWeaponDef { Id = "pickaxe", Damage = dmg, Reach = reach, Cooldown = cd, Noise = noise, Mines = true,
                    WindupAngle = -70f, StrikeAngle = 125f, Lunge = 1.0f, Charged = false, TwoHanded = false, HitRadius = 0.4f, Kick = 1.0f };   // one hand: its look is hand-tuned at the right of the view
                case GearKind.Bat: return new MeleeWeaponDef { Id = "bat", Damage = dmg * 1.4f, Reach = reach * 0.9f, Cooldown = cd, Noise = noise * 1.4f, Mines = false,
                    WindupAngle = -70f, StrikeAngle = 125f, Lunge = 1.0f, Charged = true, TwoHanded = false, HitRadius = 0.6f, Kick = 1.8f };
                case GearKind.Shovel: return new MeleeWeaponDef { Id = "shovel", Damage = dmg * 1.2f, Reach = reach * 1.1f, Cooldown = cd * 1.5f, Noise = noise, Mines = true,
                    WindupAngle = -75f, StrikeAngle = 125f, Lunge = 1.1f, Charged = true, TwoHanded = false, HitRadius = 0.7f, Kick = 1.8f };
                case GearKind.Mop: return new MeleeWeaponDef { Id = "mop", Damage = dmg * 0.5f, Reach = reach * 1.4f, Cooldown = cd * 0.8f, Noise = noise * 0.25f, Mines = false,
                    WindupAngle = -55f, StrikeAngle = 110f, Lunge = 1.0f, Charged = false, TwoHanded = false, HitRadius = 0.5f, Kick = 0.5f };
                case GearKind.Vacuum: return new MeleeWeaponDef { Id = "vacuum", Damage = dmg * 0.6f, Reach = reach * 1.2f, Cooldown = cd, Noise = noise * 2.0f, Mines = false,
                    WindupAngle = -60f, StrikeAngle = 115f, Lunge = 1.0f, Charged = false, TwoHanded = false, HitRadius = 0.35f, Kick = 0.6f };
                default: return new MeleeWeaponDef { Id = "fist", Damage = dmg * 0.3f, Reach = reach * 0.45f, Cooldown = cd * 0.8f, Noise = noise * 0.15f, Mines = false,
                    WindupAngle = -12f, StrikeAngle = 28f, Lunge = 1.7f, Charged = false, TwoHanded = false, HitRadius = 0.3f, Kick = 0.5f };
            }
        }

        /// <summary>Hand placement for the held models of the new weapons (null for the pickaxe, which keeps its hand-tuned pose, and for fists).</summary>
        public static HeldWeaponSpec Spec(GearKind k)
        {
            switch (k)
            {
                case GearKind.Bat: return new HeldWeaponSpec { Resource = "HeldModels/BatHeld",
                    Centroid = new Vector3(0.103f, 0.190f, 0.265f), Axis = new Vector3(0.300f, -0.578f, 0.759f), Thin = new Vector3(-0.943f, -0.302f, 0.142f),
                    HandleAt = 0.281f, TipSign = -1f, Length = 1.263f, HeldLength = 0.80f, GripFrac = 0.14f, LeftReach = 0.07f };
                case GearKind.Shovel: return new HeldWeaponSpec { Resource = "HeldModels/ShovelHeld",
                    Centroid = new Vector3(0.267f, 0.206f, 0.187f), Axis = new Vector3(0.701f, -0.525f, 0.483f), Thin = new Vector3(0.317f, -0.377f, -0.870f),
                    HandleAt = -1.012f, TipSign = 1f, Length = 1.331f, HeldLength = 1.00f, GripFrac = 0.22f, LeftReach = 0.09f };
                case GearKind.Mop: return new HeldWeaponSpec { Resource = "HeldModels/MopHeld",
                    Centroid = new Vector3(-0.006f, 0.277f, 0.000f), Axis = new Vector3(0.013f, 1.000f, 0.000f), Thin = new Vector3(1.000f, -0.013f, -0.006f),
                    HandleAt = 0.722f, TipSign = -1f, Length = 1.000f, HeldLength = 1.00f, GripFrac = 0.25f, LeftReach = 0.09f };
                case GearKind.Vacuum: return new HeldWeaponSpec { Resource = "HeldModels/VacuumHeld",
                    Centroid = new Vector3(0.144f, 0.290f, 0.192f), Axis = new Vector3(-0.337f, 0.833f, -0.438f), Thin = new Vector3(-0.707f, -0.532f, -0.466f),
                    HandleAt = 0.678f, TipSign = -1f, Length = 1.083f, HeldLength = 0.70f, GripFrac = 0.22f, LeftReach = 0f };
                default: return null;
            }
        }
    }
}
