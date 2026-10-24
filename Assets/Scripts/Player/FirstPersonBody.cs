using UnityEngine;
using UnityEngine.Rendering;

namespace RockBottom.Player
{
    /// <summary>
    /// First person for the owner, Lethal-Company style: the full avatar stays (it only casts shadows, so the player sees no head or torso),
    /// and two separate five-finger arm models (Resources/Avatar/FPArmR + FPArmL) hang under the camera pivot.
    /// Each arm is solved with a two-bone IK to a wrist target; the hand is rotated into a frame (fingers, palm) taken from the grip
    /// and the fingers curl around axes computed from that frame, so no animation clips are needed.
    /// </summary>
    public class FirstPersonBody : MonoBehaviour
    {
        // ---- tuning (static so a test can change them live) ----
        public static float ModelScale = 0.7f;                                        // the arm models are big, gloved cartoon arms
        public static Vector3 ShoulderR = new Vector3(0.22f, -0.38f, 0.08f);          // camera-pivot space; the left one mirrors it
        public static Vector3 RestRight = new Vector3(0.32f, -0.17f, 0.42f);          // wrist targets when nothing is held
        public static Vector3 RestLeft = new Vector3(-0.32f, -0.17f, 0.42f);
        public static float CurlRest = 0.35f, CurlGrip = 1.0f;                        // 0..1 amount of the full fist
        public static float SwingDeg = 0f;   // pendulum amplitude in degrees
        public static float EmptyDrop = 0.07f, BobAmp = 0.035f, BobRun = 1.4f, BobWalkHz = 1.7f, BobRunHz = 2.4f;   // empty hands: arms hang lower and sway with the steps
        public static float TwistShare = 0.6f, MaxBend = 70f;                             // wrist: share of the roll taken by the forearm, max bend in degrees
        public static float FingerDeg = 75f, ThumbDeg = 35f;                          // fist angle of the first finger joint / of each thumb joint
        public static float PalmForward = 0.5f, PalmDepth = 0.01f;                    // where the grip point sits on the hand (fraction of hand length / metres)
        public static Vector3 GripEuler = Vector3.zero;                               // extra rotation of the grip frame (set through SetGrip)

        static readonly string[] FingerNames = { "Index", "Middle", "Ring", "Pinky" };
        static readonly float[] JointMul = { 1.0f, 1.1f, 0.8f };

        class Arm
        {
            public bool right;
            public GameObject go;
            public Transform up, low, hand, index1, middle1, index2, thumb1, thumb3;
            public Transform[] fing = new Transform[12]; public Quaternion[] fingLocal = new Quaternion[12];
            public Transform[] thumb = new Transform[3]; public Quaternion[] thumbLocal = new Quaternion[3];
            public Quaternion bindHand, qbInv;
            public Vector3 fB, pB, curlAxisB, thumbAxisB;
            public float handLen;
            public float amount;
        }

        Transform pivot;
        FirstPersonPlayer fp;
        Arm R, L;
        Vector3 lastPos; float speed, bobPhase, bobBlend;
        Transform gripSource; Vector3 gripPos, gripEuler;
        Transform gripSourceL; Vector3 gripPosL, gripEulerL;   // two-handed tools: where the left hand holds

        public Transform RightHand => R != null ? R.hand : null;
        public Transform LeftHand => L != null ? L.hand : null;
        public bool HasArms => R != null || L != null;

        void Start()
        {
            fp = GetComponentInParent<FirstPersonPlayer>();
            var cam = fp != null ? fp.GetComponentInChildren<Camera>(true) : null;
            pivot = cam != null ? cam.transform.parent : null;
            // the full body only casts shadows
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            R = Build(true); L = Build(false);
        }

