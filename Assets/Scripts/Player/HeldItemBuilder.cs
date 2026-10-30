using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Builds the model a hand holds for each gear kind (melee weapons, pickaxe, flashlight, walkie-talkie). The model sits under a "source" transform
    /// (CameraPivot/Pickaxe) so that the source origin is the grip point and the source axes are the hand frame. Used by the owner's first-person rig
    /// (PlayerPickaxe) and by other players' avatars (RemoteHoldDriver), so both always show the same pose.
    /// </summary>
    public static class HeldItemBuilder
    {
        public struct Built
        {
            public GameObject box;        // null when the kind has no hand model
            public Vector3 gripEuler;     // rotation of the hand frame relative to the source (the hand's up axis runs along the shaft / thumb side)
            public Light light;           // flashlight only
            public Vector3 basePos;       // BuildForHand: pose under the hand socket before the hand-made tuning
            public Quaternion baseRot;
            public Vector3 baseScale;
        }

        // ---------------- third person: items in an avatar's hand socket ----------------
        // Socket axes (see RemoteArmIK): +Y = thumb side, the way a shaft leaves the fist; +Z = from the wrist to the knuckles, the way a chop moves;
        // +X = back of the hand. Each item says which of its model directions goes up (+Y) and forward (+Z), which model point sits in the fist,
        // and its real size. The prefabs already have their pivot at the grip.

        struct HandSpec { public string res; public Vector3 up, fwd, center; public float size, tilt; }   // tilt: shaft leans from the thumb side towards the knuckles (diagonal grip)

        /// <summary>Measured from the meshes of the baked prefabs (pivot on the shaft at the grip): shaft towards the business end, blade normal
        /// (pickaxe: the pick end) and model length.</summary>
        static bool Axes(GearKind k, out Vector3 up, out Vector3 fwd, out float len)
        {
            switch (k)
            {
                case GearKind.Bat:     up = new Vector3(-0.300f, 0.578f, -0.759f); fwd = new Vector3(0.248f, -0.721f, -0.647f); len = 1.263f; return true;
                case GearKind.Shovel:  up = new Vector3(0.702f, -0.481f, -0.524f); fwd = new Vector3(-0.316f, -0.871f, 0.377f); len = 1.331f; return true;
                case GearKind.Mop:     up = new Vector3(-0.013f, -1.000f, -0.001f); fwd = new Vector3(-1.000f, 0.013f, 0.010f); len = 1.000f; return true;
                case GearKind.Vacuum:  up = new Vector3(0.337f, -0.438f, -0.833f); fwd = new Vector3(0.702f, -0.473f, 0.533f); len = 1.082f; return true;
                case GearKind.Pickaxe: up = new Vector3(-0.823f, -0.377f, -0.424f); fwd = new Vector3(0.568f, -0.536f, -0.625f); len = 1.118f; return true;
            }
            up = Vector3.up; fwd = Vector3.forward; len = 1f; return false;
        }

        static bool HandSpecFor(GearKind k, out HandSpec h)
        {
            h = new HandSpec();
            var sp = MeleeWeapons.Spec(k);
            if (sp != null && Axes(k, out var mu, out var mf, out var ml))
            {
                h.res = sp.Resource; h.up = mu; h.fwd = mf;                    // blade face leads the chop
                h.size = sp.HeldLength / ml; h.tilt = 30f;
                return true;
            }
            switch (k)
            {
                case GearKind.Pickaxe: h.res = "HeldModels/PickaxeHeld"; Axes(k, out h.up, out h.fwd, out _); h.size = 0.67f; h.tilt = 30f; return true;   // about 75 cm from outside (the first-person one is drawn smaller, close to the eye)
                case GearKind.Flashlight: h.res = "HeldModels/FlashlightHeld"; h.up = Vector3.up; h.fwd = Vector3.forward; h.center = new Vector3(-0.10f, 0f, 0.10f); h.size = PlayerPickaxe.FlashLength; h.tilt = -30f; return true;   // barrel along the fingers, button under the thumb, lens forward
                case GearKind.Revolver: case GearKind.Sawnoff:
                    // pivot at the grip, barrel +Z, up +Y: the barrel runs along the forearm, the grip through the fist
                    h.res = "Weapons/" + (k == GearKind.Revolver ? "Revolver" : "Sawnoff"); h.up = Vector3.up; h.fwd = Vector3.forward; h.center = Vector3.zero; h.size = PlayerPickaxe.GunScale; h.tilt = 0f; return true;
                case GearKind.Walkie: h.res = "HeldModels/WalkieHeld"; h.up = Vector3.up; h.fwd = Vector3.left; h.center = new Vector3(0.04f, -0.05f, 0.07f); h.size = PlayerPickaxe.WalkieHeight; return true;   // upright, screen facing out of the back of the hand
            }
            return false;
        }

        public static Built BuildForHand(GearKind kind, Transform socket)
        {
            var b = new Built();
            if (!HandSpecFor(kind, out var h)) return b;
            var box = Instance(h.res, socket, "Held_" + kind);
            if (box == null) return b;
            var rot = Quaternion.Euler(h.tilt, 0f, 0f) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(h.fwd, h.up).normalized, h.up.normalized));
            float sc = h.size / Mathf.Max(1e-4f, socket.lossyScale.x);
            b.box = box;
            b.baseRot = rot; b.baseScale = Vector3.one * sc; b.basePos = -(rot * (h.center * sc));
            box.transform.localRotation = b.baseRot; box.transform.localScale = b.baseScale; box.transform.localPosition = b.basePos;
            if (kind == GearKind.Flashlight)
            {
                var model = box.transform.GetChild(0);
                if (model.Find("Model") != null) model = model.Find("Model");
                b.light = MakeFlashLight(model);
            }
            box.SetActive(false);
            return b;
        }

        static Light MakeFlashLight(Transform model)
        {
            var lg = new GameObject("FlashLight");
            lg.transform.SetParent(model, false);
            lg.transform.localPosition = new Vector3(0f, 0.144f, 0.52f);
            var light = lg.AddComponent<Light>();
            light.type = LightType.Spot; light.spotAngle = 62f; light.innerSpotAngle = 30f;
            light.range = 26f; light.intensity = 9f; light.color = new Color(1f, 0.96f, 0.86f);
            light.shadows = LightShadows.None; light.enabled = false;
            return light;
        }

        public static bool HasModel(GearKind k) => MeleeWeapons.Spec(k) != null || k == GearKind.Pickaxe || k == GearKind.Flashlight || k == GearKind.Walkie || Gear.IsGun(k);

        public static Built Build(GearKind kind, Transform source)
        {
            var b = new Built();
            if (kind == GearKind.Pickaxe) BuildPickaxe(source, ref b);
            else if (kind == GearKind.Flashlight) BuildFlashlight(source, ref b);
            else if (kind == GearKind.Walkie) BuildWalkie(source, ref b);
            else if (Gear.IsGun(kind)) BuildGun(kind, source, ref b);
            else if (MeleeWeapons.Spec(kind) != null) BuildMelee(kind, source, ref b);
            if (b.box != null) b.box.SetActive(false);
            return b;
        }

        /// <summary>The prefab already has its pivot at the grip (its "Model" child is shifted by -grip), so the box needs no offset.</summary>
        static bool Baked(GameObject box) => box.transform.childCount > 0 && box.transform.GetChild(0).Find("Model") != null;

        static GameObject Instance(string resource, Transform parent, string name)
        {
            var prefab = Resources.Load<GameObject>(resource);
            if (prefab == null) return null;
            var box = new GameObject(name);
            box.transform.SetParent(parent, false);
            var model = Object.Instantiate(prefab, box.transform);
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            foreach (var col in model.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            return box;
        }

        /// <summary>The hand-tuned pickaxe: the head lies in the swing plane, pick end forward.</summary>
        static void BuildPickaxe(Transform source, ref Built b)
        {
            var box = Instance("HeldModels/PickaxeHeld", source, "Held_Pickaxe") ?? Instance("HeldModels/PickaxePainted", source, "Held_Pickaxe");
            if (box == null) return;
            box.transform.localPosition = Baked(box) ? Vector3.zero : PlayerPickaxe.ModelOffset;
            box.transform.localRotation = Quaternion.Euler(PlayerPickaxe.ModelEuler);
            box.transform.localScale = Vector3.one * PlayerPickaxe.ModelScale;
            b.box = box; b.gripEuler = PlayerPickaxe.GripEuler;
        }

        static void BuildMelee(GearKind kind, Transform source, ref Built b)
        {
            var spec = MeleeWeapons.Spec(kind);
            var box = Instance(spec.Resource, source, "Held_" + kind);
            if (box == null) return;
            Vector3 up = (spec.Axis * spec.TipSign).normalized;                     // handle -> business end
            Vector3 thin = Vector3.ProjectOnPlane(spec.Thin, up).normalized;          // blade normal
            Vector3 grip = spec.Centroid + spec.Axis * spec.HandleAt + up * (spec.GripFrac * spec.Length);
            float modelLen = spec.Length;
            if ((kind == GearKind.Shovel || kind == GearKind.Vacuum) && Baked(box) && Axes(kind, out var mu, out var mf, out var ml)) { up = mu.normalized; thin = Vector3.ProjectOnPlane(mf, up).normalized; grip = Vector3.zero; modelLen = ml; }   // these two specs were measured in another model frame; the mesh-measured axes are right
            float lean = PlayerPickaxe.HeldLeanDeg * Mathf.Deg2Rad;                    // rest pose: tip up and forward
            Vector3 dUp = new Vector3(-0.08f, Mathf.Cos(lean), Mathf.Sin(lean)).normalized;
            Vector3 dFwd = Vector3.Cross(Vector3.right, dUp);                         // the chop moves this way: blade face leads
            var rot = Quaternion.LookRotation(dFwd, dUp) * Quaternion.Inverse(Quaternion.LookRotation(thin, up));
            float sc = spec.HeldLength / modelLen * HandHoldTuning.Get(kind).scale;   // the same size correction other players see (F1 > Dummies > Size)
            box.transform.localScale = Vector3.one * sc;
            box.transform.localRotation = rot;
            box.transform.localPosition = Baked(box) ? Vector3.zero : -(rot * (grip * sc));
            b.box = box; b.gripEuler = Quaternion.FromToRotation(Vector3.up, dUp).eulerAngles;   // the hand wraps the shaft, not the swing plane
        }

        /// <summary>Flashlight (model: lens along +Z, button on +Y). Fingers run along the barrel, the thumb lies on top; a spot light sits at the lens.</summary>
        static void BuildFlashlight(Transform source, ref Built b)
        {
            var box = Instance("HeldModels/FlashlightHeld", source, "Held_Flashlight");
            if (box == null) return;
            var model = box.transform.GetChild(0);
            if (model.Find("Model") != null) model = model.Find("Model");
            var lg = new GameObject("FlashLight");
            lg.transform.SetParent(model, false);
            lg.transform.localPosition = new Vector3(0f, 0.144f, 0.52f);   // just in front of the lens (model units)
            var light = lg.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 62f; light.innerSpotAngle = 30f;
            light.range = 26f; light.intensity = 9f;
            light.color = new Color(1f, 0.96f, 0.86f);
            light.shadows = LightShadows.None;
            light.enabled = false;
            Vector3 dir = PlayerPickaxe.FlashDir.normalized;
            Vector3 grip = new Vector3(0.10f, 0.144f, -0.34f);                         // grip point near the tail, on the right side of the barrel (model units)
            var rot = Quaternion.LookRotation(dir, Vector3.up);                        // model +Z (lens) -> dir
            float len = PlayerPickaxe.FlashLength;
            box.transform.localScale = Vector3.one * len;
            box.transform.localRotation = rot;
            box.transform.localPosition = Baked(box) ? Vector3.zero : -(rot * (grip * len));
            // hand frame: up = thumb side (button side), left = palm normal (towards the barrel)
            Vector3 thumb = rot * Vector3.up;
            Vector3 palm = Vector3.Cross(dir, thumb).normalized;
            b.box = box; b.light = light;
            b.gripEuler = Quaternion.LookRotation(Vector3.Cross(-palm, thumb), thumb).eulerAngles;
        }

        /// <summary>Revolver and sawn-off (Resources/Weapons prefabs: pivot at the grip, barrel +Z, up +Y): one hand round the grip, the barrel pointing where the
        /// camera looks (a little to the left), the hand frame being the gun's own frame (forearm along the barrel, grip through the fist).</summary>
        static void BuildGun(GearKind kind, Transform source, ref Built b)
        {
            var box = Instance("Weapons/" + (kind == GearKind.Revolver ? "Revolver" : "Sawnoff"), source, "Held_" + kind);
            if (box == null) return;
            var rot = Quaternion.LookRotation(PlayerPickaxe.GunDir.normalized, Vector3.up);   // model +Z (muzzle) -> the aim direction, model +Y -> up
            box.transform.localScale = Vector3.one * PlayerPickaxe.GunScale;
            box.transform.localRotation = rot;
            box.transform.localPosition = Vector3.zero;                                      // the prefab pivot is the grip
            b.box = box; b.gripEuler = rot.eulerAngles;
        }

        /// <summary>Walkie-talkie (model: long axis +Y, screen faces +Z, antenna on top): upright in the palm, the fingers wrap round the back, the thumb lies over the keypad.</summary>
        static void BuildWalkie(Transform source, ref Built b)
        {
            var box = Instance("HeldModels/WalkieHeld", source, "Held_Walkie");
            if (box == null) return;
            Vector3 up = PlayerPickaxe.WalkieUp.normalized, face = Vector3.ProjectOnPlane(PlayerPickaxe.WalkieFace, up).normalized;
            var rot = Quaternion.LookRotation(face, up);                               // model +Z (screen) -> towards the eye, model +Y (antenna) -> up
            Vector3 grip = new Vector3(-0.04f, 0.30f, -0.07f);                         // palm spot on the back of the radio (model units)
            float h = PlayerPickaxe.WalkieHeight;
            box.transform.localScale = Vector3.one * h;
            box.transform.localRotation = rot;
            box.transform.localPosition = Baked(box) ? Vector3.zero : -(rot * (grip * h));
            Vector3 thumb = (up + 0.5f * Vector3.left).normalized;
            Vector3 palm = Vector3.ProjectOnPlane(face, thumb).normalized;             // palm normal: towards the radio = towards the eye
            b.box = box;
            b.gripEuler = Quaternion.LookRotation(Vector3.Cross(-palm, thumb), thumb).eulerAngles;
        }
    }
}
