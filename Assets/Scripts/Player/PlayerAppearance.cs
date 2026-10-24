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
        public NetworkVariable<byte> Suit = Byte(), Hat = Byte();

        GameObject avatar;
        TextMesh tag;
        bool dirty;
        Camera viewCam;

        void Awake() { if (baseMat != null) SharedMat = baseMat; }

        public override void OnNetworkSpawn()
        {
            Name.OnValueChanged += (a, b) => dirty = true;
            Suit.OnValueChanged += (a, b) => dirty = true;
            Hat.OnValueChanged += (a, b) => dirty = true;
            if (IsOwner) OwnerSetLook(AvatarLook.Load(), false);
            dirty = true;
        }

        public AvatarLook CurrentLook()
        {
            var l = new AvatarLook { name = Name.Value.ToString(), suit = Suit.Value, hat = Hat.Value };
            l.Clamp();
            return l;
        }

        /// <summary>Owner: apply and (optionally) save a look.</summary>
        public void OwnerSetLook(AvatarLook look, bool save = true)
        {
            if (!IsOwner) return;
            look.Clamp();
            Name.Value = new FixedString32Bytes(look.name);
            Suit.Value = (byte)look.suit; Hat.Value = (byte)look.hat;
            if (save) look.Save();
        }

        float nextCheck;

        void Update()
        {
            // Suit colours must be unique: if another player with a lower client id has the same suit (join race), this one takes the first free colour.
            if (!IsOwner || !IsSpawned || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.4f;
            if (Name.Value.Length == 0 || !SuitTaken(Suit.Value, OwnerClientId, true)) return;
            for (int i = 0; i < AvatarLook.Suits.Length; i++)
                if (!SuitTaken(i, OwnerClientId, false)) { Suit.Value = (byte)i; break; }
        }

        /// <summary>True if another player already wears this suit colour. With lowerOnly only players that joined earlier (lower client id) count.</summary>
        public static bool SuitTaken(int suit, ulong exceptClient, bool lowerOnly)
        {
            foreach (var a in FindObjectsByType<PlayerAppearance>(FindObjectsSortMode.None))
                if (a.IsSpawned && a.OwnerClientId != exceptClient && a.Name.Value.Length > 0 && a.Suit.Value == suit && (!lowerOnly || a.OwnerClientId < exceptClient)) return true;
            return false;
        }

        void LateUpdate()
        {
            if (IsOwner)
            {
                // first person with a body: the owner builds the avatar too (head hidden, arms visible), but no name tag
                if (dirty) { dirty = false; Rebuild(); }
                return;
            }
            if (dirty) { dirty = false; Rebuild(); }
            RefreshNumber();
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
            if (IsOwner)
            {
                var bn = avatar.GetComponent<BackNumber>(); if (bn != null) Destroy(bn);
                avatar.AddComponent<FirstPersonBody>();
                return;
            }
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
            numberAt = 0f;
        }

        float numberAt;

        /// <summary>Back number = join order among the players now in the session (host 1). The Sahte Misafir shows a different one.</summary>
        public static int NumberOf(ulong clientId)
        {
            int n = 1;
            foreach (var a in FindObjectsByType<PlayerAppearance>(FindObjectsSortMode.None)) if (a.IsSpawned && a.OwnerClientId < clientId) n++;
            return n;
        }

        void RefreshNumber()
        {
            if (avatar == null || Time.unscaledTime < numberAt) return;
            numberAt = Time.unscaledTime + 1f;
            var bn = avatar.GetComponent<BackNumber>();
            if (bn != null) bn.Set(NumberOf(OwnerClientId), AvatarLook.Suits[Mathf.Clamp(Suit.Value, 0, AvatarLook.Suits.Length - 1)]);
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
