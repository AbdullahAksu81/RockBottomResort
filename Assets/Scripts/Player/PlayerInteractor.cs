using RockBottom.Core;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>Owner looks at a Pickup within reach and presses E; host validates and gives the item.</summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerInteractor : NetworkBehaviour
    {
        [SerializeField] float reach = 3f;

        PlayerInventory inventory;
        Camera cam;
        PlayerHealth health;
        PlayerHallucination hallucination;
        PlayerControls ctl;
        PlayerControls Ctl => ctl != null ? ctl : (ctl = PlayerControls.Of(this)); // owner-side use only

        public string PromptText { get; private set; } = "";

        // Hand-to-hand giving (GDD 3.12, first step): look at a teammate, [G] moss, [H] crystal, [J] money.
        public const int MoneyStep = 10;
        float moneyHold;
        public string NoticeText { get; private set; } = "";
        float noticeTimer;

        void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            health = GetComponent<PlayerHealth>();
            hallucination = GetComponent<PlayerHallucination>();
            cam = GetComponentInChildren<Camera>(true);
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return; // stays enabled on the server: it runs the revive timer for remote players
        }


        // Revive (GDD 3.8): hold [E] on a down teammate for 5 s. The server runs the timer.
        // Hands no longer revive: a Pill Bottle (3 s) lifts a fainted guest, a Medkit (8 s) one who died for the day. Hold the left click with it selected;
        // the host runs the timer, a hit on the reviver or a change of target cancels it and nothing is used up.
        public static float ReviveSecondsFor(GearKind k) => k == GearKind.Medkit ? Balance.P.reviveMedkitSeconds : Balance.P.revivePillSeconds;
        bool reviveSent;
        PlayerHealth reviveTarget;
        GearKind reviveKind;
        float reviveTimer;
        int reviveLastHp;

        void ServerReviveTick()
        {
            if (reviveTarget == null) return;
            var hb = GetComponent<PlayerHotbar>();
            bool ok = reviveTarget.IsSpawned && reviveTarget.IsDown && reviveTarget.Doomed.Value == (reviveKind == GearKind.Medkit) && health != null && !health.IsDown
                      && hb != null && hb.SelectedKind == reviveKind && hb.CountOf(reviveKind) > 0                       // the right item stays selected
                      && !(DayClock.Instance != null && DayClock.Instance.DayOver.Value)
                      && health.Health.Value >= reviveLastHp // hurt while reviving = interrupted
                      && Vector3.Distance(transform.position, reviveTarget.transform.position) <= reach + 1.5f;
            if (!ok) { ServerStopRevive(); return; }
            reviveLastHp = health.Health.Value;
            reviveTimer += Time.deltaTime;
            float secs = ReviveSecondsFor(reviveKind);
            reviveTarget.ReviveProgress.Value = Mathf.Clamp01(reviveTimer / secs);
            if (reviveTimer < secs) return;
            var done = reviveTarget; var used = reviveKind;
            ServerStopRevive();
            if (!hb.ServerConsume(used)) return;                                                              // the item is used up when the guest is up
            done.ServerReviveWith(used == GearKind.Medkit ? Balance.P.reviveMedkitHealth : PlayerHealth.ReviveHealth, used == GearKind.Medkit);
            var rs = GetComponent<PlayerStats>();
            if (rs != null) rs.ServerAddRevive();
            NoticeRpc($"You revived {PlayerAppearance.NameOf(done.OwnerClientId)} with a {Gear.Name(used)}");
            var di = done.GetComponent<PlayerInteractor>();
            if (di != null) di.NoticeRpc($"{PlayerAppearance.NameOf(OwnerClientId)} revived you");
        }

        void ServerStopRevive()
        {
            if (reviveTarget != null && reviveTarget.IsSpawned) reviveTarget.ReviveProgress.Value = 0f;
            reviveTarget = null;
            reviveTimer = 0f;
        }

        [Rpc(SendTo.Server)]
        void ReviveRpc(NetworkObjectReference target, bool start, byte kindByte)
        {
            if (!start) { ServerStopRevive(); return; }
            var kind = (GearKind)kindByte;
            if (kind != GearKind.PillBottle && kind != GearKind.Medkit) return;
            if (health == null || health.IsDown) return;
            var hb = GetComponent<PlayerHotbar>();
            if (hb == null || hb.SelectedKind != kind || hb.CountOf(kind) <= 0) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            var h = no.GetComponent<PlayerHealth>();
            if (h == null || h == health || !h.IsDown || h.Doomed.Value != (kind == GearKind.Medkit)) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 1.5f) return;
            ServerStopRevive();
            reviveTarget = h; reviveKind = kind;
            reviveLastHp = health.Health.Value;
        }

        /// <summary>
        /// Teammate the owner is looking at. Remote players have their CharacterController disabled, so there is
        /// no collider to raycast; use distance and view angle instead.
        /// </summary>
        PlayerHealth LookedAtMate(bool wantDown)
        {
            if (cam == null) return null;
            Vector3 eye = cam.transform.position, fwd = cam.transform.forward;
            PlayerHealth best = null;
            float bestDot = 0.93f;
            foreach (var h in FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None))
            {
                if (h == health || !h.IsSpawned || h.IsDown != wantDown) continue;
                Vector3 to = h.transform.position + Vector3.up * 0.9f - eye;
                if (to.magnitude > reach + 0.5f) continue;
                float d = Vector3.Dot(fwd, to.normalized);
                if (d > bestDot) { bestDot = d; best = h; }
            }
            return best;
        }

        /// <summary>
        /// Owner: returns true while looking at a down teammate. A fainted guest needs a Pill Bottle, one who died for the day needs a Medkit: with the right item
        /// selected, hold the left click (the host runs the timer); without it the prompt says what is missing.
        /// </summary>
        bool HandleRevive()
        {
            PlayerHealth downMate = (health != null && health.IsDown) ? null : LookedAtMate(true);
            if (downMate == null)
            {
                if (reviveSent) { ReviveRpc(default, false, 0); reviveSent = false; }
                return false;
            }
            var hb = GetComponent<PlayerHotbar>();
            bool dead = downMate.Doomed.Value;
            var need = dead ? GearKind.Medkit : GearKind.PillBottle;
            string who = PlayerAppearance.NameOf(downMate.OwnerClientId), item = Gear.Name(need);
            bool has = hb != null && hb.CountOf(need) > 0, selected = hb != null && hb.SelectedKind == need;
            bool hold = has && selected && Ctl.PrimaryHeld;
            float p = downMate.ReviveProgress.Value;
            if (!has) PromptText = dead ? $"{who} is dead for the day: a Medkit can bring them back" : $"{who} has fainted: a Pill Bottle can bring them round";
            else if (!selected) PromptText = $"Select your {item} to revive {who}";
            else PromptText = hold || p > 0f ? $"Reviving {who}... {Mathf.RoundToInt(p * 100f)}%" : $"Hold [Left Click] to revive {who} ({item}, {ReviveSecondsFor(need):0} s)";
            if (hold && !reviveSent) { ReviveRpc(new NetworkObjectReference(downMate.NetworkObject), true, (byte)need); reviveSent = true; }
            else if (!hold && reviveSent) { ReviveRpc(default, false, 0); reviveSent = false; }
            return true;
        }

        void Update()
        {
            if (IsServer) ServerReviveTick();
            if (!IsOwner) return;
            PromptText = "";
            if (RockBottom.UI.DevPanel.Open) return;
            if (RockBottom.UI.PauseMenu.Open || SessionFlow.PlayerBlocked || CaveWrapUp.Active) return;
            var ledger = GetComponent<PlayerLedger>();
            if (ledger != null && ledger.Asleep.Value)
            {
                PromptText = "[E] Get up";
                if (Ctl.InteractPressed && CabinController.Instance != null) CabinController.Instance.UseRpc((int)CabinPart.Bed, true, ((GetComponent<PlayerLedger>() != null) ? GetComponent<PlayerLedger>().Room.Value % 4 : 0));
                return;
            }
            if (noticeTimer > 0f) { noticeTimer -= Time.deltaTime; if (noticeTimer <= 0f) NoticeText = ""; }
            if (HandleRevive()) return;
            if (Ctl.DropPressed && PartItem.HeldPartOf(OwnerClientId) != null) DropPartRpc();
            if (cam == null || (health != null && health.IsDown)) return;

            if (hallucination != null && hallucination.TryPhantom(out var phantomPrompt))
            {
                PromptText = phantomPrompt; // looks like a real pickup...
                if (Ctl.InteractPressed) { hallucination.PopPhantom(); NoticeText = "It was never there..."; noticeTimer = 3f; }
                return;
            }
            var mateH = LookedAtMate(false);
            var mate = mateH != null ? mateH.GetComponent<PlayerInventory>() : null;
            if (mate != null)
            {
                PromptText = $"Give to {PlayerAppearance.NameOf(mate.OwnerClientId)}:  [G] moss   [H] crystal   [J] ${MoneyStep} (hold)   [K] forgive their debt";
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.gKey.wasPressedThisFrame) GiveRpc(new NetworkObjectReference(mate.NetworkObject), 0);
                    else if (kb.hKey.wasPressedThisFrame) GiveRpc(new NetworkObjectReference(mate.NetworkObject), 1);
                    else if (kb.kKey.wasPressedThisFrame) ForgiveRpc(new NetworkObjectReference(mate.NetworkObject));
                    else if (kb.jKey.wasPressedThisFrame) { moneyHold = 0.45f; GiveRpc(new NetworkObjectReference(mate.NetworkObject), 2); }
                    else if (kb.jKey.isPressed) { moneyHold -= Time.deltaTime; if (moneyHold <= 0f) { moneyHold = 0.15f; GiveRpc(new NetworkObjectReference(mate.NetworkObject), 2); } }
                }
                return;
            }

            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Physics.Raycast(ray, out var hit, reach, ~0, QueryTriggerInteraction.Collide))
            {
                var cabinPart = hit.collider.GetComponentInParent<CabinInteractable>();
                if (cabinPart != null && CabinController.Instance != null)
                {
                    PromptText = cabinPart.part == CabinPart.Bed ? CabinController.BedPrompt(GetComponent<PlayerLedger>(), cabinPart.room)
                        : cabinPart.part == CabinPart.Door ? CabinController.DoorPrompt(cabinPart.room)
                        : CabinController.PromptFor(cabinPart.part, cabinPart.inHotel, cabinPart.room);
                    if (!string.IsNullOrEmpty(PromptText) && PromptText.StartsWith("[E]") && Ctl.InteractPressed)
                        CabinController.Instance.UseRpc((int)cabinPart.part, cabinPart.inHotel, cabinPart.room);
                    return;
                }
                var ball = hit.collider.GetComponentInParent<BeachBall>();
                if (ball != null && ball.IsSpawned) { PromptText = "[LMB] Hit the beach ball"; return; }
                var shop = hit.collider.GetComponentInParent<ShopInteractable>();
                if (shop != null)
                {
                    PromptText = shop.PromptFor(GetComponent<PlayerLedger>(), GetComponent<PlayerHotbar>(), GetComponent<PlayerSupplement>());
                    if (PromptText.StartsWith("[E]") && Ctl.InteractPressed) ShopRpc(shop.credit, (byte)shop.kind, (byte)shop.supplement);
                    return;
                }
                var slot = hit.collider.GetComponentInParent<SlotInteractable>();
                if (slot != null)
                {
                    PromptText = slot.PromptFor(GetComponent<PlayerLedger>());
                    if (PromptText.StartsWith("[E]") && Ctl.InteractPressed) SlotSpinRpc((byte)slot.id);
                    return;
                }
                var pay = hit.collider.GetComponentInParent<PayRentInteractable>();
                if (pay != null)
                {
                    PromptText = pay.PromptFor(GetComponent<PlayerLedger>());
                    if (PromptText.StartsWith("[E]") && Ctl.InteractPressed) PayRentRpc();
                    return;
                }
                var basket = hit.collider.GetComponentInParent<LostItemBasket>();
                if (basket != null)
                {
                    PromptText = basket.PromptFor(OwnerClientId);
                    if (PromptText.StartsWith("[E]") && Ctl.InteractPressed) DepositItemRpc();
                    return;
                }
                var sellItem = hit.collider.GetComponentInParent<SellItemInteractable>();
                if (sellItem != null)
                {
                    PromptText = sellItem.PromptFor(OwnerClientId, GetComponent<PlayerLedger>());
                    if (PromptText.StartsWith("[E]") && Ctl.InteractPressed) SellItemRpc();
                    return;
                }
                var sell = hit.collider.GetComponentInParent<SellInteractable>();
                if (sell != null)
                {
                    PromptText = sell.PromptFor(GetComponent<PlayerInventory>());
                    if (PromptText.StartsWith("[E]") && Ctl.InteractPressed) SellRpc((byte)sell.type);
                    return;
                }
                var cluster = hit.collider.GetComponentInParent<CrystalCluster>();
                if (cluster != null && cluster.IsSpawned)
                {
                    PromptText = $"[LMB] Mine crystal cluster ({cluster.HitsRemaining} hits left) - keep a steady rhythm";
                    return;
                }
                var mushroom = hit.collider.GetComponentInParent<Mushroom>();
                if (mushroom != null && mushroom.IsSpawned)
                {
                    PromptText = $"[E] Eat {mushroom.DisplayName}";
                    if (Ctl.InteractPressed) EatRpc(new NetworkObjectReference(mushroom.NetworkObject));
                    return;
                }
                var part = hit.collider.GetComponentInParent<PartItem>();
                if (part != null && part.IsSpawned)
                {
                    bool mine = part.HeldBy(OwnerClientId);
                    if (mine) PromptText = "";
                    else if (part.AnyoneHolds && part.CarriersNeeded == 2 && !part.Lifted)
                        PromptText = $"[E] Help lift the {part.DisplayName} (two players needed)";
                    else if (part.AnyoneHolds) PromptText = $"{part.DisplayName} is being carried";
                    else if (part.CarriersNeeded == 2) PromptText = $"[E] Lift {part.DisplayName} (heavy: needs a second player to help)";
                    else if (part.IsCollectible) PromptText = $"[E] Pick up {part.DisplayName} - ${part.SellPrice}" + (part.Size == PartSize.Medium ? " (slows you, no tools)" : "");
                    else if (part.Size == PartSize.Medium) PromptText = $"[E] Pick up {part.DisplayName} (slows you, no tools)";
                    else PromptText = $"[E] Pick up {part.DisplayName}";
                    if (!mine && !part.AnyoneHolds || (!mine && part.CarriersNeeded == 2 && !part.Lifted))
                        if (Ctl.InteractPressed) GrabRpc(new NetworkObjectReference(part.NetworkObject));
                    return;
                }
                var bag = hit.collider.GetComponentInParent<LostBag>();
                if (bag != null && bag.IsSpawned)
                {
                    string gearNote = bag.GearTotal > 0 ? $", {bag.GearTotal} gear" : "";
                    if (bag.IsStash) PromptText = $"[E] Open the staff stash (${bag.Cash.Value}, {bag.Moss.Value} moss, {bag.Crystal.Value} crystal)";
                    else PromptText = $"[E] Take lost bag of {PlayerAppearance.NameOf(bag.OriginalOwner.Value)} ({bag.Moss.Value} moss, {bag.Crystal.Value} crystal{gearNote})";
                    if (Ctl.InteractPressed) BagRpc(new NetworkObjectReference(bag.NetworkObject));
                    return;
                }
                var pickup = hit.collider.GetComponentInParent<Pickup>();
                if (pickup != null && pickup.IsSpawned)
                {
                    PromptText = $"[E] Pick up {pickup.DisplayName}";
                    if (Ctl.InteractPressed) RequestPickup(pickup);
                    return;
                }
            }
        }

        /// <summary>The creditor forgives everything the other guest owes (the loan book forgets it).</summary>
        [Rpc(SendTo.Server)]
        void ForgiveRpc(NetworkObjectReference target)
        {
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned || no.OwnerClientId == OwnerClientId) return;
            int n = DebtBook.ServerForgive(OwnerClientId, no.OwnerClientId);
            if (n <= 0) { NoticeRpc($"{PlayerAppearance.NameOf(no.OwnerClientId)} does not owe you anything."); return; }
            NoticeRpc($"You forgave {PlayerAppearance.NameOf(no.OwnerClientId)}'s debt of ${n}.");
            var other = no.GetComponent<PlayerInteractor>();
            if (other != null) other.NoticeRpc($"{PlayerAppearance.NameOf(OwnerClientId)} forgave your debt of ${n}.");
        }

        /// <summary>Host: one atomic transfer (take from the giver, add to the receiver); nothing is copied or lost (GDD 3.12).</summary>
        [Rpc(SendTo.Server)]
        void GiveRpc(NetworkObjectReference target, byte kind)
        {
            if (health != null && health.IsDown) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            var other = no.GetComponent<PlayerInventory>();
            var otherHealth = no.GetComponent<PlayerHealth>();
            if (other == null || other == inventory || (otherHealth != null && otherHealth.IsDown)) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;

            string what;
            if (kind == 0 || kind == 1)
            {
                var type = kind == 0 ? ItemType.Moss : ItemType.Crystal;
                if (!inventory.ServerTryTake(type, 1)) return;
                other.ServerAdd(type, 1);
                what = kind == 0 ? "1 moss sample" : "1 crystal";
            }
            else
            {
                var mine = GetComponent<PlayerLedger>();
                var theirs = no.GetComponent<PlayerLedger>();
                if (mine == null || theirs == null || mine.Money.Value < MoneyStep) return;
                mine.Money.Value -= MoneyStep;
                theirs.Money.Value += MoneyStep;
                DebtBook.ServerLend(OwnerClientId, other.OwnerClientId, MoneyStep);
                int owes = DebtBook.Owed(other.OwnerClientId, OwnerClientId);
                what = $"${MoneyStep}" + (owes > 0 ? $" (they owe you ${owes} now)" : "");
            }
            var gs = GetComponent<PlayerStats>();
            if (gs != null) gs.ServerAddGift();
            NoticeRpc($"You gave {what} to {PlayerAppearance.NameOf(other.OwnerClientId)}");
            var otherInteractor = no.GetComponent<PlayerInteractor>();
            if (otherInteractor != null) otherInteractor.NoticeRpc($"{PlayerAppearance.NameOf(OwnerClientId)} gave you {what}");
        }

        [Rpc(SendTo.Owner)]
        public void NoticeRpc(string text)
        {
            NoticeText = text;
            noticeTimer = 4f;
        }

        [Rpc(SendTo.Server)]
        void GrabRpc(NetworkObjectReference target)
        {
            if (health != null && health.IsDown) return;
            if (DayClock.Instance != null && DayClock.Instance.DayOver.Value) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            var part = no.GetComponent<PartItem>();
            if (part == null || Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            part.ServerTryGrab(OwnerClientId);
        }

        [Rpc(SendTo.Server)]
        void DropPartRpc()
        {
            var part = PartItem.HeldPartOf(OwnerClientId);
            if (part != null) part.ServerRelease(OwnerClientId);
        }

        [Rpc(SendTo.Server)]
        void BagRpc(NetworkObjectReference target)
        {
            if (health != null && health.IsDown) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            var bag = no.GetComponent<LostBag>();
            if (bag == null || Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            int m = bag.Moss.Value, c = bag.Crystal.Value, g = bag.GearTotal, cash = bag.Cash.Value;
            bool stash = bag.IsStash;
            bag.ServerTakeAll(inventory, GetComponent<PlayerHotbar>());
            int leftover = bag.IsSpawned ? bag.GearTotal : 0;
            if (stash) { NoticeRpc($"Staff stash: ${cash}, {m} moss, {c} crystal. \"Property of Management. Finders keepers is not policy.\""); return; }
            NoticeRpc($"You took the lost bag: {m} moss, {c} crystal" + (g > 0 ? $", {g - leftover} gear" : "") + (leftover > 0 ? $" ({leftover} gear left behind: hotbar full)" : ""));
        }

        /// <summary>
        /// Front desk (GDD 3.24): settle tonight's rent and unlock the room. Enough money: pay and the bed stays.
        /// Not enough: nothing is paid, the door still opens, but the bed is gone (the floor is complimentary).
        /// </summary>
        [Rpc(SendTo.Server)]
        void PayRentRpc()
        {
            if (health != null && health.IsDown) return;
            if (CabinController.Current != CabinController.DayPhase.Evening) return;
            var led = GetComponent<PlayerLedger>();
            if (led == null || led.Asleep.Value || led.RoomOpen.Value) return;
            if (Vector3.Distance(transform.position, Hotel.HubCenter) > 25f) return;
            int rent = Market.RentTonight();
            led.LastRent.Value = rent;
            if (led.Money.Value >= rent)
            {
                led.Money.Value -= rent;
                led.HasBed.Value = true; led.Unpaid.Value = false; led.RoomOpen.Value = true;
                var st = GetComponent<PlayerStats>();
                if (st != null) st.ServerRentPaid();
                NoticeRpc($"Rent paid: ${rent}. Your room is unlocked: press [E] on your door to open it. Enjoy your stay. Indefinitely.");
                DeskBellRpc(0, transform.position);
            }
            else
            {
                led.HasBed.Value = false; led.Unpaid.Value = true; led.RoomOpen.Value = true;
                NoticeRpc("Insufficient funds. Your room is unlocked; your bed is not. The floor is complimentary. Press [E] on your door to open it.");
            }
        }

        /// <summary>Reception: sell one carried sample at Buck's Market (host checks everything).</summary>
        [Rpc(SendTo.Server)]
        void SellRpc(byte typeByte)
        {
            if (health != null && health.IsDown) return;
            var clock = DayClock.Instance;
            if (clock == null || clock.Running) return;
            var led = GetComponent<PlayerLedger>();
            if (led == null || led.Asleep.Value) return;
            if (Vector3.Distance(transform.position, Hotel.HubCenter) > 25f) return;
            var type = (ItemType)typeByte;
            if (Market.ServerSell(GetComponent<PlayerInventory>(), led, type, out int price))
                NoticeRpc($"Sold 1 {Market.ItemName(type)} for ${price}");
        }

        /// <summary>Reception: sell the carried lost item (GDD 3.28); the host checks everything. Worn items fetch less.</summary>
        [Rpc(SendTo.Server)]
        void SellItemRpc()
        {
            if (health != null && health.IsDown) return;
            var clock = DayClock.Instance;
            if (clock == null || clock.Running) return;
            var led = GetComponent<PlayerLedger>();
            if (led == null || led.Asleep.Value) return;
            if (Vector3.Distance(transform.position, Hotel.HubCenter) > 25f) return;
            int total = 0, count = led.LostItemsCount.Value; string soldLine = "";
            if (led.LostEarnings.Value > 0) { total += led.LostEarnings.Value; led.LostEarnings.Value = 0; led.LostItemsCount.Value = 0; }
            var item = PartItem.HeldPartOf(OwnerClientId);
            if (item != null && item.IsCollectible && item.Lifted)
            {
                int price = item.SellPrice; var def = item.Def; int wear = item.Wear.Value;
                total += price; count++;
                item.NetworkObject.Despawn(true);
                soldLine = wear >= 2 ? $"Sold the {def.Name} - \"it has character\", says Buck. "
                         : def.Rarity >= Rarity.Epic ? $"Buck studies the {def.Name} for a long time. " : "";
            }
            if (total <= 0) return;
            led.Money.Value += total;
            NoticeRpc($"{soldLine}Paid ${total} for {count} lost item{(count == 1 ? "" : "s")}" + (count >= 5 ? ". \"A delightful haul,\" says Buck." : ""));
        }

        /// <summary>Cave elevator basket (GDD 3.28): the carried lost item counts as sold at its current value; the pay waits at reception.</summary>
        [Rpc(SendTo.Server)]
        void DepositItemRpc()
        {
            if (health != null && health.IsDown) return;
            var led = GetComponent<PlayerLedger>();
            var basket = LostItemBasket.Instance;
            if (led == null || basket == null || Vector3.Distance(transform.position, basket.transform.position) > LostItemBasket.UseRange) return;
            var item = PartItem.HeldPartOf(OwnerClientId);
            if (item == null || !item.IsCollectible || !item.Lifted) return;
            int price = item.SellPrice; string name = item.Def.Name;
            led.LostEarnings.Value += price; led.LostItemsCount.Value++;
            item.NetworkObject.Despawn(true);
            NoticeRpc($"{name} in the basket (${price}). Collect your pay at reception.");
        }

        /// <summary>Front desk bell (rent paid / resort credit claimed), heard by everyone nearby.</summary>
        [Rpc(SendTo.Everyone)]
        void DeskBellRpc(byte which, Vector3 at) { CueAudio.PlayDeskBell(which, at); }

        /// <summary>Casino slot machine (GDD 3.31): everything is checked and rolled on the host.</summary>
        [Rpc(SendTo.Server)]
        void SlotSpinRpc(byte machine)
        {
            if (health != null && health.IsDown) return;
            var clock = DayClock.Instance;
            if (clock == null || clock.Running) return;   // the casino is only open in the morning and the evening
            var led = GetComponent<PlayerLedger>();
            if (led == null || led.Asleep.Value || machine >= SlotMachines.Count) return;
            SlotMachines.ServerSpin(this, led, (SlotMachineId)machine);
        }

        /// <summary>Everyone sees the pull: lever, spinning reels, flickering screens.</summary>
        [Rpc(SendTo.Everyone)]
        public void SlotResultRpc(byte machine, bool win, bool big, byte seed, Vector3 from)
        {
            var view = SlotMachineView.Get((SlotMachineId)machine);
            if (view != null) view.Play(win, big, seed, from);
        }

        /// <summary>Hotel shop: buy a minibar item onto the hotbar, or claim the reception credit. Everything is checked on the host.</summary>
        [Rpc(SendTo.Server)]
        void ShopRpc(bool credit, byte kindByte, byte supplementByte)
        {
            if (health != null && health.IsDown) return;
            var clock = DayClock.Instance;
            if (clock == null || clock.Running) return;   // the hotel is only open in the morning and the evening
            var led = GetComponent<PlayerLedger>();
            if (led == null || led.Asleep.Value) return;
            if (Vector3.Distance(transform.position, Hotel.HubCenter) > 25f) return;
            if (credit)
            {
                if (led.CreditClaimed.Value) return;
                led.CreditClaimed.Value = true;
                led.Money.Value += ShopInteractable.StartCredit;
                NoticeRpc($"Reception: ${ShopInteractable.StartCredit} resort credit. Enjoy your stay.");
                DeskBellRpc(1, transform.position);
                return;
            }
            if (supplementByte != 0)
            {
                var sup = GetComponent<PlayerSupplement>();
                var which = (Supplement)supplementByte;
                if (sup == null || sup.Profile == null) return;
                int sPrice = sup.Profile.Price(which);
                if (sPrice <= 0 || led.Money.Value < sPrice || !sup.ServerDrink(which)) return;
                led.Money.Value -= sPrice;
                NoticeRpc($"You drank {PlayerSupplement.Name(which)} (-${sPrice}). Results may vary.");
                return;
            }
            var kind = (GearKind)kindByte;
            int price = Gear.Price(kind);
            var hb = GetComponent<PlayerHotbar>();
            if (price <= 0 || hb == null || led.Money.Value < price || !hb.CanFit(kind)) return;
            led.Money.Value -= price;
            hb.ServerAdd(kind, 1);
            NoticeRpc($"Bought {Gear.Name(kind)} (-${price})");
        }

        [Rpc(SendTo.Server)]
        void EatRpc(NetworkObjectReference target)
        {
            if (health != null && health.IsDown) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            var m = no.GetComponent<Mushroom>();
            if (m == null || Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            m.ServerEat(GetComponent<PlayerEnergy>(), health, GetComponent<PlayerHallucination>());
            var st = GetComponent<PlayerStats>();
            if (st != null) st.ServerAddMushroom();
        }

        public void RequestPickup(Pickup pickup)
        {
            PickupRpc(new NetworkObjectReference(pickup.NetworkObject));
        }

        [Rpc(SendTo.Server)]
        void PickupRpc(NetworkObjectReference target)
        {
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            var pickup = no.GetComponent<Pickup>();
            if (pickup == null) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return; // basic anti-cheat
            inventory.ServerAdd(pickup.type, 1);
            var stats = GetComponent<PlayerStats>();
            if (stats != null) stats.ServerAddCollected(pickup.type == ItemType.Moss ? GameRules.MossPrice : GameRules.CrystalPrice);
            no.Despawn(true);
        }
    }
}
