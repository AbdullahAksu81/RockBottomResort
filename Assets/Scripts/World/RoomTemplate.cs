using System;
using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Standard doorway ("socket") profile shared by every room template, so any two rooms can be joined (GDD 6.1 / modular caves).
    /// The cross-section is the Tunnel shape of the CaveBaker: horizontal half width 2.2, vertical half height 3.5, centre lifted by
    /// 0.45 * half height above the floor, cut flat at floor level.
    /// </summary>
    public static class RoomSocket
    {
        public const float HalfWidth = 2.2f;
        public const float HalfHeight = 3.5f;
        public const float Lift = HalfHeight * 0.45f;
        /// <summary>Meshes are baked this far past the socket plane so two joined rooms overlap and leave no gap (the collar hides the join).</summary>
        public const float Overlap = 1f;
        /// <summary>Rooms are placed on this lattice (metres) and turned in 90 degree steps so cell vertices of neighbours coincide.</summary>
        public const float Lattice = 0.5f;
        /// <summary>Wall noise fades to nothing this close to a socket (full strength from FadeEnd on), so the profile stays standard.</summary>
        public const float NoiseFadeStart = 3f, NoiseFadeEnd = 8f;
    }

    /// <summary>
    /// A reusable cave room baked by RoomTemplateBaker: its own organic shell mesh plus sockets (where other rooms attach) and gameplay data.
    /// Local space: the template box is boundsMin..boundsMax; each socket sits on a face of that box.
    /// </summary>
    public class RoomTemplate : ScriptableObject
    {
        [Serializable]
        public struct Socket
        {
            /// <summary>Floor point of the doorway, on a face of the box.</summary>
            public Vector3 pos;
            /// <summary>Horizontal unit vector pointing out of the room.</summary>
            public Vector3 dir;
        }

        /// <summary>Submeshes: 0 floor, 1 wall, 2 ceiling, 3 pillars (same as CaveLayout).</summary>
        public Mesh shell;
        public Vector3 boundsMin, boundsMax;
        public List<Socket> sockets = new List<Socket>();
        /// <summary>What the generator may use this room for: main, branch, dead-end, start, goal, water, dark, parts ...</summary>
        public List<string> tags = new List<string>();
        public List<Vector3> samplePoints = new List<Vector3>();
        public List<Vector3> partPoints = new List<Vector3>();
        public List<CaveLayout.DecorPoint> decor = new List<CaveLayout.DecorPoint>();
        /// <summary>Water bodies in local space (centre.y = surface height).</summary>
        public List<CaveLayout.WaterInfo> water = new List<CaveLayout.WaterInfo>();
        /// <summary>Gameplay markers in local space: cabin (start room), stash (secret room), nest ...</summary>
        public List<Marker> markers = new List<Marker>();
        [Serializable] public struct Marker { public string kind; public Vector3 pos; }
        public Vector3 Size => boundsMax - boundsMin;
    }
}
