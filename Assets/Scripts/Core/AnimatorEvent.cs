using System.Collections;
using System.Collections.Generic;
using RockBottom.Monsters;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// The Animatör (activity host) event, once per cave day at a hidden random time. Most players are pulled into a ring around him
    /// and play "Giant / Dwarf" (Deve-Cüce): on each call stand tall (Giant) or crouch (Dwarf) before the window runs out.
    /// A wrong pose costs a hit that never kills. Leaving the ring for too long kills the player for the rest of the day
    /// (no revive; they wake in the lobby next morning). Everyone else just watches. Host runs the rules; clients draw the ring,
    /// the host character and the call text.
    /// </summary>
    public class AnimatorEvent : NetworkBehaviour
    {
        public static AnimatorEvent Instance { get; private set; }

        // ---- tuning ----
        const float EarliestMinutes = 10.5f * 60f, LatestMinutes = 16.5f * 60f;
        const float ArenaRadius = 8f, LeaveGrace = 4f, HitDamage = 30f;
        const int Rounds = 3, CallsPerRound = 5;
        static readonly float[] Windows = { 1.7f, 1.35f, 1.05f };
        const float ReportSlack = 0.9f;

        // ---- host state ----
        enum Phase { Idle, Intro, Calling, Waiting, Outro }
        Phase phase;
        int armedDay = -1;
        float triggerMinutes;
        bool doneToday;
        float phaseTimer;
        int round, call, seq;
        bool expectCrouch, lastCrouch;
        float judgeAt;
        Vector3 center;
        readonly List<ulong> targets = new List<ulong>();
        readonly HashSet<ulong> reported = new HashSet<ulong>();
        readonly Dictionary<ulong, float> outsideFor = new Dictionary<ulong, float>();
        readonly HashSet<ulong> doomedHere = new HashSet<ulong>();
        System.Random rng = new System.Random();

        // ---- client state ----
        bool active, iAmTarget;
        Vector3 ringCenter;
        GameObject hostGo, ringGo;
        string callText = ""; float callUntil, callShown; bool callCrouch;
        float flashUntil, warnUntil, outsideTimeLeft;
        int pendingSeq = -1; float pendingDeadline; bool pendingCrouch;
        GUIStyle bigStyle, smallStyle;
        const float SlapReach = 1.0f, SlapSpeed = 9f, SlapImpactDelay = 0.32f, SlapRecover = 0.55f;
        readonly Queue<ulong> slapQueue = new Queue<ulong>();
        Coroutine slapCo;
        Vector3 hostHome;

        void Awake() { Instance = this; }

        // =============================== host ===============================

        void Update()
        {
            if (IsServer) ServerUpdate();
            if (active) ClientUpdate();
        }

        void ServerUpdate()
        {
            var clock = DayClock.Instance;
            if (clock == null) return;
            if (clock.Day.Value != armedDay && clock.Started.Value)
            {
                armedDay = clock.Day.Value; doneToday = false;
                triggerMinutes = Mathf.Lerp(EarliestMinutes, LatestMinutes, (float)rng.NextDouble());
                phase = Phase.Idle;
            }
            if (phase == Phase.Idle)
            {
                if (!doneToday && clock.Running && !clock.ElevatorOpen.Value && clock.Minutes.Value >= triggerMinutes) ServerBegin();
                return;
            }

            if (!clock.Running || clock.ElevatorOpen.Value) { ServerEnd(false); return; }
            ServerWatchLeavers();
            if (targets.Count == 0) { ServerEnd(false); return; }

            phaseTimer -= Time.deltaTime;
            switch (phase)
            {
                case Phase.Intro:
                    if (phaseTimer <= 0f) { round = 0; call = 0; ServerNextCall(); }
                    break;
                case Phase.Calling:
                    if (Time.time >= judgeAt) { ServerJudge(); }
                    break;
                case Phase.Waiting:
                    if (phaseTimer <= 0f) ServerNextCall();
                    break;
                case Phase.Outro:
                    if (phaseTimer <= 0f) ServerEnd(true);
                    break;
            }
        }

        /// <summary>Host, dev panel or schedule: start the event now (if two or more... any player is eligible).</summary>
        public bool ServerBegin()
        {
            if (!IsServer || phase != Phase.Idle) return false;
            var pool = new List<PlayerHealth>();
            foreach (var h in FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None))
                if (h.IsSpawned && !h.IsDown) pool.Add(h);
            if (pool.Count == 0) return false;
            foreach (var b in FindObjectsByType<BellboyAI>(FindObjectsSortMode.None)) if (b.IsDragging) return false; // not mid-drag

            for (int i = pool.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = pool[i]; pool[i] = pool[j]; pool[j] = t; }
            int n = Mathf.Max(1, Mathf.CeilToInt(pool.Count * 0.6f)); // most of the group
            targets.Clear(); reported.Clear(); outsideFor.Clear(); doomedHere.Clear();
            for (int i = 0; i < n; i++) targets.Add(pool[i].OwnerClientId);

            center = pool[0].transform.position;
            // Anyone far away is pulled to a spot around the centre.
            int slot = 0;
            ulong mask = 0;
            for (int i = 0; i < n; i++)
            {
                var h = pool[i];
                mask |= 1UL << (int)(h.OwnerClientId & 63);
                if (Vector3.Distance(h.transform.position, center) > ArenaRadius - 2f)
                {
                    float a = (slot++ * 1.7f + 0.6f);
                    Vector3 p = GroundAt(center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.5f, center.y);
                    var fp = h.GetComponent<FirstPersonPlayer>();
                    if (fp != null) fp.TeleportToSpawnRpc(p);
                }
            }
            Vector3 hostPos = GroundAt(center + new Vector3(0, 0, ArenaRadius - 2.5f), center.y);
            phase = Phase.Intro; phaseTimer = 3.5f; doneToday = true;
            BeginRpc(center, hostPos, mask);
            return true;
        }

        static Vector3 GroundAt(Vector3 p, float fallbackY)
        {
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore)) return hit.point + Vector3.up * 0.05f;
            p.y = fallbackY; return p;
        }

        void ServerNextCall()
        {
            call++;
            if (call > CallsPerRound) { round++; call = 1; }
            if (round >= Rounds) { phase = Phase.Outro; phaseTimer = 2.5f; return; }
            // Mostly alternate, sometimes repeat, so people cannot just toggle blindly.
            expectCrouch = rng.NextDouble() < 0.65 ? !lastCrouch : lastCrouch;
            lastCrouch = expectCrouch;
            seq++;
            float w = Windows[Mathf.Clamp(round, 0, Windows.Length - 1)];
            reported.Clear();
            judgeAt = Time.time + w + ReportSlack;
            phase = Phase.Calling;
            CallRpc(seq, expectCrouch, w, round + 1);
        }

        void ServerJudge()
        {
            // A target that did not report in time counts as wrong.
            foreach (ulong id in targets) if (!reported.Contains(id)) ServerPenalise(id);
            phase = Phase.Waiting; phaseTimer = 0.9f + (float)rng.NextDouble() * 0.9f;
        }

        void ServerPenalise(ulong id)
        {
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(id, out var c) || c.PlayerObject == null) return;
            var h = c.PlayerObject.GetComponent<PlayerHealth>();
            if (h == null || h.IsDown) return;
            int dmg = Mathf.Min(Mathf.RoundToInt(HitDamage), h.Health.Value - 1); // never lethal
            if (dmg > 0) h.ServerDamage(dmg);
            HitRpc(id);
        }

        [Rpc(SendTo.Server)]
        void ReportRpc(int forSeq, bool crouching, RpcParams rpcParams = default)
        {
            ulong id = rpcParams.Receive.SenderClientId;
            if (phase != Phase.Calling || forSeq != seq || !targets.Contains(id) || !reported.Add(id)) return;
            if (crouching != expectCrouch) ServerPenalise(id);
        }

        void ServerWatchLeavers()
        {
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                ulong id = targets[i];
                if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(id, out var c) || c.PlayerObject == null) { targets.RemoveAt(i); continue; }
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                if (h == null || h.IsDown) { continue; }
                float d = Vector2.Distance(new Vector2(h.transform.position.x, h.transform.position.z), new Vector2(center.x, center.z));
                if (d <= ArenaRadius + 0.5f) { if (outsideFor.ContainsKey(id)) { outsideFor.Remove(id); OutsideRpc(id, -1f); } continue; }
                float t; outsideFor.TryGetValue(id, out t);
                bool first = t <= 0f;
                t += Time.deltaTime; outsideFor[id] = t;
                if (first || Mathf.FloorToInt(t * 2f) != Mathf.FloorToInt((t - Time.deltaTime) * 2f)) OutsideRpc(id, LeaveGrace - t);
                if (t >= LeaveGrace)
                {
                    h.ServerKillForDay();
                    outsideFor.Remove(id);
                    OutsideRpc(id, -1f);
                    targets.RemoveAt(i);
                }
            }
        }

        void ServerEnd(bool success)
        {
            if (!IsServer) return;
            phase = Phase.Idle;
            if (success)
                foreach (ulong id in targets)
                    if (NetworkManager.Singleton.ConnectedClients.TryGetValue(id, out var c) && c.PlayerObject != null)
                    {
                        var e = c.PlayerObject.GetComponent<PlayerEnergy>(); if (e != null) e.ServerRestore(20f);
                    }
            EndRpc(success);
            targets.Clear();
        }

        // =============================== RPCs ===============================

        [Rpc(SendTo.Everyone)]
        void BeginRpc(Vector3 c, Vector3 hostPos, ulong mask)
        {
            active = true; ringCenter = c; callText = ""; pendingSeq = -1;
            var nm = NetworkManager.Singleton;
            iAmTarget = nm != null && (mask & (1UL << (int)(nm.LocalClientId & 63))) != 0;
            BuildVisuals(c, hostPos);
            Director.Announce(L.T(iAmTarget ? "SURPRISE, dear guests! It is activity time. Stay in the ring." : "Some guests have been chosen for activity time. Do not interrupt."));
            var bell = Sfx.Load("Monsters/Bellboy/bell_double");
            if (bell != null) Sfx.PlayAt(bell, hostPos + Vector3.up * 1.5f, 1f, 1f, 5f, 60f);
        }

        [Rpc(SendTo.Everyone)]
        void CallRpc(int callSeq, bool crouch, float window, int roundNo)
        {
            if (!active) return;
            callCrouch = crouch;
            callText = crouch ? L.T("DWARF!") : L.T("GIANT!");
            callShown = Time.time; callUntil = Time.time + window + 0.5f;
            var clip = Sfx.Load("Monsters/Bellboy/bell_ding");
            if (clip != null && hostGo != null) Sfx.PlayAt(clip, hostGo.transform.position + Vector3.up * 1.5f, 0.8f, crouch ? 0.85f : 1.2f, 5f, 60f);
            if (hostGo != null && slapCo == null) { var a = hostGo.GetComponentInChildren<Animation>(); if (a != null && a["ding"] != null) a.CrossFade("ding", 0.05f); }
            if (iAmTarget) { pendingSeq = callSeq; pendingCrouch = crouch; pendingDeadline = Time.time + window; }
        }

        [Rpc(SendTo.Everyone)]
        void HitRpc(ulong clientId)
        {
            // No visible host (should not happen): old behaviour, instant bonk.
            if (!active || hostGo == null) { SlapImpact(clientId); return; }
            slapQueue.Enqueue(clientId);
            if (slapCo == null) slapCo = StartCoroutine(SlapRoutine());
        }

        void SlapImpact(ulong clientId)
        {
            if (NetworkManager.Singleton != null && clientId == NetworkManager.Singleton.LocalClientId) HurtFx.Bonk();
            var clip = Sfx.Load("Monsters/Bellboy/bell_long");
            if (clip != null && hostGo != null) Sfx.PlayAt(clip, hostGo.transform.position, 0.6f, 0.7f, 5f, 40f);
        }

        static Transform VictimTransform(ulong clientId)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.SpawnManager == null) return null;
            var po = nm.SpawnManager.GetPlayerNetworkObject(clientId);
            return po != null ? po.transform : null;
        }

        static void PlayClip(Animation a, string clip, float fade, bool loop)
        {
            if (a == null || a[clip] == null) return;
            a[clip].wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
            if (!loop) a[clip].time = 0f;
            a.CrossFade(clip, fade);
        }

        void FaceToward(Vector3 dir)
        {
            dir.y = 0f;
            if (hostGo == null || dir.sqrMagnitude < 0.0001f) return;
            hostGo.transform.rotation = Quaternion.Slerp(hostGo.transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        /// <summary>The host walks up to each player who got it wrong, slaps them (impact lands mid-swing), then goes back to his spot.</summary>
        IEnumerator SlapRoutine()
        {
            while (slapQueue.Count > 0 && hostGo != null)
            {
                ulong id = slapQueue.Dequeue();
                var victim = VictimTransform(id);
                var anim = hostGo.GetComponentInChildren<Animation>();
                if (victim != null)
                {
                    PlayClip(anim, "yurume", 0.15f, true);
                    float guard = 4f;
                    while (hostGo != null && victim != null && guard > 0f)
                    {
                        Vector3 to = victim.position - hostGo.transform.position; to.y = 0f;
                        float d = to.magnitude;
                        FaceToward(to);
                        if (d <= SlapReach) break;
                        hostGo.transform.position += to.normalized * Mathf.Min(d - SlapReach, SlapSpeed * Time.deltaTime);
                        guard -= Time.deltaTime;
                        yield return null;
                    }
                }
                if (hostGo == null) break;
                if (victim != null) { float t = 0.2f; while (t > 0f) { FaceToward(victim.position - hostGo.transform.position); t -= Time.deltaTime; yield return null; } }
                anim = hostGo != null ? hostGo.GetComponentInChildren<Animation>() : null;
                PlayClip(anim, anim != null && anim["tokat"] != null ? "tokat" : "ding", 0.06f, false);
                yield return new WaitForSeconds(SlapImpactDelay);
                SlapImpact(id);
                yield return new WaitForSeconds(SlapRecover);
            }
            // back to the spot, facing the ring centre
            if (hostGo != null)
            {
                var anim = hostGo.GetComponentInChildren<Animation>();
                PlayClip(anim, "yurume", 0.15f, true);
                float guard = 5f;
                while (hostGo != null && guard > 0f)
                {
                    Vector3 to = hostHome - hostGo.transform.position; to.y = 0f;
                    float d = to.magnitude;
                    if (d < 0.1f) break;
                    FaceToward(to);
                    hostGo.transform.position += to.normalized * Mathf.Min(d, SlapSpeed * Time.deltaTime);
                    guard -= Time.deltaTime;
                    yield return null;
                }
                if (hostGo != null)
                {
                    float t = 0.4f;
                    while (t > 0f && hostGo != null) { FaceToward(ringCenter - hostGo.transform.position); t -= Time.deltaTime; yield return null; }
                    if (hostGo != null) PlayClip(hostGo.GetComponentInChildren<Animation>(), "idle", 0.2f, true);
                }
            }
            slapCo = null;
        }

        [Rpc(SendTo.Everyone)]
        void OutsideRpc(ulong clientId, float secondsLeft)
        {
            if (NetworkManager.Singleton == null || clientId != NetworkManager.Singleton.LocalClientId) return;
            outsideTimeLeft = secondsLeft; warnUntil = secondsLeft > 0f ? Time.time + 0.8f : 0f;
        }

        [Rpc(SendTo.Everyone)]
        void EndRpc(bool success)
        {
            if (!active) return;
            if (slapCo != null) { StopCoroutine(slapCo); slapCo = null; }
            slapQueue.Clear();
            if (success) Director.Announce(L.T(iAmTarget ? "Splendid! Energy for the participants. Mr. Vale is almost proud." : "Activity time is over. Enjoy your stay. Indefinitely."));
            active = false; callText = ""; pendingSeq = -1;
            if (hostGo != null) Destroy(hostGo);
            if (ringGo != null) Destroy(ringGo);
        }

        // =============================== client ===============================

        void BuildVisuals(Vector3 c, Vector3 hostPos)
        {
            if (hostGo != null) Destroy(hostGo);
            if (ringGo != null) Destroy(ringGo);
            hostGo = new GameObject("AnimatorHost");
            hostGo.transform.position = hostPos;
            hostHome = hostPos;
            if (slapCo != null) { StopCoroutine(slapCo); slapCo = null; }
            slapQueue.Clear();
            Vector3 look = c - hostPos; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) hostGo.transform.rotation = Quaternion.LookRotation(look);
            var model = ModelVisual.AttachBare(hostGo.transform, "Monsters/AnimatorModel", Vector3.zero);
            var a = hostGo.GetComponentInChildren<Animation>();
            if (a != null && a["idle"] != null) { a["idle"].wrapMode = WrapMode.Loop; a.Play("idle"); }

            ringGo = new GameObject("AnimatorRing");
            var lr = ringGo.AddComponent<LineRenderer>();
            const int N = 72;
            lr.positionCount = N; lr.loop = true; lr.widthMultiplier = 0.12f; lr.useWorldSpace = true;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = lr.endColor = new Color(1f, 0.82f, 0.25f, 0.9f);
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)N * Mathf.PI * 2f;
                lr.SetPosition(i, GroundAt(c + new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * ArenaRadius, c.y) + Vector3.up * 0.08f);
            }
        }

        void ClientUpdate()
        {
            if (!iAmTarget || pendingSeq < 0 || Time.time < pendingDeadline) return;
            var nm = NetworkManager.Singleton;
            var po = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
            var fp = po != null ? po.GetComponent<FirstPersonPlayer>() : null;
            bool crouching = fp != null && fp.IsCrouching;
            int s = pendingSeq; pendingSeq = -1;
            ReportRpc(s, crouching);
        }

        void OnGUI()
        {
            if (!active && Time.time > flashUntil) return;
            if (bigStyle == null)
            {
                bigStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                smallStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            float w = Screen.width, h = Screen.height;
            if (Time.time < flashUntil)
            {
                var old = GUI.color; GUI.color = new Color(1f, 0.1f, 0.1f, 0.35f * (flashUntil - Time.time) / 0.5f);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); GUI.color = old;
            }
            if (!active) return;
            if (Time.time < callUntil && !string.IsNullOrEmpty(callText))
            {
                bigStyle.fontSize = Mathf.RoundToInt(h * 0.11f);
                var old = GUI.color;
                GUI.color = new Color(0, 0, 0, 0.6f); GUI.Label(new Rect(3, h * 0.22f + 3, w, h * 0.16f), callText, bigStyle);
                GUI.color = callCrouch ? new Color(0.5f, 0.85f, 1f) : new Color(1f, 0.85f, 0.3f);
                GUI.Label(new Rect(0, h * 0.22f, w, h * 0.16f), callText, bigStyle);
                GUI.color = old;
                if (iAmTarget)
                {
                    smallStyle.fontSize = Mathf.RoundToInt(h * 0.03f);
                    GUI.Label(new Rect(0, h * 0.37f, w, h * 0.05f), callCrouch ? L.T("Crouch!  (C / Ctrl)") : L.T("Stand tall!"), smallStyle);
                }
            }
            if (iAmTarget && Time.time < warnUntil)
            {
                smallStyle.fontSize = Mathf.RoundToInt(h * 0.04f);
                var old = GUI.color; GUI.color = new Color(1f, 0.25f, 0.2f);
                GUI.Label(new Rect(0, h * 0.62f, w, h * 0.07f), L.F("GET BACK IN THE RING!  {0}", Mathf.Max(0, Mathf.CeilToInt(outsideTimeLeft))), smallStyle);
                GUI.color = old;
            }
            if (!iAmTarget)
            {
                smallStyle.fontSize = Mathf.RoundToInt(h * 0.028f);
                GUI.Label(new Rect(0, h * 0.12f, w, h * 0.05f), L.T("Activity time. Watch, and do not interrupt."), smallStyle);
            }
        }
    }
}
