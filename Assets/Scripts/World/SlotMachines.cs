using System.Collections;
using System.Collections.Generic;
using RockBottom.Core;
using RockBottom.Player;
using UnityEngine;

namespace RockBottom.World
{
    public enum SlotMachineId : byte { GoldRush = 0, LuckyPickaxe = 1, MedKitMania = 2, LuckyShot = 3, DoubleBarrel = 4, PartsAndPieces = 5 }

    /// <summary>What a winning pull gives. Medkit..Shells are placeholders: those items are not built yet, so the price is refunded.</summary>
    public enum SlotPrize : byte { None = 0, Cash, Pickaxe, Shovel, Flashlight, Part, Medkit, Bandage, EnergyDrink, Pistol, Ammo, Shotgun, Shells, PillBottle }

    public struct SlotOutcome
    {
        public bool win; public SlotPrize prize; public int amount; public PartKind part; public bool half; public string note;
    }

    /// <summary>
    /// Casino slot machines (GDD 3.31). Host-authoritative: the pull is paid and rolled on the host (SlotSpinRpc in PlayerInteractor),
    /// every peer plays the reel animation (SlotResultRpc), and the prize is handed out when the reels stop.
    /// All prices and odds live in GameBalanceProfile (F1 panel, Balance tab).
    /// </summary>
    public static class SlotMachines
    {
        public const int Count = 6;
        static readonly int[] pity = new int[Count];
        static readonly float[] busyUntil = new float[Count];

        public static void Reset() { System.Array.Clear(pity, 0, Count); System.Array.Clear(busyUntil, 0, Count); }

        public static string Name(SlotMachineId id)
        {
            switch (id)
            {
                case SlotMachineId.GoldRush: return "Gold Rush";
                case SlotMachineId.LuckyPickaxe: return "Lucky Pickaxe";
                case SlotMachineId.MedKitMania: return "Med-Kit Mania";
                case SlotMachineId.LuckyShot: return "Lucky Shot";
                case SlotMachineId.DoubleBarrel: return "Double Barrel";
                default: return "Parts & Pieces";
            }
        }

        public static string Hint(SlotMachineId id)
        {
            switch (id)
            {
                case SlotMachineId.GoldRush: return "cash, rare jackpot";
                case SlotMachineId.LuckyPickaxe: return "pickaxe, shovel or flashlight";
                case SlotMachineId.MedKitMania: return "a pill bottle or a medkit";
                case SlotMachineId.LuckyShot: return "a revolver or its bullets";
                case SlotMachineId.DoubleBarrel: return "a sawn-off or its shells";
                default: return "a part for this floor";
            }
        }

        public static int Price(SlotMachineId id)
        {
            var b = Balance.P;
            switch (id)
            {
                case SlotMachineId.GoldRush: return b.slotPriceGold;
                case SlotMachineId.LuckyPickaxe: return b.slotPricePickaxe;
                case SlotMachineId.MedKitMania: return b.slotPriceMedkit;
                case SlotMachineId.LuckyShot: return b.slotPriceLuckyShot;
                case SlotMachineId.DoubleBarrel: return b.slotPriceDoubleBarrel;
                default: return b.slotPriceParts;
            }
        }

        public static float Chance(SlotMachineId id)
        {
            var b = Balance.P;
            switch (id)
            {
                case SlotMachineId.GoldRush: return b.slotChanceGold;
                case SlotMachineId.LuckyPickaxe: return b.slotChancePickaxe;
                case SlotMachineId.MedKitMania: return b.slotChanceMedkit;
                case SlotMachineId.LuckyShot: return b.slotChanceLuckyShot;
                case SlotMachineId.DoubleBarrel: return b.slotChanceDoubleBarrel;
                default: return b.slotChanceParts;
            }
        }

