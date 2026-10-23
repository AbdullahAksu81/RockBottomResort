using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Plays the Blockbench spider clips on the model (legacy Animation): yurume (walk, loop), saldirma (bite, once),
    /// olme (death, holds the last pose). Runs on every machine: walking comes from how far the model moved (the host moves
    /// the spider, clients see the synced transform); bite and death are triggered by RPCs from SpiderAI.
    /// </summary>
    [RequireComponent(typeof(Animation))]
    public class SpiderVisual : MonoBehaviour
    {
        public const string Walk = "yurume", Attack = "saldirma", Die = "olme";

        [SerializeField] float walkReferenceSpeed = 2.2f; // m/s at which the walk clip plays at normal speed
        [SerializeField] float deathSpeed = 2.2f;         // the death clip plays this much faster than authored

        Animation anim;
        Vector3 lastPos;
        float speed, attackUntil;
        bool dead, stopping;
        float lastNorm;

        void Awake()
        {
            anim = GetComponent<Animation>();
            Wrap(Walk, WrapMode.Loop); Wrap(Attack, WrapMode.Once); Wrap(Die, WrapMode.ClampForever);
            anim.playAutomatically = false;
            lastPos = transform.position;
        }

        void Wrap(string clip, WrapMode mode) { var s = anim[clip]; if (s != null) s.wrapMode = mode; }

        void OnEnable() { lastPos = transform.position; }

        void Update()
        {
            if (anim == null || dead) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 d = transform.position - lastPos; d.y = 0f;
            lastPos = transform.position;
            speed = Mathf.Lerp(speed, d.magnitude / dt, 10f * dt);
            if (Time.time < attackUntil) return;

            var walk = anim[Walk];
            if (walk == null) return;
            if (speed > 0.2f)
            {
                stopping = false;
                if (!anim.IsPlaying(Walk)) anim.CrossFade(Walk, 0.12f);
                walk.speed = Mathf.Clamp(speed / walkReferenceSpeed, 0.6f, 2.4f);
            }
            else if (anim.IsPlaying(Walk))
            {
                // Finish the stride, then freeze on the rest pose (frame 0 of the clip is the rest pose).
                float n = walk.normalizedTime % 1f;
                if (!stopping) { stopping = true; walk.speed = 1.2f; lastNorm = n; }
                else if (n < lastNorm || walk.speed == 0f) { walk.time = 0f; walk.speed = 0f; }
                lastNorm = n;
            }
            else if (!anim.isPlaying) { anim.Play(Walk); walk.time = 0f; walk.speed = 0f; }
        }

        public void PlayAttack()
        {
            if (anim == null || dead || anim[Attack] == null) return;
            anim.CrossFade(Attack, 0.05f);
            attackUntil = Time.time + anim[Attack].length;
            stopping = false;
        }

        public void PlayDeath()
        {
            if (anim == null || dead || anim[Die] == null) return;
            dead = true;
            anim[Die].speed = deathSpeed;
            anim.CrossFade(Die, 0.06f);
        }

        public float DeathLength => (anim != null && anim[Die] != null ? anim[Die].length : 1.2f) / Mathf.Max(0.1f, deathSpeed);
        public float AttackLength => anim != null && anim[Attack] != null ? anim[Attack].length : 1f;
    }
}
