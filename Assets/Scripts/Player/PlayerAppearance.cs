using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Synced cosmetic look + name. The owner writes it (from the saved look), everyone else sees a simple guest model and a
    /// name tag over the head. The owner's own body stays hidden in first person.
    /// </summary>
    public class PlayerAppearance : NetworkBehaviour
    {
        [SerializeField] Material baseMat;
        public static Material SharedMat { get; private set; }

        static NetworkVariable<byte> Byte() { return new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner); }
        public NetworkVariable<FixedString32Bytes> Name = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public NetworkVariable<byte> Skin = Byte(), Shirt = Byte(), Hat = Byte(), Glasses = Byte(), Shoes = Byte(), Outfit = Byte(), Face = Byte();

        GameObject avatar;
        TextMesh tag;
        bool dirty;
        Camera viewCam;

        void Awake() { if (baseMat != null) SharedMat = baseMat; }

        public override void OnNetworkSpawn()
        {
            Name.OnValueChanged += (a, b) => dirty = true;
            Skin.OnValueChanged += (a, b) => dirty = true;
            Shirt.OnValueChanged += (a, b) => dirty = true;
            Hat.OnValueChanged += (a, b) => dirty = true;
            Glasses.OnValueChanged += (a, b) => dirty = true;
            Shoes.OnValueChanged += (a, b) => dirty = true;
            Outfit.OnValueChanged += (a, b) => dirty = true;
            Face.OnValueChanged += (a, b) => dirty = true;
            if (IsOwner) OwnerSetLook(AvatarLook.Load(), false);
            dirty = true;
        }

        public AvatarLook CurrentLook()
        {
            var l = new AvatarLook { name = Name.Value.ToString(), skin = Skin.Value, shirt = Shirt.Value, hat = Hat.Value, glasses = Glasses.Value, shoes = Shoes.Value, outfit = Outfit.Value, face = Face.Value };
            l.Clamp();
            return l;
        }

        /// <summary>Owner: apply and (optionally) save a look.</summary>
        public void OwnerSetLook(AvatarLook look, bool save = true)
        {
            if (!IsOwner) return;
            look.Clamp();
            Name.Value = new FixedString32Bytes(look.name);
            Skin.Value = (byte)look.skin; Shirt.Value = (byte)look.shirt; Hat.Value = (byte)look.hat;
            Glasses.Value = (byte)look.glasses; Shoes.Value = (byte)look.shoes;
            Outfit.Value = (byte)look.outfit; Face.Value = (byte)look.face;
            if (save) look.Save();
        }

        void LateUpdate()
        {
            if (IsOwner) return; // first person: no own body, no own tag
            if (dirty) { dirty = false; Rebuild(); }
            if (tag != null)
            {
                if (viewCam == null)
                {
                    var nm = NetworkManager.Singleton;
                    var me = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
                    if (me != null) viewCam = me.GetComponentInChildren<Camera>();
                }
                if (viewCam != null)
                {
                    tag.transform.rotation = Quaternion.LookRotation(tag.transform.position - viewCam.transform.position);
                    bool near = (viewCam.transform.position - tag.transform.position).sqrMagnitude < 35f * 35f;
                    tag.gameObject.SetActive(near);
                }
            }
        }

        void Rebuild()
        {
            var body = transform.Find("Body");
            if (body != null) { var r = body.GetComponent<Renderer>(); if (r != null) r.enabled = false; }
            if (avatar != null) Destroy(avatar);
            avatar = AvatarBuilder.Build(CurrentLook(), baseMat != null ? baseMat : SharedMat, transform);
            if (tag == null)
            {
                var go = new GameObject("NameTag");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 2.15f, 0f);
                tag = go.AddComponent<TextMesh>();
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null) { tag.font = font; go.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
                tag.anchor = TextAnchor.MiddleCenter;
                tag.characterSize = 0.06f;
                tag.fontSize = 48;
                tag.color = Color.white;
            }
            tag.text = Name.Value.ToString();
        }

        /// <summary>A player's display name, or "Player N" if the look has not arrived yet.</summary>
        public static string NameOf(ulong clientId)
        {
            foreach (var a in FindObjectsByType<PlayerAppearance>(FindObjectsSortMode.None))
                if (a.IsSpawned && a.OwnerClientId == clientId && a.Name.Value.Length > 0) return a.Name.Value.ToString();
            return "Player " + clientId;
        }
    }
}