        static string PrizeName(SlotPrize p)
        {
            switch (p)
            {
                case SlotPrize.Pickaxe: return "Pickaxe";
                case SlotPrize.Shovel: return "Shovel";
                case SlotPrize.Flashlight: return "Flashlight";
                case SlotPrize.Medkit: return "Medkit";
                case SlotPrize.Bandage: return "Bandage";
                case SlotPrize.EnergyDrink: return "Energy Drink";
                case SlotPrize.Pistol: return "Revolver";
                case SlotPrize.Ammo: return "Revolver Rounds";
                case SlotPrize.Shotgun: return "Sawn-off Shotgun";
                case SlotPrize.Shells: return "Shotgun Shells";
                default: return "prize";
            }
        }

        static SlotPrize Pick(SlotPrize[] items, float[] weights)
        {
            float total = 0f; foreach (var w in weights) total += w;
            float r = Random.value * total;
            for (int i = 0; i < items.Length; i++) { r -= weights[i]; if (r <= 0f) return items[i]; }
            return items[items.Length - 1];
        }

        // ---------------- host: the pull ----------------

        /// <summary>Host: pay, roll, tell everyone to spin, hand out the prize when the reels stop.</summary>
        public static void ServerSpin(PlayerInteractor who, PlayerLedger led, SlotMachineId id)
        {
            var view = SlotMachineView.Get(id);
            if (view == null || who == null || led == null) return;
            if (Vector3.Distance(who.transform.position, view.Center) > 4.5f) return;
            int i = (int)id;
            if (Time.time < busyUntil[i]) return;
            int price = Price(id);
            if (price <= 0 || led.Money.Value < price) return;
            led.Money.Value -= price;
            var outcome = Roll(id);
            float spin = Mathf.Max(0.8f, Balance.P.slotSpinSeconds);
            busyUntil[i] = Time.time + spin + 0.4f;
            bool big = outcome.win && (outcome.note == "JACKPOT!" || (outcome.prize != SlotPrize.Cash && Chance(id) <= 0.15f));   // jackpot or a rare prize: the big jingle
            who.SlotResultRpc((byte)id, outcome.win, big, (byte)Random.Range(0, 255), who.transform.position);
            who.StartCoroutine(DeliverAfter(who, led, view, id, outcome, price, spin));
        }

        static SlotOutcome Roll(SlotMachineId id)
        {
            var b = Balance.P; var o = new SlotOutcome();
            bool win = Random.value < Chance(id);
            if (id == SlotMachineId.PartsAndPieces && b.slotPityPulls > 0 && pity[(int)id] >= b.slotPityPulls) win = true;   // "pity": a part is guaranteed after a few empty pulls
            if (!win) { pity[(int)id]++; return o; }
            pity[(int)id] = 0;
            o.win = true;
            switch (id)
            {
                case SlotMachineId.GoldRush:
                    bool jackpot = Random.value < b.slotGoldJackpotShare;
                    o.prize = SlotPrize.Cash;
                    o.amount = Mathf.RoundToInt(Price(id) * (jackpot ? b.slotGoldJackpotMult : b.slotGoldSmallMult));
                    o.note = jackpot ? "JACKPOT!" : "";
                    break;
                case SlotMachineId.LuckyPickaxe:
                    o.prize = Pick(new[] { SlotPrize.Pickaxe, SlotPrize.Shovel, SlotPrize.Flashlight }, new[] { 45f, 45f, 10f }); break;
                case SlotMachineId.MedKitMania:
                    o.prize = Pick(new[] { SlotPrize.PillBottle, SlotPrize.Medkit }, new[] { 60f, 40f }); break;   // a pill bottle (revives a fainted guest) is common, a medkit (revives a dead one) rarer
                case SlotMachineId.LuckyShot:
                    o.prize = Pick(new[] { SlotPrize.Pistol, SlotPrize.Ammo }, new[] { 85f, 15f }); break;
                case SlotMachineId.DoubleBarrel:
                    o.prize = Pick(new[] { SlotPrize.Shotgun, SlotPrize.Shells }, new[] { 80f, 20f }); break;
                default:
                    PickPart(ref o, Price(id)); break;
            }
            return o;
        }

