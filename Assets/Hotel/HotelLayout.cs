using UnityEngine;

namespace RockBottom.World
{
    /// <summary>Tools/export_hotel.py tarafindan uretilir; elle degistirmeyin.</summary>
    public static class HotelLayout
    {
        public static readonly Vector3 RootPosition = new Vector3(559.000f, 0.000f, -7.300f);
        public const float RootYaw = -90f;
        public static readonly Vector3[] Doors = { new Vector3(601.750f, 1.000f, -49.400f),
            new Vector3(598.250f, 1.000f, -49.500f),
            new Vector3(601.750f, 1.000f, -54.200f),
            new Vector3(598.250f, 1.000f, -54.300f),
            new Vector3(601.750f, 1.000f, -59.000f),
            new Vector3(598.250f, 1.000f, -59.100f) };
        public static readonly Vector3[] Beds = { new Vector3(604.230f, 0.000f, -50.700f),
            new Vector3(595.770f, 0.000f, -48.200f),
            new Vector3(604.230f, 0.000f, -55.500f),
            new Vector3(595.770f, 0.000f, -53.000f),
            new Vector3(604.230f, 0.000f, -60.300f),
            new Vector3(595.770f, 0.000f, -57.800f) };
        public static readonly Vector3 CabinRootOffset = new Vector3(-41.000f, 0.000f, -12.800f);      // model kökü - kabin merkezi (Cabin.cs, otel ve mağara)
        public static readonly Vector3 Hub = new Vector3(600.000f, 0.000f, -11.300f);
        public static readonly Vector3 Pool = new Vector3(589.000f, 0.000f, -38.900f);
        public static readonly Vector3 Reception = new Vector3(608.130f, 1.080f, -12.800f);     // masa ust yuzu, lobiye bakan on kenar ortasi
        public static readonly Vector3 Board = new Vector3(596.100f, 1.850f, 2.650f);         // kara tahta merkezi (canli pano yazisi)
        /// <summary>Blender metre koordinatini oyun koordinatina cevirir.</summary>
        public static Vector3 FromBlender(float bx, float by, float bz)
        {
            // Unity FBX: (-x, z, -y); kabin merkezine gore yaw -90
            float dx = -bx - 12.8f, dz = -by + 41f;
            return new Vector3(600f + (-dz), bz, 5.5f + dx);
        }
    }
}
