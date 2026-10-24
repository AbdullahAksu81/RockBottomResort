using System.Collections.Generic;
using RockBottom.Core;
using RockBottom.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Sahte Misafir (Monsters.md #8). Co-op only (needs at least 2 players: a target and a player to copy).
    /// It walks up to a player looking exactly like another player, but wears a back number nobody has. It stands near the target like a normal guest and
    /// hits (30 hp) when the target turns their back; a target who keeps staring at it is attacked anyway after a while.
    /// One pickaxe hit removes the head (black smoke and two glowing eyes) and it stops pretending: it rushes the target openly. A second hit kills it.
    /// Host runs the AI; every peer builds the copied look from the synced values.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FakeGuestAI : NetworkBehaviour, IMeleeTarget
    {
        const string Id = "fakeguest";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterMonster()
        {
            MonsterRegistry.Register(Id, "Fake Guest",
                () => Object.FindObjectsByType<FakeGuestAI>(FindObjectsSortMode.None).Length,
                p =>
                {
                    if (Roster.All().Count < 2) { Debug.LogWarning("[FakeGuest] needs at least 2 players (host + one more, a dummy counts)"); return; }
                    MonsterSpawn.Spawn("Monsters/FakeGuestNet", p);
                }, false);
        }

        // ---- synced look ----
        readonly NetworkVariable<FixedString32Bytes> copyName = new NetworkVariable<FixedString32Bytes>();
        readonly NetworkVariable<byte> copySuit = new NetworkVariable<byte>(1), copyHat = new NetworkVariable<byte>(5), fakeNumber = new NetworkVariable<byte>(9);
        readonly NetworkVariable<bool> headless = new NetworkVariable<bool>(false);

        const float WalkSpeed = 3.8f, StrikeSpeed = 5.2f, RevealSpeed = 5.8f;
        const int Damage = 30;
        const float StandOff = 2.6f, HitReach = 1.7f;

        public bool CanBeHit => IsSpawned && !dead;
        public float HitFeedbackPower => 1f;

        // ---- host ----
        PlayerHealth target;
        float commitUntil, hitCooldown, windup = -1f, stareTime, retargetTimer, aloneTimer;
        bool dead;
        Vector3 moveDir;

        // ---- visuals ----
        GameObject avatar;
        FakeGuestVisual visual;
        HazmatAnimDriver driver;
        TextMesh tag;
        Camera viewCam;

        public override void OnNetworkSpawn()
        {
            copyName.OnValueChanged += (a, b) => Rebuild();
            headless.OnValueChanged += (a, b) => { if (visual != null) visual.SetHeadless(b); };
            if (IsServer) ServerSetup();
            Rebuild();
        }

        void ServerSetup()
        {
            var all = Roster.All();
            if (all.Count < 2) { Invoke(nameof(Despawn), 0.1f); return; }
            // target: the player closest to where the guest appeared; source of the look: any other player
            Roster.Entry best = all[0]; float bd = float.MaxValue;
            foreach (var e in all) { float d = (e.PlayerObject.transform.position - transform.position).sqrMagnitude; if (d < bd) { bd = d; best = e; } }
            var others = all.FindAll(e => e.ClientId != best.ClientId);
            var src = others[Random.Range(0, others.Count)];
            target = best.PlayerObject.GetComponent<PlayerHealth>();

            var look = new AvatarLook { name = "Dummy", suit = 1, hat = 5 };
            var ap = src.PlayerObject.GetComponent<PlayerAppearance>();
            if (ap != null) look = ap.CurrentLook();
            copyName.Value = new FixedString32Bytes(look.name);
            copySuit.Value = (byte)look.suit; copyHat.Value = (byte)look.hat;

            // a back number nobody (in this session) wears
            var used = new HashSet<int>();
            foreach (var e in all) if (e.ClientId < 1000) used.Add(PlayerAppearance.NumberOf(e.ClientId));
            var free = new List<int>();
            for (int n = 1; n <= 9; n++) if (!used.Contains(n)) free.Add(n);
            int wrong = free.Count > 0 ? free[Random.Range(0, free.Count)] : (src.ClientId < 1000 ? PlayerAppearance.NumberOf(src.ClientId) % 9 + 1 : 7);
            fakeNumber.Value = (byte)wrong;
        }

        void Despawn() { if (IsSpawned) NetworkObject.Despawn(true); }

        // ================= host AI =================

        void Update()
        {
            if (!IsServer || !IsSpawned || dead) return;
            float dt = Time.deltaTime;
            hitCooldown -= dt;

            var all = Roster.All();
            if (all.Count < 2) { aloneTimer += dt; if (aloneTimer > 3f) Die(false); return; }
            aloneTimer = 0f;

            retargetTimer -= dt;
            if (target == null || target.IsDown || !target.IsSpawned || retargetTimer <= 0f && NeedsNewTarget())
            {
                retargetTimer = 1f;
                if (target == null || target.IsDown || !target.IsSpawned) PickTarget(all);
            }
            if (target == null) return;

            Vector3 tp = target.transform.position;
            Vector3 flat = tp - transform.position; flat.y = 0f;
            float dist = flat.magnitude;
            bool revealed = headless.Value;
            bool seen = IsSeenBy(target);

            if (windup >= 0f)
            {   // hit lands after the wind-up, if the target is still close
                windup -= dt;
                Face(flat);
                if (windup < 0f)
                {
                    windup = -1f; hitCooldown = revealed ? 0.9f : 1.2f;
                    if (dist < HitReach + 0.6f) { target.ServerDamage(Damage); HitRpc(); }
                }
                return;
            }

            if (revealed) { Chase(flat, dist, RevealSpeed); return; }

            if (Time.time < commitUntil) { Chase(flat, dist, StrikeSpeed); return; }

            if (dist > StandOff + 0.5f) { Walk(flat, WalkSpeed); stareTime = 0f; return; }

            // close: stand like a normal guest facing the target
            Face(flat);
            if (!seen) { commitUntil = Time.time + 2.6f; return; }   // back turned: go in
            stareTime += dt;
            if (stareTime > 9f) { commitUntil = Time.time + 2.0f; stareTime = 0f; }
        }

        bool NeedsNewTarget() => false;

        void PickTarget(List<Roster.Entry> all)
        {
            float bd = float.MaxValue; target = null;
            foreach (var e in all)
            {
                var h = e.PlayerObject.GetComponent<PlayerHealth>();
                if (h == null || h.IsDown) continue;
                float d = (e.PlayerObject.transform.position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; target = h; }
            }
        }

        /// <summary>The target's body faces this guest (within 65 degrees) with nothing solid between.</summary>
        bool IsSeenBy(PlayerHealth h)
        {
            Vector3 to = transform.position - h.transform.position; to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return true;
            Vector3 fwd = h.transform.forward; fwd.y = 0f;
            if (Vector3.Angle(fwd, to) > 65f) return false;
            Vector3 eye = h.transform.position + Vector3.up * 1.6f, p = transform.position + Vector3.up * 1.2f;
            if (Physics.Linecast(eye, p, out var hit, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<FakeGuestAI>() == this;
            return true;
        }

        void Chase(Vector3 flat, float dist, float speed)
        {
            if (dist > HitReach - 0.2f) Walk(flat, speed);
            else Face(flat);
            if (dist <= HitReach && hitCooldown <= 0f) { windup = 0.35f; SwingRpc(); }
        }

        void Face(Vector3 flat)
        {
            if (flat.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat.normalized), 8f * Time.deltaTime);
        }

        void Walk(Vector3 flat, float speed)
        {
            Vector3 dir = flat.normalized; float step = speed * Time.deltaTime;
            if (Physics.Raycast(transform.position + Vector3.up * 0.6f, dir, out var hit, step + 0.6f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<NetworkObject>() == null)
            { dir = Vector3.ProjectOnPlane(dir, hit.normal).normalized; step *= 0.4f; }
            transform.position += dir * step;
            Face(dir);
            Snap();
        }

        static bool GroundBelow(Vector3 from, float dist, out RaycastHit best)
        {
            best = default; bool found = false; float bd = float.MaxValue;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.GetComponentInParent<NetworkObject>() != null) continue;
                if (h.distance < bd) { bd = h.distance; best = h; found = true; }
            }
            return found;
        }

        void Snap()
        {
            if (GroundBelow(transform.position + Vector3.up * 1.5f, 5f, out var h))
                transform.position = new Vector3(transform.position.x, h.point.y, transform.position.z);
        }

        // ================= being hit =================

        public void ServerMeleeHit(in MeleeHit hit)
        {
            if (!IsServer || dead) return;
            if (!headless.Value)
            {
                headless.Value = true;     // first hit: the head goes, it stops pretending
                windup = -1f; hitCooldown = 0.5f;
                NoiseEvents.Emit(transform.position, 12f);
                HeadPopRpc();
            }
            else Die(true);
        }

        void Die(bool smoke)
        {
            if (dead) return; dead = true;
            DieRpc();
            Invoke(nameof(Despawn), 0.9f);
        }

        // ================= effects / visuals =================

        [Rpc(SendTo.Everyone)]
        void SwingRpc() { if (driver != null) driver.PlaySwing(); }

        [Rpc(SendTo.Everyone)]
        void HitRpc() { Sfx.PlayAt(Sfx.Load("Combat/hit_02"), transform.position, 0.9f, 1f, 4f, 30f); }

        [Rpc(SendTo.Everyone)]
        void HeadPopRpc() { Sfx.PlayAt(Sfx.Load("Combat/hit_02"), transform.position + Vector3.up * 1.6f, 1f, 0.7f, 5f, 40f); }

        [Rpc(SendTo.Everyone)]
        void DieRpc()
        {
            Sfx.PlayAt(Sfx.Load("Combat/rock_land"), transform.position, 0.8f, 0.6f, 4f, 35f);
            if (driver != null) driver.Force("Die");
            if (tag != null) tag.gameObject.SetActive(false);
        }

        void Rebuild()
        {
            if (avatar != null) Destroy(avatar);
            var look = new AvatarLook { name = copyName.Value.ToString(), suit = copySuit.Value, hat = copyHat.Value };
            look.Clamp();
            avatar = RockBottom.Player.AvatarBuilder.Build(look, null, transform);
            driver = avatar.GetComponent<HazmatAnimDriver>();
            var bn = avatar.GetComponent<BackNumber>();
            if (bn != null) bn.Set(fakeNumber.Value, AvatarLook.Suits[look.suit]);
            visual = avatar.GetComponent<FakeGuestVisual>();
            if (visual == null) visual = avatar.AddComponent<FakeGuestVisual>();
            visual.SetHeadless(headless.Value);
            if (tag == null)
            {
                var go = new GameObject("NameTag");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 2.15f, 0f);
                tag = go.AddComponent<TextMesh>();
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null) { tag.font = font; go.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
                tag.anchor = TextAnchor.MiddleCenter; tag.characterSize = 0.06f; tag.fontSize = 48; tag.color = Color.white;
            }
            tag.text = look.name;
        }

        void LateUpdate()
        {
            if (tag == null) return;
            if (viewCam == null)
            {
                var nm = NetworkManager.Singleton;
                var me = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
                if (me != null) viewCam = me.GetComponentInChildren<Camera>();
            }
            if (viewCam != null && !dead)
            {
                tag.transform.rotation = Quaternion.LookRotation(tag.transform.position - viewCam.transform.position);
                // a headless guest has no head to carry a tag
                tag.gameObject.SetActive(!headless.Value && (viewCam.transform.position - tag.transform.position).sqrMagnitude < 35f * 35f);
            }
        }
    }
}