        /// <summary>Parts &amp; Pieces: one of the parts the deepest open floor still misses (same rule as SampleSpawner.SpawnFloorParts).</summary>
        static void PickPart(ref SlotOutcome o, int price)
        {
            var prog = CaveProgress.Instance;
            var missing = new List<PartKind>();
            if (prog != null && !prog.PartsComplete)
            {
                var need = prog.PartsNeed; var have = prog.PartsHave.Value;
                for (int i = 0; i < FloorParts.MaxKinds; i++)
                {
                    var k = (PartKind)i;
                    if (need.Get(k) - have.Get(k) > 0) missing.Add(k);
                }
            }
            if (missing.Count == 0)
            {
                o.prize = SlotPrize.Cash; o.amount = price; o.note = "No parts are needed right now - price refunded.";
                return;
            }
            o.prize = SlotPrize.Part;
            o.part = missing[Random.Range(0, missing.Count)];
            o.half = FloorParts.UnitsOf(o.part) == 2 && prog.PartsSolo.Value;   // solo play: a large part comes as a medium half
        }

        static IEnumerator DeliverAfter(PlayerInteractor who, PlayerLedger led, SlotMachineView view, SlotMachineId id, SlotOutcome o, int price, float wait)
        {
            yield return new WaitForSeconds(wait);
            if (who == null || led == null) yield break;
            Deliver(who, led, view, id, o, price);
        }

        static void Deliver(PlayerInteractor who, PlayerLedger led, SlotMachineView view, SlotMachineId id, SlotOutcome o, int price)
        {
            string name = Name(id);
            switch (o.prize)
            {
                case SlotPrize.None:
                    who.NoticeRpc($"{name}: no luck this time (-${price}). The house thanks you.");
                    return;
                case SlotPrize.Cash:
                    led.Money.Value += o.amount;
                    who.NoticeRpc(string.IsNullOrEmpty(o.note) || o.note.StartsWith("JACKPOT") ? $"{name}: you won ${o.amount}! {o.note}" : $"{name}: {o.note}");
                    return;
                case SlotPrize.Pickaxe:
                case SlotPrize.Shovel:
                case SlotPrize.Flashlight:
                    DeliverGear(who, view, name, o.prize == SlotPrize.Pickaxe ? GearKind.Pickaxe : o.prize == SlotPrize.Shovel ? GearKind.Shovel : GearKind.Flashlight);
                    return;
                case SlotPrize.Pistol: DeliverGun(who, view, name, GearKind.Revolver); return;
                case SlotPrize.Shotgun: DeliverGun(who, view, name, GearKind.Sawnoff); return;
                case SlotPrize.Ammo: DeliverAmmo(who, name, GearKind.Revolver); return;
                case SlotPrize.Shells: DeliverAmmo(who, name, GearKind.Sawnoff); return;
                case SlotPrize.PillBottle:
                    DeliverGear(who, view, name, GearKind.PillBottle);
                    return;
                case SlotPrize.Medkit:
                    DeliverGear(who, view, name, GearKind.Medkit);
                    return;
                case SlotPrize.Part:
                    var sp = SampleSpawner.Instance;
                    var part = sp != null ? sp.SpawnPartAt(o.part, view.TrayPoint(who.transform.position), o.half) : null;
                    if (part != null) who.NoticeRpc($"{name}: a {FloorParts.Name(o.part)}{(o.half ? " (half)" : "")} dropped in front of the machine!");
                    else { led.Money.Value += price; who.NoticeRpc($"{name}: the part chute is jammed - price refunded."); }
                    return;
                default:
                    led.Money.Value += price;
                    who.NoticeRpc($"{name}: you won a {PrizeName(o.prize)}! (placeholder: not built yet, ${price} refunded)");
                    return;
            }
        }

