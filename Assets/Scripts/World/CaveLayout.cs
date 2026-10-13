using System;
using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>A hand-designed (fixed) cave floor, baked in the editor by CaveBaker: one organic shell mesh plus gameplay data.</summary>
    public class CaveLayout : ScriptableObject
    {
        /// <summary>Three submeshes: 0 floor, 1 wall, 2 ceiling.</summary>
        public Mesh shell;

        [Serializable] public struct RoomInfo { public string name; public Vector3 center; }
        [Serializable] public struct WaterInfo { public Vector3 center; public Vector2 size; }

        /// <summary>Index 0 is the lobby (elevator cabin) room.</summary>
        public List<RoomInfo> rooms = new List<RoomInfo>();
        public List<WaterInfo> water = new List<WaterInfo>();
        /// <summary>Walkable floor points where items, parts and spiders may be placed.</summary>
        public List<Vector3> samplePoints = new List<Vector3>();
    }
}
