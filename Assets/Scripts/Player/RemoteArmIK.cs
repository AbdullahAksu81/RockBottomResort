using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Third-person hand for other players and dummies. Puts a "HandSocket" under the right-hand bone (items held in the fist hang on it, so they
    /// follow every animation), bends the elbow a little while something is held (let go while the upper body plays Swing / Hit) and curls the
    /// index finger and thumb round the grip. No IK: the arm keeps its animation, nothing twists the wrist. Sits on the avatar's Animator object.
    /// Socket axes: +Y thumb side (a shaft leaves the fist this way), +Z wrist to knuckles (the way a chop moves), +X back of the hand.
    /// </summary>
    public class RemoteArmIK : MonoBehaviour
    {
        /// <summary>Elbow bend while holding (degrees; the forearm comes forward from the hanging arm).</summary>
        public static float BendDeg = 40f;
        /// <summary>Forearm twist while holding (degrees, thumb turns up so a shaft can point forward and up), split between forearm and hand.</summary>
        public static float TwistDeg = -70f, TwistHandShare = 0.4f;
        /// <summary>Fist centre: share of the wrist-to-knuckle length, and how far below the palm (metres).</summary>
        public static float GripAlong = 0.85f, GripDepth = 0.035f;
        /// <summary>Finger curl while holding (degrees per joint) and thumb curl. This glove has only index and thumb bones.</summary>
        public static float FingerDeg = 85f, ThumbDeg = 50f;

        public bool Holding;
        public Transform Socket { get; private set; }

        Animator anim;
        Transform hand, fore, body;
        readonly Transform[] fing = new Transform[3];
        readonly Quaternion[] fingBind = new Quaternion[3];
        readonly Transform[] thumb = new Transform[3];
        readonly Quaternion[] thumbBind = new Quaternion[3];
        Vector3 curlAxisL, thumbAxisL;
        float w, curl;
        bool ready;

        static Transform Find(Transform root, string name) { foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; return null; }

        void Awake()
        {
            anim = GetComponent<Animator>();
            hand = Find(transform, "mixamorig:RightHand");
            fore = Find(transform, "mixamorig:RightForeArm");
            if (anim == null || hand == null || fore == null) { enabled = false; return; }
            var cc = GetComponentInParent<CharacterController>();
            body = cc != null ? cc.transform : transform;
            for (int j = 0; j < 3; j++)
            {
                var t = Find(transform, "mixamorig:RightHandIndex" + (j + 1)); fing[j] = t; if (t != null) fingBind[j] = t.localRotation;
                var u = Find(transform, "mixamorig:RightHandThumb" + (j + 1)); thumb[j] = u; if (u != null) thumbBind[j] = u.localRotation;
            }
            if (fing[0] == null || fing[1] == null || thumb[0] == null || thumb[2] == null) { enabled = false; return; }
            // hand frame from the child bones (their offsets from the hand do not change with animation)
            Vector3 f = (fing[0].position - hand.position);
            float handLen = f.magnitude; f /= handLen;
            Vector3 s = Vector3.ProjectOnPlane(thumb[0].position - hand.position, f).normalized;   // thumb side
            Vector3 p = Vector3.Cross(f, s).normalized;                                         // palm normal (right hand)
            Socket = new GameObject("HandSocket").transform;
            Socket.SetPositionAndRotation(hand.position + f * (GripAlong * handLen) + p * GripDepth, Quaternion.LookRotation(f, s));
            Socket.SetParent(hand, true);
            // curl axes, kept in hand space
            Vector3 curl0 = Vector3.Cross(f, p).normalized;                                     // positive angle closes the fingers
            Vector3 d0 = (thumb[2].position - thumb[0].position).normalized;
            Vector3 target = fing[1].position + p * (0.3f * handLen);
            Vector3 thumb0 = Vector3.Cross(d0, target - thumb[2].position).normalized;
            curlAxisL = hand.InverseTransformDirection(curl0); thumbAxisL = hand.InverseTransformDirection(thumb0);
            ready = true;
        }

        /// <summary>The upper-body Swing / Hit clip is playing (or starting): the animation owns the arm.</summary>
        bool Swinging
        {
            get
            {
                if (anim.layerCount < 2) return false;
                var st = anim.GetCurrentAnimatorStateInfo(1);
                if (st.IsName("Swing") || st.IsName("Hit")) return true;
                if (anim.IsInTransition(1)) { var nx = anim.GetNextAnimatorStateInfo(1); return nx.IsName("Swing") || nx.IsName("Hit"); }
                return false;
            }
        }

        void LateUpdate()
        {
            if (!ready) return;
            float dt = Time.deltaTime;
            w = Mathf.MoveTowards(w, Holding && !Swinging ? 1f : 0f, 5f * dt);
            if (w > 0.001f)
            {
                fore.rotation = Quaternion.AngleAxis(-BendDeg * w, body.right) * fore.rotation;   // forearm forward, on top of the animation
                Vector3 axis = (hand.position - fore.position).normalized;                       // forearm length
                fore.rotation = Quaternion.AngleAxis(TwistDeg * (1f - TwistHandShare) * w, axis) * fore.rotation;
                hand.rotation = Quaternion.AngleAxis(TwistDeg * TwistHandShare * w, axis) * hand.rotation;
            }
            curl = Mathf.MoveTowards(curl, Holding ? 1f : 0f, 6f * dt);
            if (curl <= 0.001f) return;
            Vector3 axisF = hand.rotation * curlAxisL, axisT = hand.rotation * thumbAxisL;
            for (int i = 0; i < 3; i++)
            {
                var t = fing[i]; if (t != null) t.rotation = Quaternion.AngleAxis(curl * FingerDeg, axisF) * (t.parent.rotation * fingBind[i]);
                var u = thumb[i]; if (u != null) u.rotation = Quaternion.AngleAxis(curl * ThumbDeg, axisT) * (u.parent.rotation * thumbBind[i]);
            }
        }
    }
}