        /// <summary>A gun comes fully loaded. Someone who already carries that gun gets a full magazine of spare rounds instead; a full hotbar drops it in front of the machine.</summary>
        static void DeliverGun(PlayerInteractor who, SlotMachineView view, string name, GearKind kind)
        {
            var hb = who.GetComponent<PlayerHotbar>();
            if (hb != null && hb.CountOf(kind) > 0) { DeliverAmmo(who, name, kind, Gear.Capacity(kind), "you already own one"); return; }
            int left = hb != null ? hb.ServerAdd(kind, 1) : 1;
            if (left <= 0) { who.NoticeRpc($"{name}: you won a {Gear.Name(kind)}, loaded with {Gear.Capacity(kind)}!"); return; }
            var sp = SampleSpawner.Instance;
            if (sp != null) sp.ServerDropBag(view.TrayPoint(who.transform.position), who.OwnerClientId, 0, 0, 1UL << (4 * (int)kind), (ulong)Gear.Capacity(kind) << (4 * (int)kind));
            who.NoticeRpc($"{name}: you won a {Gear.Name(kind)}! Your hotbar is full, so it dropped in front of the machine.");
        }

        /// <summary>Spare rounds go to the winner's reserve (up to the carry limit), whether they hold the gun or not.</summary>
        static void DeliverAmmo(PlayerInteractor who, string name, GearKind gun, int amount = -1, string why = null)
        {
            var hb = who.GetComponent<PlayerHotbar>();
            if (amount < 0) amount = Gear.AmmoPerPrize(gun);
            int added = hb != null ? hb.ServerAddReserve(gun, amount, Gear.ReserveMax(gun)) : 0;
            string what = gun == GearKind.Sawnoff ? "shells" : "rounds";
            string lead = why != null ? $"{name}: {why}, so you get " : $"{name}: you won ";
            if (added <= 0) who.NoticeRpc($"{name}: you won {amount} {what}, but you cannot carry any more.");
            else who.NoticeRpc($"{lead}{added} {what} for the {Gear.Name(gun)}" + (added < amount ? " (all you can carry)." : "." ) + (hb != null && hb.CountOf(gun) == 0 ? " You need the gun itself!" : ""));
        }

        /// <summary>The prize goes straight to the winner's hotbar; if it is full, it drops in front of the machine in a bag.</summary>
        static void DeliverGear(PlayerInteractor who, SlotMachineView view, string name, GearKind kind)
        {
            var hb = who.GetComponent<PlayerHotbar>();
            int left = hb != null ? hb.ServerAdd(kind, 1) : 1;
            if (left <= 0) { who.NoticeRpc($"{name}: you won a {Gear.Name(kind)}!"); return; }
            var sp = SampleSpawner.Instance;
            if (sp != null) sp.ServerDropBag(view.TrayPoint(who.transform.position), who.OwnerClientId, 0, 0, 1UL << (4 * (int)kind));
            who.NoticeRpc($"{name}: you won a {Gear.Name(kind)}! Your hotbar is full, so it dropped in front of the machine.");
        }
    }

    /// <summary>Tag on every collider of a slot machine: the player looks at it and presses [E] to pull.</summary>
    public class SlotInteractable : MonoBehaviour
    {
        public SlotMachineId id;

        public string PromptFor(PlayerLedger led)
        {
            if (led == null) return "";
            var clock = DayClock.Instance;
            if (clock != null && clock.Running) return "The casino is closed during working hours.";
            string n = SlotMachines.Name(id); int price = SlotMachines.Price(id);
            var v = SlotMachineView.Get(id);
            if (v != null && v.Playing) return n + " - spinning...";
            if (led.Money.Value < price) return $"{n}: ${price} per pull ({SlotMachines.Hint(id)}) - not enough money";
            return $"[E] Pull the lever: {n}, ${price} ({SlotMachines.Hint(id)})";
        }
    }

