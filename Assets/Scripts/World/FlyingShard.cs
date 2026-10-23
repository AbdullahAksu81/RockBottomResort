using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Local-only debris: a small crystal shard (real CrystalShard model) that flies off a struck cluster, bounces once or
    /// twice on the cave floor and shrinks away. No networking, no collider, gone in about a second.
    /// </summary>
    public class FlyingShard : MonoBehaviour
    {
        Vector3 vel, spin;
        float life, age, baseScale;

        public static void Burst(Vector3 pos, int count, float power)
        {
            for (int i = 0; i < count; i++)
            {
                var prefab = Resources.Load<GameObject>("NatureModels/CrystalShard_" + Random.Range(0, 4));
                if (prefab == null) return;
                var go = Instantiate(prefab, pos + Random.insideUnitSphere * 0.2f, Random.rotation);
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
                var s = go.AddComponent<FlyingShard>();
                s.baseScale = Random.Range(0.35f, 0.7f);
                go.transform.localScale = Vector3.one * s.baseScale;
                Vector3 side = Random.onUnitSphere; side.y = 0f;
                s.vel = (side.normalized * Random.Range(1.2f, 2.8f) + Vector3.up * Random.Range(1.8f, 3.8f)) * power;
                s.spin = Random.onUnitSphere * Random.Range(240f, 600f);
                s.life = Random.Range(0.8f, 1.2f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age >= life) { Destroy(gameObject); return; }
            vel.y -= 9.8f * dt;
            Vector3 step = vel * dt;
            float len = step.magnitude;
            if (len > 0.0001f && Physics.Raycast(transform.position, step / len, out var hit, len + 0.04f, ~0, QueryTriggerInteraction.Ignore)
                && !(hit.collider is CharacterController) && hit.collider.attachedRigidbody == null)
            {
                vel = Vector3.Reflect(vel, hit.normal) * 0.35f;
                spin *= 0.5f;
                transform.position = hit.point + hit.normal * 0.03f;
            }
            else transform.position += step;
            transform.Rotate(spin * dt, Space.World);
            float fade = Mathf.Clamp01((life - age) / (life * 0.35f));
            transform.localScale = Vector3.one * baseScale * fade;
        }
    }
}
