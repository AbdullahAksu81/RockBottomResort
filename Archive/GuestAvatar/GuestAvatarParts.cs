using System;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// The real guest model (Assets/Resources/Avatar/GuestAvatar.prefab, built by Rock Bottom/Build Guest Avatar Prefab).
    /// Holds the body, the four clothing meshes and the face decal; Apply() picks outfit, face expression and skin tint.
    /// </summary>
    public class GuestAvatarParts : MonoBehaviour
    {
        public enum Kind { None = 0, Short = 1, Long = 2 }

        [Serializable]
        public class Outfit
        {
            public string name;
            public Kind top, bottom;
            public Material topMat, bottomMat;
        }

        public const int FaceColumns = 6, FaceRows = 4;
        // Atlas window each feature stores (x0, yTop, w, h as fractions of an atlas cell) and its pivot (cell uv); see FacePart.shader.
        static readonly Vector4[] PartWin =
        {
            new Vector4(0f, 0.05f, 0.5625f, 0.65f), new Vector4(0.4375f, 0.05f, 0.5625f, 0.65f),
            new Vector4(0f, 0.05f, 0.5625f, 0.65f), new Vector4(0.4375f, 0.05f, 0.5625f, 0.65f),
            new Vector4(0.15f, 0.5f, 0.7f, 0.5f)
        };
        static readonly Vector2[] PartPivot =
        {
            new Vector2(0.299f, 0.562f), new Vector2(0.703f, 0.562f), new Vector2(0.307f, 0.767f), new Vector2(0.695f, 0.763f), new Vector2(0.515f, 0.268f)
        };
        public static readonly string[] FaceNames =
        {
            "Worried", "Scared", "Grin", "Sleepy", "Surprised", "Angry",
            "Neutral", "Eyes closed", "Tired", "Nervous", "Laughing", "Awe",
            "Crying", "Wink", "Dazed", "Dizzy", "Gritting", "Smirk",
            "Fuming", "Starry", "Suspicious", "Doubtful", "In love", "Sly"
        };

        public SkinnedMeshRenderer body, topShort, topLong, bottomShorts, bottomLong, face;
        public Material skinMat;
        /// <summary>One material per facial feature, in FaceLayout.Part order (eye L, eye R, brow L, brow R, mouth).</summary>
        public Material[] partMats;
        public Outfit[] outfits;

        Material skinInst;
        SkinnedMeshRenderer[] partRenderers;
        Material[] partInst;
        int faceIndex, layoutSeen = -1;

        public static int OutfitCount(GameObject prefab)
        {
            var p = prefab != null ? prefab.GetComponent<GuestAvatarParts>() : null;
            return p != null && p.outfits != null ? p.outfits.Length : 1;
        }

        public void Apply(AvatarLook look)
        {
            if (outfits == null || outfits.Length == 0) return;
            int o = Mathf.Clamp(look.outfit, 0, outfits.Length - 1);
            var def = outfits[o];

            if (skinInst == null && skinMat != null) skinInst = new Material(skinMat);
            if (skinInst != null) { skinInst.color = AvatarLook.Skins[Mathf.Clamp(look.skin, 0, AvatarLook.Skins.Length - 1)]; if (body != null) { var ms = new Material[Mathf.Max(1, body.sharedMaterials.Length)]; for (int i = 0; i < ms.Length; i++) ms[i] = skinInst; body.sharedMaterials = ms; } }

            Show(topShort, def.top == Kind.Short, def.topMat);
            Show(topLong, def.top == Kind.Long, def.topMat);
            Show(bottomShorts, def.bottom == Kind.Short, def.bottomMat);
            Show(bottomLong, def.bottom == Kind.Long, def.bottomMat);

            faceIndex = Mathf.Clamp(look.face, 0, FaceColumns * FaceRows - 1);
            EnsureParts();
            PushFace();
        }

        void EnsureParts()
        {
            if (partRenderers != null || face == null || partMats == null || partMats.Length < FaceLayout.PartCount) return;
            partRenderers = new SkinnedMeshRenderer[FaceLayout.PartCount];
            partInst = new Material[FaceLayout.PartCount];
            for (int i = 0; i < FaceLayout.PartCount; i++)
            {
                var go = Instantiate(face.gameObject, face.transform.parent);
                go.name = "Face_" + ((FaceLayout.Part)i);
                var r = go.GetComponent<SkinnedMeshRenderer>();
                partInst[i] = new Material(partMats[i]);
                r.sharedMaterial = partInst[i];
                r.enabled = true;
                partRenderers[i] = r;
            }
            face.enabled = false;
        }

        void PushFace()
        {
            if (partInst == null) return;
            var layout = FaceLayout.Instance;
            int c = faceIndex % FaceColumns, row = faceIndex / FaceColumns;
            for (int i = 0; i < FaceLayout.PartCount; i++)
            {
                var m = partInst[i]; var x = layout.parts[i];
                m.SetVector("_Grid", new Vector4(FaceColumns, FaceRows, 0, 0));
                m.SetVector("_Cell", new Vector4(c, row, 0, 0));
                m.SetVector("_Win", PartWin[i]);
                m.SetVector("_Pivot", PartPivot[i]);
                m.SetVector("_Off", x.offset);
                m.SetFloat("_Scale", x.scale);
                m.SetFloat("_Rot", x.rotation * Mathf.Deg2Rad);
            }
            layoutSeen = layout.version;
        }

        void LateUpdate()
        {
            if (partInst != null && FaceLayout.Instance.version != layoutSeen) PushFace();
        }

        static void Show(SkinnedMeshRenderer r, bool on, Material m)
        {
            if (r == null) return;
            r.enabled = on;
            if (on && m != null) r.sharedMaterial = m;
        }

        void OnDestroy()
        {
            if (skinInst != null) Destroy(skinInst);
            if (partInst != null) foreach (var m in partInst) if (m != null) Destroy(m);
        }
    }
}
