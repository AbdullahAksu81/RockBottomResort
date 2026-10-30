using RockBottom.Player;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// The lost-and-found basket by the cave elevator (GDD 3.28): put a carried lost item in it and it counts as sold; the pay is collected at
    /// reception. Placeholder model (boxes), built at runtime beside the cave cabin; its sign shows what the whole team has put in.
    /// </summary>
    public class LostItemBasket : MonoBehaviour
    {
        public static LostItemBasket Instance { get; private set; }
        /// <summary>Where the basket stands, in the cave cabin's frame (right of the doors, a few steps out; the doors face -z).</summary>
        public static readonly Vector3 CabinOffset = new Vector3(3.9f, 0f, -4.2f);
        public const float UseRange = 4.5f;

        TextMesh sign;
        float timer;

        void Awake()
        {
            Instance = this;
            var model = Resources.Load<GameObject>("Cart/shopping_cart");
            if (model != null)
            {
                var m = Instantiate(model, transform);
                m.name = "CartModel"; m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                var bc = gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.44f, 0f); bc.size = new Vector3(1f, 0.88f, 0.57f);
                MakeSign(new Vector3(0f, 1.25f, 0f));
                return;
            }
            var wicker = new Color(0.58f, 0.42f, 0.24f); var dark = new Color(0.4f, 0.28f, 0.16f);
            Part("Base", new Vector3(0f, 0.06f, 0f), new Vector3(1.1f, 0.12f, 0.8f), dark);
            Part("WallF", new Vector3(0f, 0.42f, -0.375f), new Vector3(1.1f, 0.72f, 0.05f), wicker);
            Part("WallB", new Vector3(0f, 0.42f, 0.375f), new Vector3(1.1f, 0.72f, 0.05f), wicker);
            Part("WallL", new Vector3(-0.525f, 0.42f, 0f), new Vector3(0.05f, 0.72f, 0.8f), wicker);
            Part("WallR", new Vector3(0.525f, 0.42f, 0f), new Vector3(0.05f, 0.72f, 0.8f), wicker);
            Part("Rim", new Vector3(0f, 0.8f, 0f), new Vector3(1.2f, 0.06f, 0.9f), dark, false);
            Part("SignPost", new Vector3(0f, 1.15f, 0.4f), new Vector3(0.06f, 0.7f, 0.06f), dark, false);
            MakeSign(new Vector3(0f, 1.5f, 0.34f));
        }

        void MakeSign(Vector3 pos)
        {
            var g = new GameObject("Sign"); g.transform.SetParent(transform, false);
            g.transform.localPosition = pos; g.transform.localRotation = Quaternion.identity;
            sign = g.AddComponent<TextMesh>();
            sign.characterSize = 0.035f; sign.fontSize = 48; sign.anchor = TextAnchor.MiddleCenter; sign.alignment = TextAlignment.Center;
            sign.color = new Color(1f, 0.85f, 0.4f); sign.text = "LOST & FOUND";
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        GameObject Part(string name, Vector3 pos, Vector3 size, Color color, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos; go.transform.localScale = size;
            go.GetComponent<Renderer>().material.color = color;
            return go;
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f || sign == null) return;
            timer = 0.5f;
            int items = 0, money = 0;
            foreach (var led in FindObjectsByType<PlayerLedger>(FindObjectsSortMode.None)) { items += led.LostItemsCount.Value; money += led.LostEarnings.Value; }
            sign.text = "LOST & FOUND\n" + (items > 0 ? $"{items} item{(items == 1 ? "" : "s")}  ${money}" : "drop lost items here");
        }

        /// <summary>Prompt for the local player; starts with "[E]" when the carried lost item can go in.</summary>
        public string PromptFor(ulong clientId)
        {
            var held = PartItem.HeldPartOf(clientId);
            if (held == null || !held.IsCollectible) return "Lost-and-found basket - carry a lost item here, then collect the pay at reception";
            return $"[E] Put the {held.DisplayName} in the basket - ${held.SellPrice} (collect at reception)";
        }
    }
}
