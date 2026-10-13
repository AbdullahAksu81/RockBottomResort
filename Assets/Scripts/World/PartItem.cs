using System.Collections.Generic;
using RockBottom.Core;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.World
{
    public enum PartSize : byte { Small = 0, Medium = 1, Large = 2 }

    /// <summary>
    /// Mechanical part (GDD 3.16): a physical object carried to the lobby elevator pad, where it is delivered and
    /// credited to the carrier's list (and so to the elevator bar). Small: carried freely. Medium: slows you and
    /// blocks tools. Large: needs two players lifting together (pulling apart drops it). The host owns the state;
    /// every peer computes the held position locally from the carriers' own (replicated) positions.
    /// </summary>
    public class PartItem : NetworkBehaviour
    {
        public const ulong None = ulong.MaxValue;
        public const float MaxCarrierGap = 6f;

        public static readonly List<PartItem> All = new List<PartItem>();

        public NetworkVariable<byte> KindValue = new NetworkVariable<byte>(0);
        public NetworkVariable<ulong> CarrierA = new NetworkVariable<ulong>(None);
        public NetworkVariable<ulong> CarrierB = new NetworkVariable<ulong>(None);
        public NetworkVariable<Vector3> RestPos = new NetworkVariable<Vector3>();

        public PartKind Kind => (PartKind)KindValue.Value;
        /// <summary>Circuit and cable bundle are small, energy crystal and shaft segment medium, the shaft large (two players).</summary>
        public PartSize Size => Kind == PartKind.Shaft ? PartSize.Large
                              : Kind == PartKind.EnergyCrystal || Kind == PartKind.ShaftSegment ? PartSize.Medium : PartSize.Small;
        /// <summary>Carry credit for the Subject Report (not money): small 1, medium 2, large 4.</summary>
        public int Units => Size == PartSize.Small ? 1 : Size == PartSize.Medium ? 2 : 4;
        public int CarriersNeeded => Size == PartSize.Large ? 2 : 1;
        public float Height => Size == PartSize.Small ? 0.3f : Size == PartSize.Medium ? 0.55f : 0.9f;
        public string DisplayName => FloorParts.Name(Kind);
        public bool HeldBy(ulong id) => CarrierA.Value == id || CarrierB.Value == id;
        public bool AnyoneHolds => CarrierA.Value != None || CarrierB.Value != None;
        public bool Lifted => CarriersNeeded == 1 ? CarrierA.Value != None : (CarrierA.Value != None && CarrierB.Value != None);

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            ApplyLook();
            transform.position = RestPos.Value;
        }

        public override void OnNetworkDespawn() { All.Remove(this); }

        void ApplyLook()
        {
            float h = Height;
            Vector3 scale = Size == PartSize.Small ? new Vector3(0.35f, h, 0.35f)
                          : Size == PartSize.Medium ? new Vector3(0.6f, h, 0.45f)
                          : new Vector3(1.3f, h, 0.8f);
            transform.localScale = scale;
            Color c = Kind == PartKind.Circuit ? new Color(0.2f, 0.7f, 0.35f)
                    : Kind == PartKind.Cable ? new Color(0.95f, 0.5f, 0.15f)
                    : Kind == PartKind.EnergyCrystal ? new Color(0.35f, 0.9f, 1f)
                    : Kind == PartKind.ShaftSegment ? new Color(0.6f, 0.65f, 0.78f)
                    : new Color(0.35f, 0.4f, 0.6f);
            var r = GetComponent<Renderer>();
            if (r != null) r.material.color = c;
        }

        static Transform PlayerTransform(ulong id)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null) return null;
            var po = FindPlayerObject(id);
            return po != null ? po.transform : null;
        }

        /// <summary>GetPlayerNetworkObject only works for other clients on the host, so clients search the spawned objects.</summary>
        static NetworkObject FindPlayerObject(ulong id)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || id == None) return null;
            if (nm.IsServer) return nm.SpawnManager.GetPlayerNetworkObject(id);
            if (nm.LocalClient != null && nm.LocalClientId == id) return nm.LocalClient.PlayerObject;
            foreach (var no in nm.SpawnManager.SpawnedObjectsList)
                if (no != null && no.IsPlayerObject && no.OwnerClientId == id) return no;
            return null;
        }

        Vector3 HeldPosition()
        {
            var a = PlayerTransform(CarrierA.Value);
            if (CarriersNeeded == 2)
            {
                var b = PlayerTransform(CarrierB.Value);
                if (a != null && b != null) return (a.position + b.position) * 0.5f + Vector3.up * 1.3f;
            }
            if (a != null) return a.position + a.forward * 0.9f + Vector3.up * 1.1f;
            return RestPos.Value;
        }

        void LateUpdate()
        {
            transform.position = Lifted ? HeldPosition() : RestPos.Value;
        }

        // ---- Host ----

        void Update()
        {
            if (!IsServer || !IsSpawned || !AnyoneHolds) return;
            if (!ValidateCarriers()) return;
            if (Lifted && Elevator.IsOnPad(transform.position)) Deliver();
        }

        bool ValidateCarriers()
        {
            var ta = CarrierA.Value != None ? PlayerTransform(CarrierA.Value) : null;
            var tb = CarrierB.Value != None ? PlayerTransform(CarrierB.Value) : null;
            bool badA = CarrierA.Value != None && !CarrierOk(CarrierA.Value, ta);
            bool badB = CarrierB.Value != None && !CarrierOk(CarrierB.Value, tb);
            // Too far from the part (lone grabber) or pulled apart (two lifters): let go.
            if (!badA && !badB)
            {
                if (CarriersNeeded == 2 && ta != null && tb != null) badA = (ta.position - tb.position).magnitude > MaxCarrierGap;
                else if (CarriersNeeded == 2 && ta != null && tb == null) badA = (ta.position - RestPos.Value).magnitude > MaxCarrierGap;
                else if (CarriersNeeded == 2 && tb != null && ta == null) badB = (tb.position - RestPos.Value).magnitude > MaxCarrierGap;
            }
            if (badA || badB) { ServerDropNow(); return false; }
            return true;
        }

        static bool CarrierOk(ulong id, Transform t)
        {
            if (t == null) return false;
            var h = t.GetComponent<PlayerHealth>();
            return h == null || !h.IsDown;
        }

        /// <summary>Host: put the part on the floor where it is and free the carriers.</summary>
        public void ServerDropNow()
        {
            if (!IsServer) return;
            Vector3 p = Lifted ? HeldPosition() : RestPos.Value;
            float floorY = 0f;
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) floorY = hit.point.y;
            RestPos.Value = new Vector3(p.x, floorY + Height * 0.5f, p.z);
            CarrierA.Value = None;
            CarrierB.Value = None;
        }

        public bool ServerTryGrab(ulong clientId)
        {
            if (!IsServer || !IsSpawned) return false;
            foreach (var other in All) if (other.HeldBy(clientId)) return false; // one part at a time
            if (CarrierA.Value == None) { CarrierA.Value = clientId; return true; }
            if (CarriersNeeded == 2 && CarrierB.Value == None && CarrierA.Value != clientId) { CarrierB.Value = clientId; return true; }
            return false;
        }

        public void ServerRelease(ulong clientId)
        {
            if (!IsServer || !HeldBy(clientId)) return;
            ServerDropNow();
        }

        public static void ServerReleaseAllFor(ulong clientId)
        {
            foreach (var p in new List<PartItem>(All)) p.ServerRelease(clientId);
        }

        void Deliver()
        {
            var ids = new List<ulong>();
            if (CarrierA.Value != None) ids.Add(CarrierA.Value);
            if (CarrierB.Value != None) ids.Add(CarrierB.Value);
            int each = Mathf.Max(1, Units / Mathf.Max(1, ids.Count));
            var prog = CaveProgress.Instance;
            bool counted = prog != null && prog.ServerDeliverPart(Kind);
            string status = prog == null ? "" : counted ? $" ({FloorParts.Progress(Kind, prog.PartsHave.Value, prog.PartsNeed)})" : " (not needed any more)";
            foreach (var id in ids)
            {
                var po = NetworkManager.Singleton.SpawnManager.GetPlayerNetworkObject(id);
                if (po == null) continue;
                var inv = po.GetComponent<PlayerInventory>();
                if (inv != null) inv.ServerAddParts(each);
                var inter = po.GetComponent<PlayerInteractor>();
                if (inter != null) inter.NoticeRpc($"Delivered {DisplayName}{status}" + (prog != null && counted && prog.PartsComplete ? " - FLOOR LIST COMPLETE!" : ""));
            }
            NetworkObject.Despawn(true);
        }

        // ---- Queries used by movement and tools (any peer) ----

        public static float SpeedMultiplierFor(ulong clientId)
        {
            foreach (var p in All)
                if (p.HeldBy(clientId) && p.Lifted) return p.Size == PartSize.Medium ? 0.6f : p.Size == PartSize.Large ? 0.5f : 1f;
            return 1f;
        }

        /// <summary>Medium and large parts need both hands: no pickaxe, no throwing.</summary>
        public static bool BlocksToolsFor(ulong clientId)
        {
            foreach (var p in All)
                if (p.HeldBy(clientId) && p.Size != PartSize.Small) return true;
            return false;
        }

        public static PartItem HeldPartOf(ulong clientId)
        {
            foreach (var p in All) if (p.HeldBy(clientId)) return p;
            return null;
        }
    }
}
