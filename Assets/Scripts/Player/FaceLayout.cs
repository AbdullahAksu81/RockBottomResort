using System;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Where each facial feature sits on the head patch. Offsets are in atlas-cell units (1 = the whole 0.31 m face cell),
    /// rotation in degrees. Edited live in the CharacterTest scene and saved into Resources/Avatar/FaceLayout.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Rock Bottom/Face Layout")]
    public class FaceLayout : ScriptableObject
    {
        public const int PartCount = 5;
        public enum Part { EyeL = 0, EyeR = 1, BrowL = 2, BrowR = 3, Mouth = 4 }
        public static readonly string[] PartNames = { "Eye L", "Eye R", "Brow L", "Brow R", "Mouth" };

        [Serializable]
        public struct Xform
        {
            public Vector2 offset;
            public float scale;
            public float rotation;
        }

        public Xform[] parts = Defaults();
        [NonSerialized] public int version;

        static Xform[] Defaults()
        {
            var a = new Xform[PartCount];
            for (int i = 0; i < PartCount; i++) a[i] = new Xform { scale = 1f };
            a[(int)Part.Mouth].offset = new Vector2(0f, -0.21f);
            return a;
        }

        public void ResetAll() { parts = Defaults(); version++; }
        public void ResetPart(int i) { parts[i] = Defaults()[i]; version++; }
        public void Touch() { version++; }

        void OnValidate() { if (parts == null || parts.Length != PartCount) parts = Defaults(); version++; }

        static FaceLayout instance;
        public static FaceLayout Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = Resources.Load<FaceLayout>("Avatar/FaceLayout");
                    if (instance == null) { instance = CreateInstance<FaceLayout>(); instance.parts = Defaults(); }
                    if (instance.parts == null || instance.parts.Length != PartCount) instance.parts = Defaults();
                }
                return instance;
            }
        }
    }
}
