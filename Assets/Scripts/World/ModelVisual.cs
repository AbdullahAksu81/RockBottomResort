using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Puts a Resources model (origin = base centre, true size) on a stretched primitive root: the root keeps its
    /// collider/stretch, a "ModelVisual" container undoes the stretch so the model keeps its proportions and sits
    /// with its base on the root's bottom face. Same idea as PartItem.
    /// </summary>
    public static class ModelVisual
    {
        public const string Name = "ModelVisual";

        public static GameObject Attach(Transform root, string resourcePath, bool hideRootRenderer = true)
        {
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return null;
            var old = root.Find(Name);
            if (old != null) { old.name = Name + "_old"; Object.Destroy(old.gameObject); }
            var ls = root.localScale;
            var vis = new GameObject(Name);
            vis.transform.SetParent(root, false);
            vis.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
            vis.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            var model = Object.Instantiate(prefab, vis.transform);
            model.transform.localPosition = Vector3.zero;
            foreach (var col in model.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            if (hideRootRenderer) { var r = root.GetComponent<Renderer>(); if (r != null) r.enabled = false; }
            return model;
        }

        /// <summary>Puts a model straight under an existing visual container (origin = base) and hides the placeholder children.</summary>
        public static GameObject Replace(Transform container, string resourcePath, string hidePrefix)
        {
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null || container == null) return null;
            foreach (var t in container.GetComponentsInChildren<Transform>(true))
                if (t != container && t.name.StartsWith(hidePrefix)) t.gameObject.SetActive(false);
            var model = Object.Instantiate(prefab, container);
            model.transform.localPosition = Vector3.zero;
            foreach (var col in model.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            return model;
        }

        /// <summary>
        /// Swaps the placeholder look under <paramref name="parent"/> for a Resources model (origin = base centre, true size):
        /// every existing renderer below parent is switched off, the model sits in a "BBModel" container (yaw + scale) and keeps
        /// its own import rotation. Safe to call twice.
        /// </summary>
        public static GameObject AttachBare(Transform parent, string resourcePath, Vector3 localPos, float yaw = 0f, float scale = 1f)
        {
            if (parent == null || parent.Find("BBModel") != null) return null;
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return null;
            foreach (var r in parent.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            var box = new GameObject("BBModel");
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPos;
            box.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            box.transform.localScale = Vector3.one * scale;
            var model = Object.Instantiate(prefab, box.transform);
            model.transform.localPosition = Vector3.zero;
            foreach (var col in model.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            return model;
        }
    }
}