    /// <summary>
    /// The look of one slot machine in the hotel: finds its parts (Slot_&lt;Name&gt;_Body/Lever/Plate/Reel0-2/ScreenTop/ScreenBottom),
    /// tags them for interaction and plays the pull: lever swing, spinning drum reels (classic machines) or flickering screens (video machines).
    /// </summary>
    public class SlotMachineView : MonoBehaviour
    {
        static readonly Dictionary<SlotMachineId, SlotMachineView> all = new Dictionary<SlotMachineId, SlotMachineView>();
        static readonly (string key, SlotMachineId id)[] Keys =
        {
            ("Gold", SlotMachineId.GoldRush), ("Miner", SlotMachineId.LuckyPickaxe), ("Medkit", SlotMachineId.MedKitMania),
            ("LuckyShot", SlotMachineId.LuckyShot), ("Barrel", SlotMachineId.DoubleBarrel), ("Parts", SlotMachineId.PartsAndPieces),
        };

        public static SlotMachineView Get(SlotMachineId id) { SlotMachineView v; return all.TryGetValue(id, out v) && v != null ? v : null; }

        public SlotMachineId id;
        Transform lever;
        Transform[] reels = new Transform[0];
        Renderer body, plate, screenBottom, screenTop;
        SlotScreen screen;   // video machines: the symbol grid drawn on the lower screen
        // Classic machines: every reel keeps its baked rest pose; a pull always turns it from the rest pose by a whole number of symbols (60 degrees),
        // so the reels end exactly on a symbol and nothing moves once they have stopped.
        Vector3[] restPos, restCenter, restAxis; Quaternion[] restRot; int[] steps;

        // Attention lights (classic machines): a warm spot in front of the reel window plus the machine's sign glowing from its own artwork.
        // Idle: slow breathing; during a pull: bright and flickering; on a win: strobe. All of it follows the F1 hotel light slider (Hotel.LightScale).
        const float GlowBase = 0.5f;
        Light glow; Material signMat; Color glowColor; float glowPhase, winFlash;

        void SetupGlow(SlotMachineId id, Renderer sign)
        {
            glowColor = id == SlotMachineId.GoldRush ? new Color(1f, 0.78f, 0.32f) : id == SlotMachineId.LuckyPickaxe ? new Color(1f, 0.55f, 0.22f) : new Color(0.5f, 1f, 0.78f);
            glowPhase = (int)id * 1.7f;   // the machines do not breathe in sync
            var mid = reels[reels.Length / 2].GetComponent<Renderer>();
            Vector3 midPos = mid != null ? mid.bounds.center : transform.position;
            Vector3 front = midPos - Center; front.y = 0f;
            front = front.sqrMagnitude < 0.0009f ? transform.forward : front.normalized;
            var go = new GameObject("SlotGlow_" + id);
            go.transform.SetParent(transform, true);
            go.transform.position = midPos + front * 0.45f + Vector3.up * 0.30f;
            go.transform.LookAt(midPos);
            glow = go.AddComponent<Light>();
            glow.type = LightType.Spot; glow.spotAngle = 80f; glow.innerSpotAngle = 45f; glow.range = 1.25f;   // short range: it stays on its own machine (an object takes at most 4 lights)
            glow.color = glowColor; glow.intensity = GlowBase; glow.shadows = LightShadows.None;
            if (sign != null && Application.isPlaying)   // only at runtime: in the editor renderer.material would leak a material instance
            {
                signMat = sign.material;   // own instance; the shared material stays as it is
                var art = signMat.HasProperty("_BaseMap") ? signMat.GetTexture("_BaseMap") : null;
                signMat.EnableKeyword("_EMISSION");
                if (art != null) signMat.SetTexture("_EmissionMap", art);
                signMat.SetColor("_EmissionColor", Color.black);
            }
        }

        void Update()
        {
            if (glow == null) return;
            float k = 0.6f + 0.25f * Mathf.Sin((Time.time + glowPhase) * 1.3f);       // idle: slow breathing
            if (winFlash > 0f) { winFlash -= Time.deltaTime; k = ((int)(winFlash * 8f) % 2 == 0) ? 2.4f : 0.7f; }   // win: strobe
            else if (Playing) k = 1.5f + 0.5f * Mathf.Sin(Time.time * 20f);           // pull: bright, quick flicker
            float scale = Hotel.LightScale;
            glow.intensity = GlowBase * k * scale;
            if (signMat != null) signMat.SetColor("_EmissionColor", glowColor * (0.55f * k * Mathf.Min(scale, 1.5f)));
        }

