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
        float lastHitTime = -99f;
        bool rushed;

        public int HitsRemaining => hitsNeeded - HitsTaken.Value;

        void Awake() { visual = transform.Find("Visual"); }

        public override void OnNetworkSpawn()
        {
            HitsTaken.OnValueChanged += OnHitsChanged;
            ApplyVisual(HitsTaken.Value);
        }

        public override void OnNetworkDespawn() { HitsTaken.OnValueChanged -= OnHitsChanged; }

        void OnHitsChanged(int previous, int current) { ApplyVisual(current); }

        void ApplyVisual(int hits)
        {
            if (visual != null) visual.localScale = Vector3.one * (1f - 0.18f * hits);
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
            HitFeedbackRpc(HitsTaken.Value, tooFast);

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
                var pos = new Vector3(transform.position.x, crystalPickupPrefab.transform.position.y, transform.position.z) + offset;
                var go = Instantiate(crystalPickupPrefab, pos, Quaternion.identity);
                var no = go.GetComponent<NetworkObject>();
                no.Spawn(true);
                if (SampleSpawner.Instance != null) SampleSpawner.Instance.Track(no);
            }
        }

        [Rpc(SendTo.Everyone)]
        void HitFeedbackRpc(int hitNumber, bool dull)
        {
            CueAudio.PlayHit(transform.position, hitNumber, dull);
        }
    }
}
