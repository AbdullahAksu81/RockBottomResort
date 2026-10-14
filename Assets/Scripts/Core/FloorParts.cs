using System;
using System.Text;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Mechanical part kinds (GDD 3.24). Parts have no money value; they only open the next floor.
    /// Cave 1 (old elevator machinery) uses ids 0-13; ids 14-19 are modelled for later caves (not on any floor list yet). Ids never change (saves use them); new caves append.
    /// Id 3 was the solo-play shaft segment, now a "half" flag on the part item.
    /// </summary>
    public enum PartKind : byte
    {
        Circuit = 0, EnergyCrystal = 1, Shaft = 2, Cable = 4,
        Fuse = 5, Gear = 6, Relay = 7, MotorCoil = 8, BrakePad = 9,
        CableDrum = 10, ControlPanel = 11, GuideRail = 12, Counterweight = 13,
        Battery = 14, GlowTank = 15, Gauge = 16, AlarmLamp = 17, ButtonBox = 18, Flange = 19,
    }

    public enum PartClass : byte { Small = 0, Medium = 1, Large = 2 }

    /// <summary>Static description of one part kind.</summary>
    public struct PartDef
    {
        public string name;
        public PartClass size;
        public Color color;
        /// <summary>Room-name prefixes where this kind tends to be placed (null = anywhere).</summary>
        public string[] rooms;
        public PartDef(string name, PartClass size, Color color, string[] rooms = null)
        { this.name = name; this.size = size; this.color = color; this.rooms = rooms; }
    }

    /// <summary>
    /// Delivered/needed counts per part kind. Large kinds are counted in half-units (a whole part = 2, a solo-play half = 1),
    /// so one team part and two solo halves are worth the same. The array is copied on write (use Clone before changing).
    /// </summary>
    public struct PartTally : INetworkSerializable, IEquatable<PartTally>
    {
        public byte[] c;

        public int Get(PartKind k) { int i = (int)k; return c != null && i < c.Length ? c[i] : 0; }

        public PartTally Clone()
        {
            var t = new PartTally { c = new byte[FloorParts.MaxKinds] };
            if (c != null) Array.Copy(c, t.c, Math.Min(c.Length, t.c.Length));
            return t;
        }

        public void Set(PartKind k, int v) { if (c == null) c = new byte[FloorParts.MaxKinds]; c[(int)k] = (byte)Mathf.Clamp(v, 0, 255); }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            if (serializer.IsReader && c == null) c = new byte[FloorParts.MaxKinds];
            if (!serializer.IsReader && c == null) c = new byte[FloorParts.MaxKinds];
            for (int i = 0; i < FloorParts.MaxKinds; i++) serializer.SerializeValue(ref c[i]);
        }

        public bool Equals(PartTally o)
        {
            for (int i = 0; i < FloorParts.MaxKinds; i++)
            {
                int a = c != null && i < c.Length ? c[i] : 0, b = o.c != null && i < o.c.Length ? o.c[i] : 0;
                if (a != b) return false;
            }
            return true;
        }
        public override bool Equals(object obj) => obj is PartTally o && Equals(o);
        public override int GetHashCode() { int h = 17; if (c != null) foreach (var b in c) h = h * 31 + b; return h; }

        public bool Covers(PartTally need)
        {
            for (int i = 0; i < FloorParts.MaxKinds; i++)
            {
                int n = need.c != null && i < need.c.Length ? need.c[i] : 0;
                int h = c != null && i < c.Length ? c[i] : 0;
                if (h < n) return false;
            }
            return true;
        }
    }

    /// <summary>The fixed mechanical-part catalog and per-floor lists (GDD 3.24). Counts are fixed; only the spots are random.</summary>
    public static class FloorParts
    {
        public const int MaxKinds = 32;

        static readonly PartDef[] defs = BuildDefs();

        static PartDef[] BuildDefs()
        {
            var d = new PartDef[MaxKinds];
            string[] dark = { "C", "E", "D3", "H" };
            string[] deep = { "D", "E", "F", "B" };
            string[] high = { "H", "F2", "B2", "F" };
            d[(int)PartKind.Circuit] = new PartDef("Electronic circuit", PartClass.Small, new Color(0.2f, 0.7f, 0.35f));
            d[(int)PartKind.EnergyCrystal] = new PartDef("Energy crystal", PartClass.Medium, new Color(0.35f, 0.9f, 1f), dark);
            d[(int)PartKind.Shaft] = new PartDef("Drive shaft", PartClass.Large, new Color(0.35f, 0.4f, 0.6f), deep);
            d[(int)PartKind.Cable] = new PartDef("Cable bundle", PartClass.Small, new Color(0.95f, 0.5f, 0.15f));
            d[(int)PartKind.Fuse] = new PartDef("Fuse", PartClass.Small, new Color(0.95f, 0.9f, 0.3f));
            d[(int)PartKind.Gear] = new PartDef("Gear", PartClass.Small, new Color(0.7f, 0.7f, 0.72f));
            d[(int)PartKind.Relay] = new PartDef("Relay switch", PartClass.Small, new Color(0.8f, 0.3f, 0.35f));
            d[(int)PartKind.MotorCoil] = new PartDef("Motor coil", PartClass.Medium, new Color(0.75f, 0.45f, 0.2f));
            d[(int)PartKind.BrakePad] = new PartDef("Brake pad", PartClass.Medium, new Color(0.3f, 0.3f, 0.33f));
            d[(int)PartKind.CableDrum] = new PartDef("Cable drum", PartClass.Medium, new Color(0.9f, 0.6f, 0.3f));
            d[(int)PartKind.ControlPanel] = new PartDef("Control panel", PartClass.Medium, new Color(0.45f, 0.55f, 0.85f), high);
            d[(int)PartKind.GuideRail] = new PartDef("Guide rail", PartClass.Large, new Color(0.55f, 0.6f, 0.65f), deep);
            d[(int)PartKind.Counterweight] = new PartDef("Counterweight", PartClass.Large, new Color(0.25f, 0.27f, 0.32f), deep);
            // Later caves (Workshop, Engine Hall, Boiler Room ...): modelled, not placed on any floor yet.
            d[(int)PartKind.Battery] = new PartDef("Car battery", PartClass.Medium, new Color(0.3f, 0.35f, 0.6f));
            d[(int)PartKind.GlowTank] = new PartDef("Glow tank", PartClass.Small, new Color(0.3f, 0.9f, 0.85f));
            d[(int)PartKind.Gauge] = new PartDef("Pressure gauge", PartClass.Small, new Color(0.7f, 0.75f, 0.8f));
            d[(int)PartKind.AlarmLamp] = new PartDef("Alarm lamp", PartClass.Small, new Color(0.9f, 0.25f, 0.25f));
            d[(int)PartKind.ButtonBox] = new PartDef("Button box", PartClass.Medium, new Color(0.95f, 0.8f, 0.2f));
            d[(int)PartKind.Flange] = new PartDef("Flange coupling", PartClass.Medium, new Color(0.65f, 0.67f, 0.7f));
            return d;
        }

        public static PartDef Def(PartKind k) => defs[(int)k];
        public static string Name(PartKind k) => defs[(int)k].name ?? k.ToString();
        public static PartClass SizeOf(PartKind k) => defs[(int)k].size;
        /// <summary>Tally units of one whole part: large parts count 2 (two solo halves).</summary>
        public static int UnitsOf(PartKind k) => SizeOf(k) == PartClass.Large ? 2 : 1;

        struct E { public PartKind k; public int n; public E(PartKind k, int n) { this.k = k; this.n = n; } }

        // Cave 1: old elevator machinery. Floor 1 is the original list.
        static readonly E[][] cave1 =
        {
            new[] { new E(PartKind.Circuit, 1), new E(PartKind.EnergyCrystal, 2), new E(PartKind.Shaft, 1), new E(PartKind.Cable, 3) },
            new[] { new E(PartKind.Relay, 2), new E(PartKind.Gear, 3), new E(PartKind.MotorCoil, 1), new E(PartKind.GuideRail, 1) },
            new[] { new E(PartKind.Fuse, 3), new E(PartKind.BrakePad, 2), new E(PartKind.CableDrum, 1), new E(PartKind.EnergyCrystal, 2), new E(PartKind.ControlPanel, 1) },
            new[] { new E(PartKind.MotorCoil, 2), new E(PartKind.Gear, 4), new E(PartKind.Counterweight, 1), new E(PartKind.Circuit, 2), new E(PartKind.Relay, 2) },
            new[] { new E(PartKind.GuideRail, 1), new E(PartKind.Shaft, 1), new E(PartKind.ControlPanel, 2), new E(PartKind.BrakePad, 2), new E(PartKind.Fuse, 3) },
        };

        /// <summary>List of a floor, in tally units. Caves without their own table yet reuse cave 1's lists with one more of everything per cave.</summary>
        public static PartTally Need(int cave, int floor)
        {
            var t = new PartTally { c = new byte[MaxKinds] };
            var list = cave1[Mathf.Clamp(floor, 1, cave1.Length) - 1];
            int extra = Mathf.Max(0, cave - 1);
            foreach (var e in list) t.Set(e.k, (e.n + extra) * UnitsOf(e.k));
            return t;
        }

        /// <summary>
        /// Room-name prefixes where a kind belongs on a hand-designed floor (GDD floor plans). Null = use the kind's general preference.
        /// Floor 2 (Scenic Overlook): gears in the gallery and alcove, relays in the garden and deck, motor coil in the far guest cave, rail at the pit bottom.
        /// </summary>
        public static string[] PreferredRooms(int cave, int floor, PartKind k)
        {
            if (cave == 1 && floor == 2)
            {
                switch (k)
                {
                    case PartKind.Gear: return new[] { "Souvenir", "Photo" };
                    case PartKind.Relay: return new[] { "Crystal Garden", "Observation" };
                    case PartKind.MotorCoil: return new[] { "Guest" };
                    case PartKind.GuideRail: return new[] { "Pit Bottom" };
                }
            }
            if (cave == 1 && floor == 3)
            {
                // Flooded Galleries: crystals glow in the lagoon, fuses (fragile) in the drained wing and the pool, brake pads one per bank.
                switch (k)
                {
                    case PartKind.EnergyCrystal: return new[] { "Crystal Lagoon" };
                    case PartKind.Fuse: return new[] { "Drained Wing", "Lower Pool" };
                    case PartKind.BrakePad: return new[] { "West Gallery", "Stalactite" };
                    case PartKind.CableDrum: return new[] { "Waterfall" };
                    case PartKind.ControlPanel: return new[] { "Pump Chamber" };
                }
            }
            if (cave == 1 && floor == 4)
            {
                // Abandoned Staff Camp: circuits in the bunks, gears in the tool cave and on the mine cart track, relays in the tents,
                // motor coils in the workshop, the counterweight in the spider nest.
                switch (k)
                {
                    case PartKind.Circuit: return new[] { "Bunk Room" };
                    case PartKind.Gear: return new[] { "Tool Cave", "Mine Cart" };
                    case PartKind.Relay: return new[] { "Mess Tent", "Storage" };
                    case PartKind.MotorCoil: return new[] { "Workshop" };
                    case PartKind.Counterweight: return new[] { "Spider Nest" };
                }
            }
            if (cave == 1 && floor == 5)
            {
                // Machine Room: the drive shaft at the bottom, rail in the dark nest, fuses along the pipes, brake pads in the mid galleries, panels at the controls.
                switch (k)
                {
                    case PartKind.Shaft: return new[] { "Shaft Bottom" };
                    case PartKind.GuideRail: return new[] { "Flywheel Cave" };
                    case PartKind.Fuse: return new[] { "Pipe Gallery", "Boiler Room", "Coolant Sump" };
                    case PartKind.BrakePad: return new[] { "Gear Gallery", "Piston Hall" };
                    case PartKind.ControlPanel: return new[] { "Control Gallery", "Drive Room" };
                }
            }
            return defs[(int)k].rooms;
        }

        static string Whole(int units, PartKind k)
        {
            if (UnitsOf(k) == 1) return units.ToString();
            return units % 2 == 0 ? (units / 2).ToString() : (units / 2f).ToString("0.0");
        }

        /// <summary>"1/2" style progress of one kind.</summary>
        public static string Progress(PartKind k, PartTally have, PartTally need) => $"{Whole(have.Get(k), k)}/{Whole(need.Get(k), k)}";

        public static string Line(PartTally need, PartTally have, string sep = "   ")
        {
            var sb = new StringBuilder();
            for (int i = 0; i < MaxKinds; i++)
            {
                var k = (PartKind)i;
                if (need.Get(k) <= 0) continue;
                if (sb.Length > 0) sb.Append(sep);
                sb.Append(Name(k)).Append(' ').Append(Progress(k, have, need));
            }
            return sb.ToString();
        }

        public static string Lines(PartTally need, PartTally have) => Line(need, have, "\n");
    }
}
