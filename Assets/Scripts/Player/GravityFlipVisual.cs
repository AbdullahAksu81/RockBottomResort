using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Anti-Gravity Foam, seen from outside: while a player's gravity is inverted their body model turns upside down
    /// (rotated 180 degrees about the capsule centre) so it hangs from the ceiling feet-first. Runs on every peer.
    /// </summary>
    public class GravityFlipVisual : MonoBehaviour
    {
        static readonly string[] Names = { "Body", "Avatar" };
        const float CenterY = 0.9f;   // capsule centre above the feet

        PlayerHealth health;
        float flip;
        readonly System.Collections.Generic.List<Transform> parts = new System.Collections.Generic.List<Transform>();
        readonly System.Collections.Generic.List<Vector3> basePos = new System.Collections.Generic.List<Vector3>();
        readonly System.Collections.Generic.List<Quaternion> baseRot = new System.Collections.Generic.List<Quaternion>();
        float nextScan;

        void Awake() { health = GetComponent<PlayerHealth>(); }

        void LateUpdate()
        {
            if (health == null) return;
            if (Time.time >= nextScan) { nextScan = Time.time + 1f; Scan(); }
            float target = health.GravityMult.Value < 0f ? 1f : 0f;
            if (flip == target && target == 0f) return;
            flip = Mathf.MoveTowards(flip, target, 1.6f * Time.deltaTime);
            float k = Mathf.SmoothStep(0f, 1f, flip);
            var spin = Quaternion.Euler(0f, 0f, 180f * k);
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] == null) continue;
                var p = basePos[i];
                parts[i].localPosition = new Vector3(p.x, Mathf.Lerp(p.y, 2f * CenterY - p.y, k), p.z);
                parts[i].localRotation = spin * baseRot[i];
            }
        }

        void Scan()
        {
            foreach (var n in Names)
            {
                var t = transform.Find(n);
                if (t == null || parts.Contains(t)) continue;
                parts.Add(t); basePos.Add(t.localPosition); baseRot.Add(t.localRotation);
            }
        }
    }
}
