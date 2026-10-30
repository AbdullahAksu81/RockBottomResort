using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using RockBottom.Core;
using RockBottom.Monsters;
using RockBottom.World;

namespace RockBottom.Player
{
    /// <summary>
    /// Firing and reloading of the revolver (6 rounds) and the sawn-off (2). The rounds in the gun live in its hotbar slot (<see cref="GearSlot.ammo"/>), the spare rounds in
    /// <see cref="PlayerHotbar.ReserveRevolver"/> / <see cref="PlayerHotbar.ReserveSawnoff"/>. Guns and ammo only come from the slot machines (GDD 3.31).
    /// Left click fires (owner sends the camera ray, the HOST decides everything: cooldown, ammo, hits, damage, noise). An empty gun reloads by itself from the reserve.
    /// Bullets hurt everyone, teammates included (a downed guest can be lifted with a Pill Bottle); monsters take hit points, the older ones (spider, bellboy, crab) are stunned.
    /// Every shot makes noise that draws monsters (NoiseEvents), and plays the muzzle flash and the sound on every screen.
    /// </summary>
    public class PlayerGun : NetworkBehaviour
    {
        /// <summary>Host-written 0..1 progress of a reload in progress (0 = not reloading), for the HUD.</summary>
        public NetworkVariable<float> ReloadProgress = new NetworkVariable<float>(0f);

        PlayerHotbar hotbar; PlayerHealth health; PlayerPickaxe pickaxe; PlayerStats stats; Camera cam;
        float lastLocalFire = -99f, lastServerFire = -99f;
        bool reloading; int reloadSlot; GearKind reloadKind; float reloadStart, reloadEnd;

        public static float Cooldown(GearKind k) => k == GearKind.Sawnoff ? Balance.P.sawnoffCooldown : Balance.P.revolverCooldown;
        public static float ReloadSeconds(GearKind k) => k == GearKind.Sawnoff ? Balance.P.sawnoffReloadSeconds : Balance.P.revolverReloadSeconds;

        void Awake()
        {
            hotbar = GetComponent<PlayerHotbar>(); health = GetComponent<PlayerHealth>();
            pickaxe = GetComponent<PlayerPickaxe>(); stats = GetComponent<PlayerStats>();
        }

        // ---------------- owner: input ----------------

        bool CanAct()
        {
            if (health == null || health.IsDown || health.Frozen.Value || health.Hypnotized.Value) return false;
            if (PartItem.BlocksToolsFor(OwnerClientId)) return false;
            if (RockBottom.UI.DevPanel.Open || RockBottom.UI.PauseMenu.Open || SessionFlow.PlayerBlocked || CaveWrapUp.Active) return false;
            return Cursor.lockState == CursorLockMode.Locked || PlayerPickaxe.DebugIgnoreCursorLock;
        }

        void Update()
        {
            if (IsServer) ServerTick();
            if (!IsOwner || hotbar == null) return;
            var kind = hotbar.SelectedKind;
            if (!Gear.IsGun(kind) || !CanAct()) return;
            if (!PlayerControls.Of(this).PrimaryPressed) return;
            if (Time.time - lastLocalFire < Cooldown(kind)) return;
            lastLocalFire = Time.time;
            int slot = hotbar.Selected.Value;
            if (slot < 0 || slot >= hotbar.Items.Count) return;
            if (ReloadProgress.Value > 0f) return;                                     // busy reloading
            if (hotbar.Items[slot].ammo == 0)
            {
                if (hotbar.Reserve(kind) == 0) CueAudio.PlayGunSfx("dry_click", transform.position + Vector3.up * 1.4f, Balance.P.gunVolume);   // nothing left at all
                return;
            }
            if (cam == null) cam = GetComponentInChildren<Camera>(true);
            if (cam == null) return;
            FireRpc(cam.transform.position, cam.transform.forward);
        }

        // ---------------- host: shot ----------------

