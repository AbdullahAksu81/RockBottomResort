using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>Feeds the Hazmat Animator from what the player body is doing (works for local and remote players: speed is measured from movement).</summary>
    public class HazmatAnimDriver : MonoBehaviour
    {
        Animator anim;
        Transform body;
        FirstPersonPlayer fp;
        CharacterController cc;
        PlayerHealth health;
        Vector3 lastPos;
        float speed, lastHealth = -1f;
        bool wasGrounded = true;
        public int Dance;   // 0 = none, 1..3 = dance clip (set by e.g. the Disco Eye hypnosis)

        void Start()
        {
            var ccp = GetComponentInParent<CharacterController>(); body = ccp != null ? ccp.transform : transform.parent;
            anim = GetComponentInChildren<Animator>(true);
            if (anim == null) { enabled = false; return; }
            var ctrl = Resources.Load<RuntimeAnimatorController>("Avatar/HazmatAnimator");
            if (ctrl == null) { enabled = false; return; }
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            fp = body.GetComponent<FirstPersonPlayer>();
            cc = body.GetComponent<CharacterController>();
            health = body.GetComponent<PlayerHealth>();
            lastPos = body.position;
        }

        void Update()
        {
            if (anim == null || body == null) return;
            var d = body.position - lastPos; lastPos = body.position;
            d.y = 0f;
            float inst = Time.deltaTime > 0f ? d.magnitude / Time.deltaTime : 0f;
            if (inst > 20f) inst = 0f;   // teleport
            speed = Mathf.Lerp(speed, inst, 12f * Time.deltaTime);
            if (hold == "Walk") speed = 4f; else if (hold == "Run") speed = 6.5f; else if (hold == "Crouch") speed = 0f;
            anim.SetFloat("Speed", speed);
            anim.SetBool("Crouch", hold == "Crouch" || (fp != null && fp.IsCrouching));
            bool grounded = cc == null || cc.isGrounded || Physics.Raycast(body.position + Vector3.up * 0.1f, Vector3.down, 0.35f);
            if (wasGrounded && !grounded && fp != null) anim.SetTrigger("Jump");
            wasGrounded = grounded;
            anim.SetBool("Grounded", grounded && hold != "Fall");
            anim.SetBool("Down", hold == "Die" || (health != null && health.IsDown));
            int dance = Dance;
            if (dance == 0 && health != null && health.Hypnotized.Value) dance = 1 + (int)(health.OwnerClientId % 3);   // hypnotised by a Disco Eye: dances
            anim.SetInteger("Dance", dance);
            if (health != null)
            {
                float h = health.Health.Value;
                if (lastHealth >= 0f && h < lastHealth && h > 0f) anim.SetTrigger("Hit");
                lastHealth = h;
            }
        }

        /// <summary>Test helper: jump straight to a named state.</summary>
        string hold = "";
        public void Force(string state)
        {
            if (anim == null) return;
            hold = state == "Locomotion" ? "" : state;
            Dance = state.StartsWith("Dance") ? state[5] - '0' : 0;
            if (state == "Walk" || state == "Run") { hold = state; state = "Locomotion"; }
            if (state == "Locomotion" && hold == "") anim.CrossFade("Locomotion", 0.05f, 0);
            else if (!state.StartsWith("Dance")) anim.CrossFade(state, 0.05f, 0);
        }
        public string DebugLine()
        {
            if (anim == null) return "no animator";
            var st = anim.GetCurrentAnimatorStateInfo(0);
            var ci = anim.GetCurrentAnimatorClipInfo(0);
            string clip = ci.Length > 0 ? ci[0].clip.name : "-";
            return "hold=" + (hold == "" ? "-" : hold) + " dance=" + Dance + " clip=" + clip + (anim.IsInTransition(0) ? " (blending)" : "") + " speed=" + speed.ToString("F1");
        }
        public void Trigger(string name) { if (anim != null) anim.SetTrigger(name); }

        public void PlaySwing() { if (anim != null) anim.SetTrigger("Swing"); }
    }
}
