using System;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>Mechanical part kinds (GDD 3.24). Parts have no money value; they only open the next floor.</summary>
    public enum PartKind : byte { Circuit = 0, EnergyCrystal = 1, Shaft = 2, ShaftSegment = 3, Cable = 4 }

    /// <summary>
    /// Counts per part group. A shaft is counted in half-units (a whole shaft = 2, a solo-play shaft segment = 1),
    /// so a team shaft and two solo segments are worth the same.
    /// </summary>
    public struct PartTally : INetworkSerializable, IEquatable<PartTally>
    {
        public int circuit, crystal, shaft, cable;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref circuit);
            serializer.SerializeValue(ref crystal);
            serializer.SerializeValue(ref shaft);
            serializer.SerializeValue(ref cable);
        }

        public bool Equals(PartTally o) => circuit == o.circuit && crystal == o.crystal && shaft == o.shaft && cable == o.cable;
        public override bool Equals(object obj) => obj is PartTally o && Equals(o);
        public override int GetHashCode() => circuit * 31 + crystal * 131 + shaft * 1031 + cable * 10007;

        public bool Covers(PartTally need) => circuit >= need.circuit && crystal >= need.crystal && shaft >= need.shaft && cable >= need.cable;
    }

    /// <summary>The fixed mechanical-part list of a floor (GDD 3.24). Counts are fixed; only the spots are random.</summary>
    public static class FloorParts
    {
        /// <summary>List of a floor. Cave 1 floor 1 = 1 circuit, 2 energy crystals, 1 shaft, 3 cable bundles; deeper levels ask for more.</summary>
        public static PartTally Need(int cave, int floor)
        {
            int level = Mathf.Max(0, (floor - 1) + (cave - 1));
            var p = Balance.P;
            return new PartTally
            {
                circuit = p.partsCircuit + level / 3,
                crystal = p.partsCrystal + level / 2,
                shaft = 2 * (p.partsShaft + level / 4),
                cable = p.partsCable + level / 2,
            };
        }

        public static string Name(PartKind k)
        {
            switch (k)
            {
                case PartKind.Circuit: return "Electronic circuit";
                case PartKind.EnergyCrystal: return "Energy crystal";
                case PartKind.Shaft: return "Drive shaft";
                case PartKind.ShaftSegment: return "Shaft segment";
                default: return "Cable bundle";
            }
        }

        static string Whole(int halfUnits) => halfUnits % 2 == 0 ? (halfUnits / 2).ToString() : (halfUnits / 2f).ToString("0.0");

        /// <summary>"1/2" style progress of the group a kind belongs to.</summary>
        public static string Progress(PartKind k, PartTally have, PartTally need)
        {
            switch (k)
            {
                case PartKind.Circuit: return $"{have.circuit}/{need.circuit}";
                case PartKind.EnergyCrystal: return $"{have.crystal}/{need.crystal}";
                case PartKind.Cable: return $"{have.cable}/{need.cable}";
                default: return $"{Whole(have.shaft)}/{Whole(need.shaft)}";
            }
        }

        public static string Line(PartTally need, PartTally have, string sep = "   ") =>
            $"Circuit {have.circuit}/{need.circuit}{sep}Energy crystal {have.crystal}/{need.crystal}{sep}Shaft {Whole(have.shaft)}/{Whole(need.shaft)}{sep}Cable {have.cable}/{need.cable}";

        public static string Lines(PartTally need, PartTally have) => Line(need, have, "\n");
    }
}