        [Rpc(SendTo.Server)]
        void FireRpc(Vector3 origin, Vector3 dir)
        {
            if (hotbar == null || health == null || health.IsDown || reloading) return;
            var kind = hotbar.SelectedKind;
            if (!Gear.IsGun(kind) || dir.sqrMagnitude < 0.5f) return;
            if (Time.time - lastServerFire < Cooldown(kind) * 0.8f) return;
            int slot = hotbar.Selected.Value;
            if (slot < 0 || slot >= hotbar.Items.Count) return;
            var s = hotbar.Items[slot];
            if (s.kind != (byte)kind || s.ammo == 0) return;
            Vector3 eye = transform.position + Vector3.up * 1.5f;
            if (Vector3.Distance(origin, eye) > 3f) origin = eye;                      // the ray starts at the shooter, whatever the client claims
            lastServerFire = Time.time;
            s.ammo--; hotbar.Items[slot] = s;
            ServerShoot(kind, origin, dir.normalized);
            ShotFxRpc((byte)kind);
        }

        static Vector3 Spread(Vector3 fwd, float degrees)
        {
            if (degrees <= 0.01f) return fwd;
            Vector2 r = Random.insideUnitCircle * Mathf.Tan(degrees * Mathf.Deg2Rad);
            return (Quaternion.LookRotation(fwd) * new Vector3(r.x, r.y, 1f)).normalized;
        }

        static Component FindMonster(Collider c)
        {
            var sp = c.GetComponentInParent<SpiderAI>(); if (sp != null && sp.IsSpawned) return sp;
            var bb = c.GetComponentInParent<BellboyAI>(); if (bb != null && bb.IsSpawned) return bb;
            var cr = c.GetComponentInParent<CrabAI>(); if (cr != null && cr.IsSpawned) return cr;
            var t = c.GetComponentInParent<IMeleeTarget>();
            if (t is NetworkBehaviour nb && nb.IsSpawned && t.CanBeHit) return nb;
            return null;
        }

        static bool RaySphere(Vector3 o, Vector3 d, Vector3 c, float r, out float t)
        {
            Vector3 oc = o - c; float b = Vector3.Dot(oc, d), cc = Vector3.Dot(oc, oc) - r * r, disc = b * b - cc;
            t = 0f; if (disc < 0f) return false;
            float sq = Mathf.Sqrt(disc); t = -b - sq; if (t < 0f) t = -b + sq;
            return t >= 0f;
        }

