using RockBottom.Core;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Minable crystal cluster (GDD 3.1 / 3.11). Three pickaxe hits break it.
    /// Hits spaced at least cleanHitInterval apart keep the crystals intact (2 drops); rushing cracks them (1 drop).
    /// Hit pitch rises with each hit and rushed hits sound dull, so the rhythm is readable.
    /// </summary>
    public class CrystalCluster : NetworkBehaviour
    {
        [SerializeField] GameObject crystalPickupPrefab;
        int hitsNeeded => Balance.P.crystalHitsNeeded;
        float cleanHitInterval => Balance.P.crystalCleanHitInterval;

        public NetworkVariable<int> HitsTaken = new NetworkVariable<int>(0);

        Transform visual;
        Vector3 visualBasePos;
        float punch; // 1 right after a hit, fades out: shakes and squashes the cluster
        float lastHitTime = -99f;
        bool rushed;

        public int HitsRemaining => hitsNeeded - HitsTaken.Value;

        void Awake()
        {
            visual = transform.Find("Visual");
            if (visual != null) visualBasePos = visual.localPosition;
        }

        void Update()
        {
            if (visual == null || punch <= 0f) return;
            punch = Mathf.Max(0f, punch - Time.deltaTime * 3.5f);
            // Shake only: the cluster keeps its size until the last hit breaks it.
            visual.localPosition = punch > 0f ? visualBasePos + Random.insideUnitSphere * (0.07f * punch) : visualBasePos;
        }

        public override void OnNetworkSpawn()
        {
            HitsTaken.OnValueChanged += OnHitsChanged;
            // Real model (4 shapes, picked by id) replaces the placeholder shards; it shrinks with the "Visual" container.
            if (visual != null) ModelVisual.Replace(visual, "NatureModels/CrystalBig_" + (int)(NetworkObjectId % 4), "Shard");
            ApplyVisual(HitsTaken.Value);
        }

        public override void OnNetworkDespawn() { HitsTaken.OnValueChanged -= OnHitsChanged; }

        void OnHitsChanged(int previous, int current) { ApplyVisual(current); }

        void ApplyVisual(int hits)
        {
            // (no shrinking per hit: the shake in Update and the flying chips show the damage)
        }

        /// <summary>Host only: one validated pickaxe hit.</summary>
        public void ServerHit()
        {
            if (!IsServer || HitsTaken.Value >= hitsNeeded) return;

            float now = Time.time;
            bool tooFast = HitsTaken.Value > 0 && (now - lastHitTime) < cleanHitInterval;
            if (tooFast) rushed = true;
            lastHitTime = now;

            HitsTaken.Value++;
            HitFeedbackRpc(HitsTaken.Value, tooFast, HitsTaken.Value >= hitsNeeded);

            if (HitsTaken.Value >= hitsNeeded)
            {
                Drop(rushed ? 1 : 2);
                NetworkObject.Despawn(true);
            }
        }

        void Drop(int count)
        {
            if (crystalPickupPrefab == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f));
                float x = transform.position.x + offset.x, z = transform.position.z + offset.z;
                var pos = new Vector3(x, GroundY(new Vector3(x, transform.position.y, z)) + crystalPickupPrefab.transform.position.y, z);
                var go = Instantiate(crystalPickupPrefab, pos, Quaternion.identity);
                var no = go.GetComponent<NetworkObject>();
                no.Spawn(true);
                if (SampleSpawner.Instance != null) SampleSpawner.Instance.Track(no);
            }
        }

        /// <summary>Floor height under a point on a (multi-level) cave floor; the cluster's own height if nothing is found.</summary>
        float GroundY(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 0.6f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            foreach (var h in hits)
            {
                var col = h.collider; // the cave shell sits under a networked root, so filter by what the collider is instead
                if (col is CharacterController || col.attachedRigidbody != null || col.transform.IsChildOf(transform)) continue; // players, items, the cluster itself
                if (h.point.y > best) best = h.point.y;
            }
            return best > float.MinValue ? best : p.y - 0.4f;
        }

        [Rpc(SendTo.Everyone)]
        void HitFeedbackRpc(int hitNumber, bool dull, bool last)
        {
            CueAudio.PlayHit(transform.position, hitNumber, dull);
            punch = 1f;
            // Chips fly off on every hit; the final blow bursts the whole cluster.
            FlyingShard.Burst(transform.position + Vector3.up * 0.5f, last ? 14 : (dull ? 3 : 6), last ? 1.4f : 1.1f);
        }
    }
}
