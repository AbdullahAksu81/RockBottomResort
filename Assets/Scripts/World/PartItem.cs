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
        /// <summary>Solo-play half of a large part: medium size, worth one half-unit.</summary>
        public NetworkVariable<bool> Half = new NetworkVariable<bool>(false);
        /// <summary>Host only: where the part started (a shattered fuse returns here).</summary>
        public Vector3 ServerOrigin;
        float glowNoiseTimer;
        public NetworkVariable<ulong> CarrierA = new NetworkVariable<ulong>(None);
        public NetworkVariable<ulong> CarrierB = new NetworkVariable<ulong>(None);
        public NetworkVariable<Vector3> RestPos = new NetworkVariable<Vector3>();

        /// <summary>Lost item (GDD 3.28): catalog index + 1, 0 = an ordinary mechanical part. Carried like a part, sold at reception instead of delivered.</summary>
        public NetworkVariable<byte> Collectible = new NetworkVariable<byte>(0);
        /// <summary>Wear steps (0 fine, 1 chipped, 2 broken): each takes a quarter of the value.</summary>
        public NetworkVariable<byte> Wear = new NetworkVariable<byte>(0);
        public bool IsCollectible => Collectible.Value > 0;
        public CollectibleDef Def => IsCollectible ? CollectibleCatalog.All[Mathf.Clamp(Collectible.Value - 1, 0, CollectibleCatalog.All.Count - 1)] : null;
        public int SellPrice => IsCollectible ? Mathf.Max(1, Mathf.RoundToInt(Def.Value * (1f - CollectibleCatalog.WearLoss * Wear.Value))) : 0;
        float lastWearTime = -10f;
        readonly List<(Material m, Color c)> tintMats = new List<(Material, Color)>();

        public PartKind Kind => (PartKind)KindValue.Value;
        /// <summary>Circuit and cable bundle are small, energy crystal and shaft segment medium, the shaft large (two players).</summary>
        public PartSize Size => IsCollectible ? (Def.Longest() >= 0.45f ? PartSize.Medium : PartSize.Small) : Half.Value ? PartSize.Medium : (PartSize)(byte)FloorParts.SizeOf(Kind);
        /// <summary>Carry credit for the Subject Report (not money): small 1, medium 2, large 4.</summary>
        public int Units => Size == PartSize.Small ? 1 : Size == PartSize.Medium ? 2 : 4;
        public int CarriersNeeded => Size == PartSize.Large ? 2 : 1;
        public float Height => IsCollectible ? Mathf.Max(0.15f, Def.Box().y) : Size == PartSize.Small ? 0.3f : Size == PartSize.Medium ? 0.55f : 0.9f;
        public string DisplayName => IsCollectible ? Def.Name + CollectibleCatalog.WearTag(Wear.Value) : FloorParts.Name(Kind) + (Half.Value ? " (half)" : "");
        public bool HeldBy(ulong id) => CarrierA.Value == id || CarrierB.Value == id;
        public bool AnyoneHolds => CarrierA.Value != None || CarrierB.Value != None;
        public bool Lifted => CarriersNeeded == 1 ? CarrierA.Value != None : (CarrierA.Value != None && CarrierB.Value != None);

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            ApplyLook();
            transform.position = RestPos.Value;
            Wear.OnValueChanged += OnWearChanged;
        }

        public override void OnNetworkDespawn() { All.Remove(this); Wear.OnValueChanged -= OnWearChanged; }

        void OnWearChanged(byte previous, byte current) { ApplyWearTint(); }

        /// <summary>Lost item: the real model on the root's trigger box (the box is the item's real size; the model hangs on it, base at the bottom).</summary>
        void ApplyCollectibleLook()
        {
            var box = Def.Box();
            Vector3 scale = new Vector3(Mathf.Max(0.2f, box.x), Mathf.Max(0.15f, box.y), Mathf.Max(0.2f, box.z));
            transform.localScale = scale;
            var r = GetComponent<Renderer>(); if (r != null) r.enabled = false;
            if (transform.Find("Visual") != null) return;
            var prefab = Def.LoadPrefab();
            if (prefab == null) { if (r != null) r.enabled = true; return; }
            var vis = new GameObject("Visual");
            vis.transform.SetParent(transform, false);
            vis.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            vis.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            var model = Instantiate(prefab, vis.transform);
            model.transform.localPosition = Vector3.zero;
            foreach (var col in model.GetComponentsInChildren<Collider>()) Destroy(col);
            tintMats.Clear();
            foreach (var rend in model.GetComponentsInChildren<Renderer>())
                foreach (var m in rend.materials)
                {
                    if (m.HasProperty("_BaseColor")) tintMats.Add((m, m.GetColor("_BaseColor")));
                    else if (m.HasProperty("_Color")) tintMats.Add((m, m.GetColor("_Color")));
                }
            ApplyWearTint();
        }

        /// <summary>Chipped items look a little duller, broken ones clearly grey.</summary>
        void ApplyWearTint()
        {
            float k = Wear.Value == 0 ? 1f : Wear.Value == 1 ? 0.8f : 0.55f;
            foreach (var (m, c) in tintMats)
            {
                if (m == null) continue;
                var tinted = new Color(c.r * k, c.g * k, c.b * k, c.a);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tinted); else m.SetColor("_Color", tinted);
            }
        }

        void ApplyLook()
        {
            if (IsCollectible) { ApplyCollectibleLook(); return; }
            float h = Height;
            Vector3 scale = Size == PartSize.Small ? new Vector3(0.35f, h, 0.35f)
                          : Size == PartSize.Medium ? new Vector3(0.6f, h, 0.45f)
                          : new Vector3(1.3f, h, 0.8f);
            transform.localScale = scale;
            Color c = FloorParts.Def(Kind).color;
            if (Half.Value) c = Color.Lerp(c, Color.white, 0.25f);
            var r = GetComponent<Renderer>();
            if (r != null) r.material.color = c;
            // Real model (Blender, Resources/PartModels/Part_<Kind>): the root cube stays as collider only.
            if (Kind != PartKind.EnergyCrystal && transform.Find("Visual") == null)
            {
                var prefab = Resources.Load<GameObject>("PartModels/Part_" + Kind);
                if (prefab != null)
                {
                    // Container undoes the root's stretch (identity rotation, so the axes line up); the model keeps
                    // its own import rotation (Blender -> Unity axis fix) and its true proportions. Origin = base.
                    var vis = new GameObject("Visual");
                    vis.transform.SetParent(transform, false);
                    vis.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
                    vis.transform.localPosition = new Vector3(0f, -0.5f, 0f);
                    var model = Instantiate(prefab, vis.transform);
                    model.transform.localPosition = Vector3.zero;
                    foreach (var col in model.GetComponentsInChildren<Collider>()) Destroy(col);
                    if (r != null) r.enabled = false;
                }
            }
            if (Kind == PartKind.EnergyCrystal && GetComponentInChildren<Light>() == null)
            {
                // Glows in the dark (and gives a carrier away: see the noise tick in Update).
                var lg = new GameObject("CrystalGlow");
                lg.transform.SetParent(transform, false);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.color = c; l.range = 7f; l.intensity = 1.6f; l.shadows = LightShadows.None;
            }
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

        float fallSpeed;

        void LateUpdate()
        {
            // The carrier's own interact ray must pass through what they hold (the sell spot behind it).
            var col = GetComponent<Collider>();
            var nm = NetworkManager.Singleton;
            if (col != null && nm != null)
            {
                bool localHolds = Lifted && HeldBy(nm.LocalClientId);
                if (col.enabled == localHolds) col.enabled = !localHolds;
            }
            if (Lifted)
            {
                transform.position = HeldPosition();
                fallSpeed = 0f;
                return;
            }
            // Released: drop visibly onto RestPos (the host still decides where it lands). Far jumps (a fuse
            // shattering back to its start, the current taking it) snap instead of sliding across the cave.
            Vector3 target = RestPos.Value;
            Vector3 pos = transform.position;
            var flat = new Vector3(target.x - pos.x, 0f, target.z - pos.z);
            if (flat.magnitude > 4f || pos.y < target.y - 0.05f || pos.y > target.y + 6f)
            {
                transform.position = target;
                fallSpeed = 0f;
                return;
            }
            float dt = Time.deltaTime;
            pos.x = Mathf.MoveTowards(pos.x, target.x, 10f * dt);
            pos.z = Mathf.MoveTowards(pos.z, target.z, 10f * dt);
            if (pos.y > target.y)
            {
                fallSpeed += 22f * dt;
                pos.y = Mathf.Max(target.y, pos.y - fallSpeed * dt);
            }
            else { fallSpeed = 0f; pos.y = target.y; }
            transform.position = pos;
        }

        // ---- Host ----

        void Update()
        {
            if (!IsServer || !IsSpawned || !AnyoneHolds) return;
            if (!ValidateCarriers()) return;
            if (Kind == PartKind.EnergyCrystal && Lifted)
            {
                glowNoiseTimer += Time.deltaTime;
                if (glowNoiseTimer >= 3f) { glowNoiseTimer = 0f; NoiseEvents.Emit(transform.position, 8f); }
            }
            if (Lifted && !IsCollectible && Elevator.IsOnPad(transform.position)) Deliver();
            // A carrier who wades into deep water loses the part to the current: it floats back to where it started (GDD floor 3).
            if (Lifted && CarrierA.Value != None)
            {
                var t = PlayerTransform(CarrierA.Value);
                if (t != null && WaterZone.IsDeepAt(t.position)) ServerDropNow(true);
            }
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
            if (badA || badB) { ServerDropNow(true); return false; }
            return true;
        }

        static bool CarrierOk(ulong id, Transform t)
        {
            if (t == null) return false;
            var h = t.GetComponent<PlayerHealth>();
            return h == null || !h.IsDown;
        }

        /// <summary>Host: put the part on the floor where it is and free the carriers.</summary>
        public void ServerDropNow(bool involuntary = false)
        {
            if (!IsServer) return;
            var carriers = new List<ulong>();
            if (CarrierA.Value != None) carriers.Add(CarrierA.Value);
            if (CarrierB.Value != None) carriers.Add(CarrierB.Value);
            Vector3 p = Lifted ? HeldPosition() : RestPos.Value;
            CarrierA.Value = None;
            CarrierB.Value = None;
            if (involuntary && IsCollectible) ServerWear(carriers);   // dropped by accident: it takes a knock
            if (involuntary && Kind == PartKind.Fuse && !IsCollectible)
            {
                // Fragile: a fuse dropped by accident (downed or dragged away) returns to where it started.
                RestPos.Value = new Vector3(ServerOrigin.x, ServerOrigin.y + Height * 0.5f, ServerOrigin.z);
                foreach (var id in carriers)
                {
                    var po = FindPlayerObject(id);
                    var inter = po != null ? po.GetComponent<PlayerInteractor>() : null;
                    if (inter != null) inter.NoticeRpc("The fuse shattered - a new one is back where it started");
                }
                return;
            }
            float floorY = 0f;
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                floorY = hit.point.y;
                if (Kind == PartKind.CableDrum && hit.normal.y < 0.99f)
                {
                    // A cable drum rolls downhill before it settles.
                    Vector3 dir = Vector3.ProjectOnPlane(Vector3.down, hit.normal).normalized;
                    float dist = 3f;
                    if (Physics.Raycast(p + Vector3.up * 0.5f, dir, out var wall, dist + 0.5f, ~0, QueryTriggerInteraction.Ignore)) dist = Mathf.Max(0f, wall.distance - 0.5f);
                    Vector3 q = p + dir * dist;
                    if (Physics.Raycast(q + Vector3.up * 1.0f, Vector3.down, out var h2, 6f, ~0, QueryTriggerInteraction.Ignore)) { p = q; floorY = h2.point.y; }
                }
            }
            if (WaterZone.IsDeepAt(new Vector3(p.x, floorY, p.z)))
            {
                // Dropped (or rolled) into deep water: the current takes it back to where it started.
                FloatBack(carriers);
                return;
            }
            RestPos.Value = new Vector3(p.x, floorY + Height * 0.5f, p.z);
        }

        /// <summary>Host: the current took the part; it floats back to where it started and the carriers are told.</summary>
        void FloatBack(List<ulong> carriers)
        {
            CarrierA.Value = None;
            CarrierB.Value = None;
            RestPos.Value = new Vector3(ServerOrigin.x, ServerOrigin.y + Height * 0.5f, ServerOrigin.z);
            foreach (var id in carriers)
            {
                var po = FindPlayerObject(id);
                var inter = po != null ? po.GetComponent<PlayerInteractor>() : null;
                if (inter != null) inter.NoticeRpc("The current took it - the part floated back to where it started");
            }
        }

        /// <summary>Host: a carrier was swept away by deep water; whatever they held floats back to its start.</summary>
        public static void ServerFloatAwayFor(ulong clientId)
        {
            foreach (var p in new List<PartItem>(All))
            {
                if (!p.HeldBy(clientId)) continue;
                var carriers = new List<ulong>();
                if (p.CarrierA.Value != None) carriers.Add(p.CarrierA.Value);
                if (p.CarrierB.Value != None) carriers.Add(p.CarrierB.Value);
                p.FloatBack(carriers);
            }
        }

        /// <summary>Host: a lost item takes a knock (a monster hit on the carrier, a hard landing, a drop by accident): a quarter of its value, at most twice.</summary>
        void ServerWear(List<ulong> carriers)
        {
            if (!IsServer || !IsCollectible || Wear.Value >= 2 || Time.time - lastWearTime < 1f) return;
            lastWearTime = Time.time;
            Wear.Value++;
            foreach (var id in carriers)
            {
                var po = FindPlayerObject(id);
                var inter = po != null ? po.GetComponent<PlayerInteractor>() : null;
                if (inter != null) inter.NoticeRpc($"The {Def.Name} took a knock - now worth ${SellPrice}");
            }
        }

        /// <summary>Host: the carrier took damage; whatever lost item they hold takes a knock.</summary>
        public static void ServerWearFor(ulong clientId)
        {
            foreach (var p in All)
                if (p.IsCollectible && p.HeldBy(clientId) && p.Lifted) p.ServerWear(new List<ulong> { clientId });
        }

        public bool ServerTryGrab(ulong clientId)
        {
            if (!IsServer || !IsSpawned) return false;
            foreach (var other in All) if (other.HeldBy(clientId)) return false; // one part at a time
            if (CarrierA.Value == None) { CarrierA.Value = clientId; return true; }
            if (CarriersNeeded == 2 && CarrierB.Value == None && CarrierA.Value != clientId) { CarrierB.Value = clientId; return true; }
            return false;
        }

        public void ServerRelease(ulong clientId, bool involuntary = false)
        {
            if (!IsServer || !HeldBy(clientId)) return;
            ServerDropNow(involuntary);
        }

        public static void ServerReleaseAllFor(ulong clientId)
        {
            foreach (var p in new List<PartItem>(All)) p.ServerRelease(clientId, true);
        }

        void Deliver()
        {
            var ids = new List<ulong>();
            if (CarrierA.Value != None) ids.Add(CarrierA.Value);
            if (CarrierB.Value != None) ids.Add(CarrierB.Value);
            int each = Mathf.Max(1, Units / Mathf.Max(1, ids.Count));
            var prog = CaveProgress.Instance;
            bool counted = prog != null && prog.ServerDeliverPart(Kind, Half.Value);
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
                if (p.HeldBy(clientId) && p.Lifted) return p.IsCollectible ? (p.Def.Longest() >= 0.7f ? 0.55f : p.Size == PartSize.Medium ? 0.7f : 1f) : p.Kind == PartKind.MotorCoil ? 0.5f : p.Size == PartSize.Medium ? 0.6f : p.Size == PartSize.Large ? 0.5f : 1f;
            return 1f;
        }

        /// <summary>The motor coil is too heavy to run with.</summary>
        public static bool BlocksRunFor(ulong clientId)
        {
            foreach (var p in All) if (p.HeldBy(clientId) && p.Lifted && p.Kind == PartKind.MotorCoil) return true;
            return false;
        }

        /// <summary>Ropes need both hands: a carried medium or large part blocks climbing (GDD floor 2).</summary>
        public static bool BlocksRopeFor(ulong clientId)
        {
            foreach (var p in All) if (p.HeldBy(clientId) && p.Lifted && p.Size != PartSize.Small) return true;
            return false;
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