        void OnDestroy() { if (signMat != null) Destroy(signMat); }

        void EnsureReels()
        {
            if (restPos != null) return;
            int m = reels.Length;
            restPos = new Vector3[m]; restRot = new Quaternion[m]; restCenter = new Vector3[m]; restAxis = new Vector3[m]; steps = new int[m];
            for (int i = 0; i < m; i++)
            {
                var rend = reels[i].GetComponent<Renderer>();
                restPos[i] = reels[i].position; restRot[i] = reels[i].rotation;
                restCenter[i] = rend != null ? rend.bounds.center : reels[i].position;
                restAxis[i] = reels[i].TransformDirection(DrumAxis(reels[i])).normalized;
            }
        }
        public bool Playing { get; private set; }
        public Vector3 Center => body != null ? body.bounds.center : transform.position;

        /// <summary>Where a prize lands: on the floor just in front of the machine, on the side the player stands.</summary>
        public Vector3 TrayPoint(Vector3 playerPos)
        {
            Vector3 c = Center, dir = playerPos - c; dir.y = 0f;
            dir = dir.sqrMagnitude < 0.01f ? transform.forward : dir.normalized;
            float floorY = body != null ? body.bounds.min.y : transform.position.y;
            return new Vector3(c.x + dir.x * 0.9f, floorY, c.z + dir.z * 0.9f);
        }

        /// <summary>Called once per peer when the imported hotel is built.</summary>
        public static void Build(Transform root)
        {
            all.Clear(); SlotMachines.Reset();
            var everything = root.GetComponentsInChildren<Transform>(true);
            foreach (var (key, id) in Keys)
            {
                string prefix = "Slot_" + key + "_";
                Transform bodyT = null, leverT = null; Renderer plateR = null, sbR = null, stR = null;
                var reelList = new List<Transform>(); var parts = new List<Transform>();
                foreach (var t in everything)
                {
                    if (!t.name.StartsWith(prefix)) continue;
                    parts.Add(t);
                    string n = t.name.Substring(prefix.Length);
                    if (n == "Body") bodyT = t;
                    else if (n == "Lever") leverT = t;
                    else if (n == "Plate") plateR = t.GetComponent<Renderer>();
                    else if (n == "ScreenBottom") sbR = t.GetComponent<Renderer>();
                    else if (n == "ScreenTop") stR = t.GetComponent<Renderer>();
                    else if (n.StartsWith("Reel")) reelList.Add(t);
                }
                if (parts.Count == 0) continue;
                if (bodyT == null) bodyT = parts[0];
                foreach (var t in parts) t.gameObject.AddComponent<SlotInteractable>().id = id;
                reelList.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                var v = bodyT.gameObject.AddComponent<SlotMachineView>();
                v.id = id; v.lever = leverT; v.reels = reelList.ToArray();
                v.body = bodyT.GetComponent<Renderer>(); v.plate = plateR; v.screenBottom = sbR; v.screenTop = stR;
                if (reelList.Count == 0 && sbR != null) { v.screen = bodyT.gameObject.AddComponent<SlotScreen>(); v.screen.Init(id, sbR); }
                if (reelList.Count > 0) v.SetupGlow(id, plateR);
                all[id] = v;
            }
        }

        public void Play(bool win, bool big, byte seed, Vector3 from)
        {
            if (!Playing) StartCoroutine(PlayRoutine(win, big, seed, from));
        }

        // ---------------- sounds (Resources/Audio/Slots, made by Tools/make_slot_sounds.py; replace the WAVs with recordings of the same name) ----------------
        AudioSource loopSrc;
        static AudioClip Clip(string name) => Sfx.Load("Slots/" + name);

        void Snd(string name, float vol = 1f, float pitch = 1f)
        {
            var c = Clip(name);
            if (c != null) Sfx.PlayAt(c, Center, Balance.P.slotVolume * vol, pitch, 2.5f, 22f);
        }

