using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Test scene only: lines up every collectible prefab (Resources/Collectibles) on the arena floor in front of the start point,
    /// smallest first, each with a label (name and size in cm), so their relative sizes can be judged at a glance.
    /// </summary>
    public class CollectiblesShowcase : MonoBehaviour
    {
        const int PerRow = 11;
        const float Spacing = 1.15f, FirstRowZ = 4f, RowGap = 2.2f;

        void Start()
        {
            var prefabs = Resources.LoadAll<GameObject>("Collectibles");
            var list = new List<(GameObject prefab, float size)>();
            foreach (var p in prefabs)
            {
                var bc = p.GetComponent<BoxCollider>();
                float s = bc != null ? Mathf.Max(bc.size.x, Mathf.Max(bc.size.y, bc.size.z)) : 0f;
                list.Add((p, s));
            }
            list.Sort((a, b) => a.size.CompareTo(b.size));
            for (int i = 0; i < list.Count; i++)
            {
                int row = i / PerRow, col = i % PerRow;
                var pos = new Vector3((col - (PerRow - 1) * 0.5f) * Spacing, 0f, FirstRowZ + row * RowGap);
                var go = Instantiate(list[i].prefab, pos, Quaternion.Euler(0f, 180f, 0f), transform);   // front (screen/face side) towards the player at the origin
                go.name = list[i].prefab.name;
                var label = new GameObject("Label").AddComponent<TextMesh>();
                label.transform.SetParent(go.transform, false);
                label.transform.position = pos + new Vector3(0f, 0.02f, -0.45f);
                label.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // lies on the floor, readable from the start point
                var def = CollectibleCatalog.Get(go.name);
                label.text = (def != null ? def.Name : go.name) + "\n" + Mathf.RoundToInt(list[i].size * 100f) + " cm" + (def != null ? "  $" + def.Value + "\n" + def.Rarity : "");
                label.characterSize = 0.010f; label.fontSize = 64; label.anchor = TextAnchor.UpperCenter; label.alignment = TextAlignment.Center;
                label.color = def != null ? CollectibleCatalog.Color(def.Rarity) : new Color(1f, 0.95f, 0.7f);
            }
        }
    }
}