        Arm Build(bool right)
        {
            if (pivot == null) return null;
            string side = right ? "R" : "L";
            var pf = Resources.Load<GameObject>("Avatar/FPArm" + side);
            if (pf == null) { Debug.LogWarning("[FirstPersonBody] Resources/Avatar/FPArm" + side + " missing."); return null; }
            var a = new Arm { right = right };
            a.go = Instantiate(pf, pivot); a.go.name = "FPArm" + side;
            a.go.transform.localPosition = Vector3.zero; a.go.transform.localRotation = Quaternion.identity; a.go.transform.localScale = Vector3.one * ModelScale;
            foreach (var r in a.go.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            string s = "." + side;
            a.up = F(a.go, "Arm" + s); a.low = F(a.go, "ForeArm" + s); a.hand = F(a.go, "Hand" + s);
            a.index1 = F(a.go, "Index1" + s); a.index2 = F(a.go, "Index2" + s); a.middle1 = F(a.go, "Middle1" + s);
            for (int f = 0; f < 4; f++) for (int j = 0; j < 3; j++) { var t = F(a.go, FingerNames[f] + (j + 1) + s); a.fing[f * 3 + j] = t; if (t != null) a.fingLocal[f * 3 + j] = t.localRotation; }
            for (int j = 0; j < 3; j++) { var t = F(a.go, "Thumb" + (j + 1) + s); a.thumb[j] = t; if (t != null) a.thumbLocal[j] = t.localRotation; }
            a.thumb1 = a.thumb[0]; a.thumb3 = a.thumb[2];
            if (a.up == null || a.low == null || a.hand == null || a.middle1 == null || a.thumb1 == null) { Debug.LogWarning("[FirstPersonBody] arm bones missing on " + side); return null; }

            // bind frame of the hand: f = fingers, s = towards the thumb, p = palm normal (right hand: p = f x s, left hand: p = -(f x s))
            a.bindHand = a.hand.rotation;
            a.fB = (a.middle1.position - a.hand.position).normalized;
            a.handLen = (a.middle1.position - a.hand.position).magnitude;
            var pinky1 = a.fing[9]; Vector3 sB = Vector3.ProjectOnPlane(a.index1.position - (pinky1 != null ? pinky1.position : a.middle1.position - a.hand.right * 0.1f), a.fB).normalized;   // knuckle line, pinky -> index = thumb side
            a.pB = (right ? 1f : -1f) * Vector3.Cross(a.fB, sB).normalized;
            a.qbInv = Quaternion.Inverse(Quaternion.LookRotation(a.fB, a.pB));
            a.curlAxisB = Vector3.Cross(a.fB, a.pB).normalized;     // positive angle moves the fingers towards the palm
            Vector3 dB = (a.thumb3.position - a.thumb1.position).normalized;
            Vector3 target = (a.index2.position + a.middle1.position) * 0.5f + a.pB * (0.03f * ModelScale);
            a.thumbAxisB = Vector3.Cross(dB, (target - a.thumb3.position)).normalized;

            // shoulder placement
            Vector3 sh = ShoulderR; if (!right) sh.x = -sh.x;
            a.go.transform.position += pivot.TransformPoint(sh) - a.up.position;
            return a;
        }

        void OnDestroy() { if (R != null && R.go != null) Destroy(R.go); if (L != null && L.go != null) Destroy(L.go); }

        public void SetGrip(Transform source, Vector3 localPos, Vector3 localEuler) { gripSource = source; gripPos = localPos; gripEuler = localEuler; }

        /// <summary>Two-handed tool: the left hand holds at this point (the source's Y axis runs along the shaft, its X axis points to the right). Pass null for a free left hand.</summary>
        public void SetGripLeft(Transform source, Vector3 localPos, Vector3 localEuler) { gripSourceL = source; gripPosL = localPos; gripEulerL = localEuler; }

        static Transform F(GameObject root, string n) { foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }

        void LateUpdate()
        {
            if (pivot == null) return;
            bool hold = gripSource != null && gripSource.gameObject.activeInHierarchy;
            float dt = Time.deltaTime;
            // horizontal speed -> step sway (only when the hands are empty)
            Vector3 pos = fp != null ? fp.transform.position : Vector3.zero;
            if (dt > 0f) { Vector3 d = pos - lastPos; d.y = 0f; speed = Mathf.Lerp(speed, d.magnitude / dt, 10f * dt); }
            lastPos = pos;
            float moving = Mathf.Clamp01(speed / 3f), runK = Mathf.Clamp01((speed - 4f) / 3f);
            bobPhase += dt * Mathf.Lerp(BobWalkHz, BobRunHz, runK) * moving * Mathf.PI * 2f;
            bobBlend = Mathf.MoveTowards(bobBlend, hold ? 0f : 1f, 5f * dt);
            float amp = BobAmp * Mathf.Lerp(1f, BobRun, runK) * moving * bobBlend;
            // pendulum: each hand swings on an arc around its shoulder (camera-right axis), the two arms in opposite phase
            float ang = Mathf.Sin(bobPhase) * SwingDeg * Mathf.Lerp(1f, BobRun, runK) * moving * bobBlend;
            Vector3 shR = ShoulderR, shL = new Vector3(-ShoulderR.x, ShoulderR.y, ShoulderR.z);
            Vector3 dropV = new Vector3(0f, -EmptyDrop * bobBlend, 0f);
            Vector3 bobR = shR + Quaternion.Euler(-ang, 0f, 0f) * (RestRight + dropV - shR) - RestRight;
            Vector3 bobL = shL + Quaternion.Euler(ang, 0f, 0f) * (RestLeft + dropV - shL) - RestLeft;
            if (R != null)
            {
                Vector3 target; Quaternion frame;
                if (hold)
                {
                    var g = gripSource.rotation * Quaternion.Euler(gripEuler) * Quaternion.Euler(GripEuler);
                    Vector3 s = g * Vector3.up;                       // thumb towards the head of the tool
                    Vector3 p = Vector3.ProjectOnPlane(g * Vector3.left, s).normalized;   // palm towards the grip
                    Vector3 f = Vector3.Cross(s, p).normalized;       // right hand: f = s x p
                    Vector3 point = gripSource.TransformPoint(gripPos);
                    target = point - f * (PalmForward * R.handLen) - p * PalmDepth;
                    frame = Quaternion.LookRotation(f, p);
                }
                else
                {
                    Vector3 f = (pivot.forward + 0.3f * pivot.up).normalized;
                    Vector3 p = Vector3.ProjectOnPlane(-pivot.right, f).normalized;
                    target = pivot.TransformPoint(RestRight + bobR);
                    frame = Quaternion.LookRotation(f, p);
                }
                Solve(R, target, frame, hold ? CurlGrip : CurlRest, dt);
            }
            if (L != null)
            {
                bool holdL = gripSourceL != null && gripSourceL.gameObject.activeInHierarchy;
                Vector3 target; Quaternion frame;
                if (holdL)
                {
                    // mirror of the right hand: thumb along the shaft, palm towards it (from the left), fingers forward; left hand: f = p x s
                    var g = gripSourceL.rotation * Quaternion.Euler(gripEulerL);
                    Vector3 s = g * Vector3.up;
                    Vector3 p = Vector3.ProjectOnPlane(g * Vector3.right, s).normalized;
                    Vector3 f = Vector3.Cross(p, s).normalized;
                    Vector3 point = gripSourceL.TransformPoint(gripPosL);
                    target = point - f * (PalmForward * L.handLen) - p * PalmDepth;
                    frame = Quaternion.LookRotation(f, p);
                }
                else
                {
                    Vector3 f = (pivot.forward + 0.3f * pivot.up).normalized;
                    Vector3 p = Vector3.ProjectOnPlane(pivot.right, f).normalized;
                    target = pivot.TransformPoint(RestLeft + bobL);
                    frame = Quaternion.LookRotation(f, p);
                }
                Solve(L, target, frame, holdL ? CurlGrip : CurlRest, dt);
            }
        }

        void Solve(Arm a, Vector3 wristTarget, Quaternion frame, float curlTarget, float dt)
        {
            a.amount = Mathf.MoveTowards(a.amount, curlTarget, 6f * dt);
            Ik(a, wristTarget);
            Quaternion handRot = frame * a.qbInv * a.bindHand;
            // spread the wrist roll over the forearm (the sleeve twists instead of the wrist collapsing) and limit the wrist bend
            Vector3 axis = (a.hand.position - a.low.position).normalized;
            Quaternion delta = handRot * Quaternion.Inverse(a.hand.rotation);
            if (delta.w < 0f) { delta.x = -delta.x; delta.y = -delta.y; delta.z = -delta.z; delta.w = -delta.w; }
            float twist = 2f * Mathf.Atan2(Vector3.Dot(new Vector3(delta.x, delta.y, delta.z), axis), delta.w) * Mathf.Rad2Deg;
            if (twist > 180f) twist -= 360f;
            a.low.rotation = Quaternion.AngleAxis(twist * TwistShare, axis) * a.low.rotation;
            handRot = Quaternion.RotateTowards(a.hand.rotation, handRot, MaxBend);
            a.hand.rotation = handRot;
            Quaternion d = handRot * Quaternion.Inverse(a.bindHand);
            Vector3 axisF = d * a.curlAxisB, axisT = d * a.thumbAxisB;
            for (int i = 0; i < 12; i++)
            {
                var t = a.fing[i]; if (t == null) continue;
                float deg = a.amount * FingerDeg * JointMul[i % 3];
                t.rotation = Quaternion.AngleAxis(deg, axisF) * (t.parent.rotation * a.fingLocal[i]);
            }
            for (int i = 0; i < 3; i++)
            {
                var t = a.thumb[i]; if (t == null) continue;
                float deg = a.amount * ThumbDeg * (i == 0 ? 0.85f : (i == 1 ? 1.15f : 1f));
                t.rotation = Quaternion.AngleAxis(deg, axisT) * (t.parent.rotation * a.thumbLocal[i]);
            }
        }

        // analytical two-bone IK: shoulder (up) -> elbow (low) -> wrist (hand)
        void Ik(Arm a, Vector3 target)
        {
            Transform up = a.up, low = a.low, hand = a.hand;
            float side = a.right ? 1f : -1f;
            Vector3 p0 = up.position, b = low.position, c = hand.position;
            float la = (b - p0).magnitude, lb = (c - b).magnitude;
            Vector3 toT = target - p0; float dist = Mathf.Clamp(toT.magnitude, 0.05f, la + lb - 0.005f);
            Vector3 dir = toT.normalized;
            Vector3 hint = pivot.right * side * 0.6f - pivot.up * 0.7f - pivot.forward * 0.2f;   // relative to the camera, so looking up does not spread the elbows
            Vector3 sd = Vector3.Cross(dir, hint); if (sd.sqrMagnitude < 1e-6f) sd = pivot.right; sd.Normalize();
            Vector3 perp = Vector3.Cross(sd, dir).normalized;
            float cosA = Mathf.Clamp((la * la + dist * dist - lb * lb) / (2f * la * dist), -1f, 1f);
            float ang = Mathf.Acos(cosA);
            Vector3 elbow = p0 + dir * (Mathf.Cos(ang) * la) + perp * (Mathf.Sin(ang) * la);
            up.rotation = Quaternion.FromToRotation(b - p0, elbow - p0) * up.rotation;
            b = low.position; c = hand.position;
            Vector3 handTarget = p0 + dir * dist;
            low.rotation = Quaternion.FromToRotation(c - b, handTarget - b) * low.rotation;
        }
    }
}