        void StartLoop(string name, float vol)
        {
            var c = Clip(name); if (c == null) return;
            if (loopSrc == null)
            {
                loopSrc = gameObject.AddComponent<AudioSource>();
                loopSrc.spatialBlend = 1f; loopSrc.minDistance = 2.5f; loopSrc.maxDistance = 22f; loopSrc.rolloffMode = AudioRolloffMode.Linear;
                loopSrc.loop = true; loopSrc.playOnAwake = false;
            }
            loopSrc.clip = c; loopSrc.volume = Balance.P.slotVolume * vol; loopSrc.Play();
        }

        void StopLoop() { if (loopSrc != null) loopSrc.Stop(); }

        void Outcome(bool win, bool big)
        {
            if (!win) { Snd("slot_lose", 0.8f); return; }
            string n = big ? "slot_win_big_" + Random.Range(1, 4) : "slot_win_small_" + Random.Range(1, 3);   // recorded jingles, a few of each
            if (Clip(n) == null) n = big ? "slot_win_big" : "slot_win_small";                                   // the synthesised ones as a fallback
            Snd(n, 1f);
            if (id == SlotMachineId.GoldRush) StartCoroutine(SndLater(big ? "slot_coins" : "slot_coins_short", big ? 0.35f : 0.2f, 0.8f));   // Gold Rush pays cash: the coins pour
        }

        IEnumerator SndLater(string name, float delay, float vol)
        {
            yield return new WaitForSeconds(delay);
            Snd(name, vol);
        }

        /// <summary>The drum's rotation axis in local space: the one mesh dimension that differs from the other two (a drum is wider than it is long).</summary>
        static Vector3 DrumAxis(Transform t)
        {
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return Vector3.right;
            var e = mf.sharedMesh.bounds.size;
            float d01 = Mathf.Abs(e.x - e.y), d02 = Mathf.Abs(e.x - e.z), d12 = Mathf.Abs(e.y - e.z);
            if (d12 <= d01 && d12 <= d02) return Vector3.right;
            if (d02 <= d01 && d02 <= d12) return Vector3.up;
            return Vector3.forward;
        }

        static void SetGlow(Renderer r, float k)
        {
            if (r == null) return;
            var m = r.sharedMaterial;
            if (m == null || !m.HasProperty("_EmissionColor")) return;
            Color c = m.GetColor("_EmissionColor");
            if (c.maxColorComponent < 0.01f) c = new Color(1f, 0.8f, 0.35f) * 0.6f;
            var pb = new MaterialPropertyBlock();
            r.GetPropertyBlock(pb); pb.SetColor("_EmissionColor", c * k); r.SetPropertyBlock(pb);
        }

        static void ClearGlow(Renderer r) { if (r != null) r.SetPropertyBlock(null); }

