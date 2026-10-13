using System;
using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>A hand-designed (fixed) cave floor, baked in the editor by CaveBaker: one organic shell mesh plus gameplay data.</summary>
    public class CaveLayout : ScriptableObject
    {
        /// <summary>Submeshes: 0 floor, 1 wall, 2 ceiling, 3 pillars (older bakes have only 0-2).</summary>
        public Mesh shell;

        [Serializable] public struct RoomInfo { public string name; public Vector3 center; }
        /// <summary>kind: 0 floor, 1 wall, 2 ceiling. normal points into the cave air.</summary>
        [Serializable] public struct DecorPoint { public Vector3 pos; public Vector3 normal; public byte kind; }
        [Serializable] public struct WaterInfo { public Vector3 center; public Vector2 size; }

        /// <summary>Index 0 is the lobby (elevator cabin) room.</summary>
        public List<RoomInfo> rooms = new List<RoomInfo>();
        public List<WaterInfo> water = new List<WaterInfo>();
        /// <summary>Walkable floor points where items, parts and spiders may be placed.</summary>
        public List<Vector3> samplePoints = new List<Vector3>();
        /// <summary>Marked candidate spots for the floor's mechanical parts (GDD 3.24): a few per room; the day's seed picks which are used.</summary>
        public List<Vector3> partPoints = new List<Vector3>();
        /// <summary>Spots of the secret-room stashes (money and materials), refilled each day by the SampleSpawner.</summary>
        public List<Vector3> stashPoints = new List<Vector3>();
        /// <summary>Climbing ropes (bottom and top point), spawned by the CaveGenerator as RopeZone.</summary>
        [Serializable] public struct RopeInfo { public Vector3 bottom, top; }
        public List<RopeInfo> ropes = new List<RopeInfo>();
        /// <summary>
        /// Water bodies you can wade in (GDD floor 3): centre.y is the surface height, size the x/z extent. How deep it is at a spot follows
        /// from the terrain under it (surface minus feet). <c>exit</c> is where a swimmer who ended up in deep water is carried (top of the shore ramp).
        /// </summary>
        [Serializable] public struct WadeInfo
        {
            public Vector3 center; public Vector2 size; public Vector3 exit; public bool hasExit;
            /// <summary>Visible water footprint baked from the cave field: nx*nz cells of <c>cell</c> metres starting at the rectangle's min corner (1 = open water, 0 = rock or too shallow). Empty = fill the whole rectangle.</summary>
            public int nx, nz; public float cell; public byte[] mask;
        }
        public List<WadeInfo> wading = new List<WadeInfo>();
        /// <summary>Wooden bridge areas that creak under a walker (x/z box, centre and half extents).</summary>
        [Serializable] public struct BridgeInfo { public Vector3 center; public Vector3 half; }
        public List<BridgeInfo> bridges = new List<BridgeInfo>();
        /// <summary>Shallow-water spots where Welcome Crabs live; the first list is the stone fords (a crab always waits there).</summary>
        public List<Vector3> crabFordPoints = new List<Vector3>();
        public List<Vector3> crabPoints = new List<Vector3>();
        /// <summary>Weak plank bridges (floor 4): a runtime deck between two rim points (top surface); running or carrying a heavy part breaks it.</summary>
        [Serializable] public struct CollapseInfo { public Vector3 a, b; public float halfWidth; }
        public List<CollapseInfo> collapses = new List<CollapseInfo>();
        /// <summary>Pitch-dark volumes (floor 4): weaker lamp and faster battery drain inside.</summary>
        [Serializable] public struct DarkInfo { public Vector3 center; public Vector3 size; }
        public List<DarkInfo> darkZones = new List<DarkInfo>();
        /// <summary>Where the sleeping nest spiders lie (floor 4).</summary>
        public List<Vector3> nestPoints = new List<Vector3>();
        /// <summary>Lost suitcases with a little money (floor 4 Old Camp), refilled each day.</summary>
        public List<Vector3> suitcasePoints = new List<Vector3>();
        /// <summary>Visual-only placement points for rocks, stalagmites, plants (see CaveGenerator.decor* prefab lists).</summary>
        public List<DecorPoint> decor = new List<DecorPoint>();
    }
}
