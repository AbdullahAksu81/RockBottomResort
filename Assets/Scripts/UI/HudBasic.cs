using RockBottom.Core;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.UI
{
    /// <summary>Throwaway IMGUI HUD for Prototype 0: clock, order list, money/debt, prompt, end-of-day count.</summary>
    public class HudBasic : MonoBehaviour
    {
        GUIStyle style, big, centered, small14;
        int lastHealth = PlayerHealth.MaxHealth;
        float flash;

        void Update()
        {
            if (DevPanel.Open) return; // typing in the developer panel must not trigger game keys
            if (SessionFlow.PlayerBlocked || PauseMenu.Open) return;
            var nm = NetworkManager.Singleton;
            var clock = DayClock.Instance;
            // [N] hold / release the elevator (any player aboard; majority holds it until the timer ends).
            if (clock != null && clock.ElevatorOpen.Value && !clock.DayOver.Value && Elevator.Instance != null
                && Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
                Elevator.Instance.ToggleHoldRpc();
            if (nm == null || clock == null || !nm.IsServer) return;
            // Host fallback (AFK players): [Enter] ends the evening, or forces the descent in the morning.
            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame && !SessionFlow.JustStartedPlaying)   // the Enter that skipped the boat arrival must not also send the elevator down
            {
                if (clock.DayOver.Value) DayManager.Instance.RequestNextDay();
                else if (!clock.Started.Value && CabinController.Instance != null) CabinController.Instance.ServerRequestDescend(true, nm.LocalClientId);
            }
        }

        /// <summary>Label with a dark drop shadow so text stays readable over any background.</summary>
        static void Lbl(Rect r, string text, GUIStyle s)
        {
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, s);
            GUI.color = prev;
            GUI.Label(r, text, s);
        }

        void OnGUI()
        {
            var oldMatrix = GUI.matrix;
            GUI.matrix = HudSway.Matrix() * oldMatrix;
            try { DrawHud(); } finally { GUI.matrix = oldMatrix; }
        }

        void DrawHud()
        {
            if (CaveWrapUp.Active || SessionFlow.PlayerBlocked) return;
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.LocalClient == null || nm.LocalClient.PlayerObject == null) return;
            var player = nm.LocalClient.PlayerObject;
            var inv = player.GetComponent<PlayerInventory>();
            var led = player.GetComponent<PlayerLedger>();
            var interactor = player.GetComponent<PlayerInteractor>();
            var health = player.GetComponent<PlayerHealth>();
            var hotbar = player.GetComponent<PlayerHotbar>();
            var energy = player.GetComponent<PlayerEnergy>();
            var sup = player.GetComponent<PlayerSupplement>();

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                style.normal.textColor = Color.white;
                big = new GUIStyle(style) { fontSize = 32, alignment = TextAnchor.UpperCenter };
                centered = new GUIStyle(style) { alignment = TextAnchor.UpperCenter };
                small14 = new GUIStyle(style) { fontSize = 14 };
            }

            if (health != null)
            {
                if (health.Health.Value < lastHealth) flash = 0.45f;
                lastHealth = health.Health.Value;
                if (flash > 0f)
                {
                    var prev = GUI.color;
                    GUI.color = new Color(0.8f, 0f, 0f, flash);
                    GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                    GUI.color = prev;
                    flash -= Time.deltaTime;
                }
            }

            // Alarm announcement banner (Buck's PA), visible for 8 s.
            if (Time.time - Director.LastAnnouncementTime < 8f && !string.IsNullOrEmpty(Director.LastAnnouncement))
            {
                var wrap = new GUIStyle(centered) { wordWrap = true, fontSize = 20 };
                wrap.normal.textColor = new Color(1f, 0.85f, 0.4f);
                Lbl(new Rect(Screen.width * 0.2f, 108, Screen.width * 0.6f, 100), "\"" + Director.LastAnnouncement + "\"", wrap);
            }
            // Host debug (developer panel toggle): the hidden director state (GDD 3.15).
            if (DevPanel.ShowDirector && nm.IsServer && Director.Instance != null)
                Lbl(new Rect(10, Screen.height - 84, 1000, 24), Director.Instance.DebugText, small14);

            // Low energy: the edges of the screen darken, and the HUD says why the pickaxe stopped.
            if (energy != null && energy.Energy.Value < 25)
            {
                var prev = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, (1f - energy.Energy.Value / 25f) * 0.55f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prev;
                if (energy.Exhausted)
                    Lbl(new Rect(0, Screen.height * 0.3f, Screen.width, 40), "EXHAUSTED - eat a mushroom to mine or fight again", centered);
            }

            var cave = CaveGenerator.Instance;
            Lbl(new Rect(10, Screen.height - 82, 440, 48), "LMB use item   RMB throw rock   E interact\n1-4 / wheel hotbar   Q last   F1 dev panel", small14);
            if (cave != null && cave.IsGenerated)
                Lbl(new Rect(10, Screen.height - 30, 600, 24), $"Cave seed {cave.CurrentSeed}  rooms {cave.RoomTotal}  check {cave.Checksum}", small14);

            var clock = DayClock.Instance;
            var prog = CaveProgress.Instance;
            if (clock != null)
            {
                Lbl(new Rect(0, 10, Screen.width, 50), $"Day {clock.Day.Value}   {DayClock.Format(clock.Minutes.Value)}", big);
                if (prog != null)
                    Lbl(new Rect(0, 52, Screen.width, 26),
                        $"Cave {prog.Cave.Value}  -  Floor {prog.Floor.Value}/{CaveProgress.FloorsPerCave}" +
                        (prog.Floor.Value == prog.OpenFloors.Value ? "" : "   (cleared floor: no parts here)"), centered);
                if (prog != null && prog.Floor.Value == prog.OpenFloors.Value)
                    Lbl(new Rect(0, 76, Screen.width, 26),
                        "Floor parts:  " + FloorParts.Line(prog.PartsNeed, prog.PartsHave.Value, "  |  "), centered);
            }

            string list = "SAMPLES\n" +
                          $"Moss sample   {inv.Moss.Value}\n" +
                          $"Crystal       {inv.Crystal.Value}" +
                          (inv.Moss.Value + inv.Crystal.Value > 0 ? $"   (worth ~${Market.Worth(inv)})" : "") +
                          $"\n\nHealth {(health != null ? health.Health.Value : 0)}{(health != null && health.Invulnerable.Value ? " (test: invulnerable)" : "")}   Money ${led.Money.Value}{(led.LostEarnings.Value > 0 ? $" (+${led.LostEarnings.Value} at reception)" : "")}" +
                          $"\nRent tonight ${Market.RentTonight()}" +
                          $"\nEnergy {(energy != null ? energy.Energy.Value : 0)}   Lamp {(energy != null ? energy.Lamp.Value : 0)}%" +
                          (sup != null && sup.Current != Supplement.None ? $"\nSupplement: {PlayerSupplement.Name(sup.Current)}" : "") +
                          (DayModifierState.Instance != null && DayModifierState.Instance.Current != DayModifier.None ? $"\nActivity: {DayModifierState.Name(DayModifierState.Instance.Current)}" : "");
            int listLines = 1 + list.Split('\n').Length;
            GUI.Box(new Rect(6, 40, 380, listLines * 25f + 8f), GUIContent.none);
            Lbl(new Rect(14, 44, 366, listLines * 25f), list, style);

            DrawHotbar(hotbar);
            DrawAmmo(hotbar, player.GetComponent<PlayerGun>());

            if (health != null && health.IsDown && !(clock != null && clock.DayOver.Value))
                Lbl(new Rect(0, Screen.height * 0.4f, Screen.width, 60), "YOU ARE DOWN - wait for your team or the next day", big);

            if (clock != null && clock.ElevatorOpen.Value && !clock.DayOver.Value && Elevator.Instance != null)
                DrawElevator(Elevator.Instance, player.transform.position, nm.IsServer);

            var ctl = CabinController.Instance;
            bool busy = ctl != null && ctl.Busy.Value;
            if (clock != null && clock.DayOver.Value && !busy) DrawSettlement(clock, led, nm.IsServer);
            if (clock != null && !clock.Started.Value && !clock.DayOver.Value && !busy)
                Lbl(new Rect(0, 108, Screen.width, 80),
                    $"MORNING IN THE HOTEL - Day {clock.Day.Value}\nWalk into the elevator (north wall). Pull the lever to pick the floor, then press the button when everyone is inside.\n" +
                    (nm.IsServer ? "Host: [Enter] forces the descent." : ""), centered);
            if (ctl != null && ctl.Riding.Value)
                Lbl(new Rect(0, Screen.height * 0.12f, Screen.width, 40), ctl.RideDown.Value ? "Descending..." : "Ascending...", big);
            if (led.Asleep.Value)
            {
                var prev = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.88f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prev;
                Lbl(new Rect(0, Screen.height * 0.38f, Screen.width, 60),
                    $"Sleeping...  ({(ctl != null ? ctl.Sleepers.Value : 0)}/{(ctl != null ? ctl.PlayerCount.Value : 0)} asleep)", big);
            }

            Lbl(new Rect(Screen.width / 2f - 4, Screen.height / 2f - 12, 20, 24), "+", style);
            if (interactor != null && !string.IsNullOrEmpty(interactor.PromptText))
                Lbl(new Rect(0, Screen.height / 2f + 20, Screen.width, 30), interactor.PromptText, centered);
            if (!string.IsNullOrEmpty(RockBottom.Player.FirstPersonPlayer.RopeNotice))
                Lbl(new Rect(0, Screen.height / 2f + 90, Screen.width, 30), RockBottom.Player.FirstPersonPlayer.RopeNotice, centered);
            if (interactor != null && !string.IsNullOrEmpty(interactor.NoticeText))
                Lbl(new Rect(0, Screen.height / 2f + 56, Screen.width, 30), interactor.NoticeText, centered);
            var carried = RockBottom.World.PartItem.HeldPartOf(player.OwnerClientId);
            if (carried != null)
            {
                string how = carried.IsCollectible ? $"worth ${carried.SellPrice}, sell it at reception"
                           : carried.CarriersNeeded == 2 && !carried.Lifted ? "waiting for a second player" : "carry it into the elevator";
                Lbl(new Rect(0, Screen.height / 2f + 92, Screen.width, 30), $"Carrying {carried.DisplayName} - {how}   [F] drop", centered);
            }
        }

        /// <summary>Above the hotbar while a gun is selected: rounds in the gun / its size, spare rounds, reload progress.</summary>
        void DrawAmmo(PlayerHotbar hotbar, PlayerGun gun)
        {
            if (hotbar == null) return;
            var kind = hotbar.SelectedKind;
            int slot = hotbar.Selected.Value;
            if (!Gear.IsGun(kind) || slot < 0 || slot >= hotbar.Items.Count) return;
            var s = hotbar.Items[slot];
            int reserve = hotbar.Reserve(kind);
            bool reloading = gun != null && gun.ReloadProgress.Value > 0f;
            string text = reloading ? $"RELOADING {Mathf.RoundToInt(gun.ReloadProgress.Value * 100f)}%" : s.ammo > 0 ? $"{s.ammo} / {Gear.Capacity(kind)}" : reserve > 0 ? "RELOADING" : "EMPTY";
            var st = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            st.normal.textColor = s.ammo > 0 && !reloading ? Color.white : new Color(1f, 0.55f, 0.3f);
            Lbl(new Rect(0, Screen.height - 56f - 14f - 40f, Screen.width, 32f), text + $"     spare {reserve}", st);
        }

        void DrawHotbar(PlayerHotbar hotbar)
        {
            if (hotbar == null || hotbar.Items.Count < PlayerHotbar.Slots) return;
            const float w = 112f, h = 56f, gap = 6f;
            float total = PlayerHotbar.Slots * w + (PlayerHotbar.Slots - 1) * gap;
            float x0 = (Screen.width - total) / 2f, y = Screen.height - h - 14f;
            var small = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            for (int i = 0; i < PlayerHotbar.Slots; i++)
            {
                var slot = hotbar.Items[i];
                var r = new Rect(x0 + i * (w + gap), y, w, h);
                bool sel = hotbar.Selected.Value == i;
                var prev = GUI.color;
                GUI.color = sel ? new Color(1f, 0.85f, 0.3f, 0.95f) : new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = prev;
                small.normal.textColor = sel ? Color.black : Color.white;
                var kind = (GearKind)slot.kind;
                string label = kind == GearKind.None ? "-" : Gear.ShortName(kind) + (Gear.MaxStack(kind) > 1 ? $" x{slot.count}" : "");
                Lbl(r, $"{i + 1}\n{label}", small);
            }
        }

        void DrawElevator(Elevator el, Vector3 playerPos, bool isHost)
        {
            bool aboard = Elevator.IsOnPad(playerPos);
            var red = new GUIStyle(big) { fontSize = 26 };
            red.normal.textColor = aboard ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.45f, 0.35f);
            string head = $"ELEVATOR DEPARTS IN {Mathf.CeilToInt(el.SecondsLeft.Value)} s";
            string sub = aboard ? "You are aboard." : "GET INTO THE ELEVATOR or you are left behind (samples lost)!";
            Lbl(new Rect(0, 190, Screen.width, 40), head, red);
            Lbl(new Rect(0, 228, Screen.width, 30), $"{sub}   Aboard {el.Aboard.Value}/{el.Alive.Value}   Hold votes {el.HoldVotes.Value}   [N] hold/release", centered);
        }

        void DrawSettlement(DayClock clock, PlayerLedger led, bool isHost)
        {
            var prog = CaveProgress.Instance;
            var ctl = CabinController.Instance;
            var local = NetworkManager.Singleton.LocalClient.PlayerObject;
            float w = 520f, x = Screen.width - w - 20f;
            GUI.Box(new Rect(x, 70, w, Screen.height - 140f), GUIContent.none);
            string text =
                $"18:00 - ELEVATOR   (Day {clock.Day.Value} count)\n\n" +
                (led.LeftBehind.Value ? $"LEFT BEHIND: you missed the elevator and lost {led.LostSamples.Value} samples.\n" : "") +
                $"Tonight's rent: ${Market.RentTonight()}  (pay at the front desk to unlock your room, door {led.Room.Value % 4 + 1})\n" +
                $"Money ${led.Money.Value}\n" +
                (local != null ? $"Samples: {local.GetComponent<PlayerInventory>().Moss.Value} moss, {local.GetComponent<PlayerInventory>().Crystal.Value} crystal (worth ~${Market.Worth(local.GetComponent<PlayerInventory>())})\n" : "") +
                (led.Money.Value + (local != null ? Market.Worth(local.GetComponent<PlayerInventory>()) : 0) < Market.RentTonight()
                    ? "Not enough to cover the rent, even if you sell everything: ask a friend ([J] gives $10, hold to repeat) or sleep on the floor.\n"
                    : "Sell samples at the reception desk, then pay the rent at the front desk. Prices fall with every unit sold.\n") + "\n";
            if (prog != null)
            {
                text += prog.Floor.Value != prog.OpenFloors.Value && !prog.LastUnlocked.Value
                    ? "Cleared floor: no mechanical parts to deliver here.\n"
                    : prog.LastPartsComplete.Value
                        ? "TEAM: the floor's mechanical part list is complete!\n"
                        : "Floor parts:  " + FloorParts.Line(prog.PartsNeed, prog.PartsHave.Value, "  |  ") + "\n";
                text += $"(you carried {local.GetComponent<PlayerInventory>().Parts.Value} part units today)\n";
                if (prog.CaveComplete.Value)
                    text += $"\n*** CAVE {prog.Cave.Value} COMPLETE ***\nThe boat is waiting. (Prototype: Cave {prog.Cave.Value + 1} starts after you sleep.)\n";
                else
                {
                    if (prog.LastUnlocked.Value) text += $"FLOOR {prog.OpenFloors.Value} UNLOCKED!\n";
                    text += $"\nTomorrow: pull the elevator lever to pick the floor (open 1-{prog.OpenFloors.Value}).\n";
                }
            }
            text += "\nSUBJECT REPORT\n";
            foreach (var st in Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.InstanceID))
            {
                var inv = st.GetComponent<PlayerInventory>();
                bool me = st.OwnerClientId == NetworkManager.Singleton.LocalClientId;
                text += $"{(me ? "You" : PlayerAppearance.NameOf(st.OwnerClientId))}: ${st.Collected.Value} collected, noise {st.Noise.Value}, ran {st.RunSeconds.Value}s, {st.Mushrooms.Value} mushrooms, {st.Damage.Value} dmg taken, {st.Revives.Value} revives, {(inv != null ? inv.Parts.Value : 0)} part units\n";
                var aw = (Award)st.AwardWon.Value;
                if (aw != Award.None) text += $"   * {PlayerStats.Title(aw)}: \"{PlayerStats.BuckLine(aw)}\" - Mr. Vale\n";
            }
            text += $"\nGo to bed: your room is behind door {led.Room.Value % 4 + 1} on the east side, press [E] on the door to open it, then [E] on the bed.   Asleep {(ctl != null ? ctl.Sleepers.Value : 0)}/{(ctl != null ? ctl.PlayerCount.Value : 0)}\n";
            if (isHost) text += "Host: [Enter] skips to the morning.";
            Lbl(new Rect(x + 15f, 80, w - 30f, Screen.height - 160f), text, style);
        }
    }
}