        void ServerShoot(GearKind kind, Vector3 origin, Vector3 fwd)
        {
            var b = Balance.P;
            bool shotgun = kind == GearKind.Sawnoff;
            int pellets = shotgun ? Mathf.Max(1, b.sawnoffPellets) : 1;
            float spread = shotgun ? b.sawnoffSpread : b.revolverSpread, range = shotgun ? b.sawnoffRange : b.revolverRange, noise = shotgun ? b.sawnoffNoise : b.revolverNoise;
            int monsterDmg = shotgun ? b.sawnoffPelletDamage : b.revolverDamage, playerDmg = shotgun ? b.sawnoffPelletPlayerDamage : b.revolverPlayerDamage;
            string weaponId = shotgun ? "sawnoff" : "revolver";
            var monsterHits = new Dictionary<Component, int>();
            var playerHits = new Dictionary<PlayerHealth, int>();
            var players = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
            for (int i = 0; i < pellets; i++)
            {
                Vector3 d = Spread(fwd, spread);
                float stop = range; Component monster = null; PlayerHealth victim = null;
                var hits = Physics.RaycastAll(origin, d, range, ~0, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
                foreach (var h in hits)
                {
                    var c = h.collider;
                    if (c.transform.IsChildOf(transform)) continue;                    // our own body
                    var hitPlayer = c.GetComponentInParent<PlayerHealth>();
                    if (hitPlayer != null)
                    {
                        if (hitPlayer == health || !hitPlayer.IsSpawned || hitPlayer.IsDown) continue;
                        victim = hitPlayer; stop = h.distance; break;
                    }
                    var m = FindMonster(c);
                    if (m != null) { monster = m; stop = h.distance; break; }
                    if (c.GetComponentInParent<IMeleeTarget>() != null) continue;      // a monster that cannot be hit right now: the bullet passes
                    stop = h.distance; break;                                            // wall, floor, crystal...
                }
                // remote guests have no collider (their CharacterController is off): test a few spheres along the body instead
                foreach (var ph in players)
                {
                    if (ph == health || !ph.IsSpawned || ph.IsDown) continue;
                    foreach (float y in new[] { 0.3f, 0.8f, 1.3f, 1.7f })
                        if (RaySphere(origin, d, ph.transform.position + Vector3.up * y, 0.38f, out float t) && t < stop) { stop = t; victim = ph; monster = null; }
                }
                if (victim != null) { playerHits.TryGetValue(victim, out int n); playerHits[victim] = n + playerDmg; }
                else if (monster != null) { monsterHits.TryGetValue(monster, out int n); monsterHits[monster] = n + monsterDmg; }
            }
            foreach (var kv in playerHits) if (kv.Key != null) kv.Key.ServerDamage(kv.Value);
            foreach (var kv in monsterHits)
            {
                var m = kv.Key; if (m == null) continue;
                Vector3 away = m.transform.position - transform.position;
                if (m is SpiderAI sp) sp.ServerStun(b.spiderStunSeconds, away, 1);
                else if (m is BellboyAI bb) bb.ServerStun(b.spiderStunSeconds, away, 1);
                else if (m is CrabAI cr) cr.ServerStun(b.spiderStunSeconds, away, 1);
                else if (m is IMeleeTarget mt && mt.CanBeHit) mt.ServerMeleeHit(new MeleeHit(OwnerClientId, transform.position, kv.Value, weaponId));
            }
            NoiseEvents.Emit(transform.position, noise, OwnerClientId);
            if (stats != null) stats.ServerAddNoise(noise);
        }

        // ---------------- host: reload ----------------

        void ServerTick()
        {
            if (hotbar == null || !IsSpawned) return;
            var kind = hotbar.SelectedKind; int slot = hotbar.Selected.Value;
            bool ok = health != null && !health.IsDown && Gear.IsGun(kind) && slot >= 0 && slot < hotbar.Items.Count;
            if (reloading)
            {
                if (!ok || slot != reloadSlot || kind != reloadKind) { CancelReload(); return; }
                float k = Mathf.Clamp01((Time.time - reloadStart) / Mathf.Max(0.05f, reloadEnd - reloadStart));
                if (Mathf.Abs(k - ReloadProgress.Value) > 0.04f) ReloadProgress.Value = Mathf.Max(0.01f, k);
                if (Time.time >= reloadEnd) FinishReload();
                return;
            }
            if (ok && hotbar.Items[slot].ammo == 0 && hotbar.Reserve(kind) > 0 && Time.time - lastServerFire > 0.3f) StartReload(slot, kind);   // empty: reload by itself
        }

        void StartReload(int slot, GearKind kind)
        {
            reloading = true; reloadSlot = slot; reloadKind = kind; reloadStart = Time.time; reloadEnd = Time.time + ReloadSeconds(kind);
            ReloadProgress.Value = 0.01f;
            ReloadFxRpc((byte)kind);
        }

        void CancelReload() { reloading = false; ReloadProgress.Value = 0f; }

        void FinishReload()
        {
            reloading = false; ReloadProgress.Value = 0f;
            var s = hotbar.Items[reloadSlot];
            if (s.kind != (byte)reloadKind) return;
            int n = Mathf.Min(Gear.Capacity(reloadKind) - s.ammo, hotbar.Reserve(reloadKind));
            if (n <= 0) return;
            s.ammo = (byte)(s.ammo + n); hotbar.Items[reloadSlot] = s;
            hotbar.ServerAddReserve(reloadKind, -n, 255);
        }

        // ---------------- everyone: effects ----------------

        Transform FindMuzzle()
        {
            foreach (var t in GetComponentsInChildren<Transform>(false)) if (t.name == "Muzzle") return t;
            return null;
        }

        [Rpc(SendTo.Everyone)]
        void ShotFxRpc(byte kind)
        {
            bool shotgun = (GearKind)kind == GearKind.Sawnoff;
            var muzzle = FindMuzzle();
            Vector3 at = muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.4f;
            if (muzzle != null) MuzzleFlash.Play(muzzle, shotgun ? 1.8f : 1f);
            CueAudio.PlayGunSfx(shotgun ? "shotgun_shot" : "revolver_shot", at, Balance.P.gunVolume);
            if (IsOwner && pickaxe != null) pickaxe.GunRecoil(shotgun ? Balance.P.sawnoffRecoil : Balance.P.revolverRecoil, shotgun ? 1.7f : 1f);
        }

        [Rpc(SendTo.Everyone)]
        void ReloadFxRpc(byte kind)
        {
            var muzzle = FindMuzzle();
            Vector3 at = muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.2f;
            CueAudio.PlayGunSfx((GearKind)kind == GearKind.Sawnoff ? "reload_shotgun" : "reload_revolver", at, Balance.P.gunVolume * 0.8f);
        }
    }
}
