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
        /// <summary>Visual-only placement points for rocks, stalagmites, plants (see CaveGenerator.decor* prefab lists).</summary>
        public List<DecorPoint> decor = new List<DecorPoint>();
    }
}