        IEnumerator PlayRoutine(bool win, bool big, byte seed, Vector3 from)
        {
            Playing = true;
            float total = Mathf.Max(0.8f, Balance.P.slotSpinSeconds);
            if (screen != null && screen.Ready)   // video machine: scrolling symbol grid on the lower screen, the top screen stays as painted
            {
                StartLoop("slot_vspin", 0.5f);
                yield return screen.Spin(win, seed, total, c => Snd("slot_vstop", 0.8f, 0.9f + 0.07f * c), () => { StopLoop(); Outcome(win, big); });
                StopLoop();
                Playing = false;
                yield break;
            }
            int n = reels.Length;
            EnsureReels();
            // where each reel must end (in symbols from the rest pose): a win lines all reels up on the same face
            int k0 = seed % 6;
            var target = new int[n]; var rStart = new int[n]; var rEnd = new int[n]; var rStop = new float[n];
            for (int i = 0; i < n; i++)
            {
                int sym = win ? k0 : (k0 + (i == 0 ? 0 : i == 1 ? 1 + (seed / 6) % 2 : 3 + (seed / 12) % 2)) % 6;   // symbol on the pay line: a win shows the same one on all 3 reels
                // Measured on the hotel model: at rest reel i shows strip symbol 2*i (the strips are offset on purpose, so the rest pose never looks like a win)
                // and every +60 degree step brings the previous symbol of the strip to the pay line. Redo the measurement if the reels are re-posed in Blender.
                target[i] = (((2 * i - sym) % 6) + 6) % 6;
                rStop[i] = total * (0.55f + 0.2f * i);
                int end = steps[i] + Mathf.RoundToInt(10f * rStop[i]);          // about 10 symbols per second on average
                end += (((target[i] - end) % 6) + 6) % 6;                      // land exactly on the target symbol
                rStart[i] = steps[i]; rEnd[i] = end;
            }
            // lever: pivots at its foot (the object origin) and swings toward the FRONT of the machine, about the machine's own width axis.
            // The front is read from the geometry (the reel window sits in front of the body centre), not from where the player stands.
            Vector3 lPos = Vector3.zero, hub = Vector3.zero, lAxis = Vector3.right; Quaternion lRot = Quaternion.identity;
            if (lever != null)
            {
                lPos = lever.position; lRot = lever.rotation;
                hub = lPos;
                Vector3 front = Vector3.zero;
                if (n > 0) { var mr = reels[n / 2].GetComponent<Renderer>(); if (mr != null) front = mr.bounds.center - Center; }
                front.y = 0f;
                if (front.sqrMagnitude < 0.0009f) { front = from - Center; front.y = 0f; }
                front = front.sqrMagnitude < 0.0001f ? transform.forward : front.normalized;
                lAxis = Vector3.Cross(Vector3.up, front);   // positive angle tips the lever top toward the front
            }
            Snd("slot_lever", 0.9f);
            bool loopOn = false; var stopped = new bool[n];
            float t = 0f;
            while (t < total)
            {
                float dt = Time.deltaTime; t += dt;
                if (!loopOn && t > 0.15f) { StartLoop("slot_spin", 0.55f); loopOn = true; }
                for (int i = 0; i < n; i++)
                {
                    if (!stopped[i] && t >= rStop[i])
                    {
                        stopped[i] = true; Snd("slot_stop", 0.8f, 0.92f + 0.08f * i);
                        if (i == n - 1) { StopLoop(); Outcome(win, big); }      // the last reel has stopped: the result sound
                    }
                    float u = Mathf.Clamp01(t / rStop[i]);
                    float f = 1f - (1f - u) * (1f - u) * (1f - u);              // fast start, slow landing, no jump at the end
                    reels[i].SetPositionAndRotation(restPos[i], restRot[i]);
                    reels[i].RotateAround(restCenter[i], restAxis[i], Mathf.Lerp(rStart[i], rEnd[i], f) * 60f);
                }
                if (lever != null)
                {
                    float a = t < 0.25f ? Mathf.Lerp(0f, 60f, t / 0.25f) : t < 0.7f ? Mathf.Lerp(60f, 0f, (t - 0.25f) / 0.45f) : 0f;
                    lever.SetPositionAndRotation(lPos, lRot); lever.RotateAround(hub, lAxis, a);
                }
                if (n == 0) { float k = 0.5f + 1.5f * Mathf.Abs(Mathf.Sin(t * 25f)); SetGlow(screenBottom, k); SetGlow(screenTop, 1f + 0.5f * Mathf.Sin(t * 9f)); }
                yield return null;
            }
            // the last animated frame already is the final pose (a whole number of symbols from the rest pose); only remember it
            for (int i = 0; i < n; i++)
            {
                reels[i].SetPositionAndRotation(restPos[i], restRot[i]);
                reels[i].RotateAround(restCenter[i], restAxis[i], rEnd[i] * 60f);
                steps[i] = target[i];
            }
            if (lever != null) lever.SetPositionAndRotation(lPos, lRot);
            if (win) { winFlash = 0.9f; yield return new WaitForSeconds(0.9f); }   // the lights strobe (see Update)
            ClearGlow(screenBottom); ClearGlow(screenTop);
            Playing = false;
        }
    }
}
