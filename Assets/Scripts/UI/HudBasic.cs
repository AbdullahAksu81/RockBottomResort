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
        GUIStyle style, big, centered;
        int lastHealth = PlayerHealth.MaxHealth;
        float flash;
        bool showDirector;

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) showDirector = !showDirector; // Update, not OnGUI (OnGUI runs several times per frame)
            var nm = NetworkManager.Singleton;
            var clock = DayClock.Instance;
            // [N] hold / release the elevator (any player aboard; majority holds it until the timer ends).
            if (clock != null && clock.ElevatorOpen.Value && !clock.DayOver.Value && Elevator.Instance != null
                && Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
                Elevator.Instance.ToggleHoldRpc();
            if (nm == null || clock == null || !nm.IsServer) return;
            // Host-only for now; later replaced by the elevator vote.
            if (clock.DayOver.Value && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                DayManager.Instance.RequestNextDay();
            // Debug: F9 jumps to 18:00.
            if (!clock.DayOver.Value && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
                clock.ServerForceDayEnd();
        }

        void OnGUI()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.LocalClient == null || nm.LocalClient.PlayerObject == null) return;
            var player = nm.LocalClient.PlayerObject;
            var inv = player.GetComponent<PlayerInventory>();
            var led = player.GetComponent<PlayerLedger>();
            var interactor = player.GetComponent<PlayerInteractor>();
            var health = player.GetComponent<PlayerHealth>();
            var thrower = player.GetComponent<PlayerThrower>();
            var energy = player.GetComponent<PlayerEnergy>();

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                style.normal.textColor = Color.white;
                big = new GUIStyle(style) { fontSize = 32, alignment = TextAnchor.UpperCenter };
                centered = new GUIStyle(style) { alignment = TextAnchor.UpperCenter };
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
                GUI.Label(new Rect(Screen.width * 0.2f, 70, Screen.width * 0.6f, 120), "\"" + Director.LastAnnouncement + "\"", wrap);
            }
            // Host debug: F3 shows the hidden director state (GDD 3.15).
            if (showDirector && nm.IsServer && Director.Instance != null)
                GUI.Label(new Rect(10, Screen.height - 60, 700, 24), Director.Instance.DebugText, style);

            // Low energy: the edges of the screen darken, and the HUD says why the pickaxe stopped.
            if (energy != null && energy.Energy.Value < 25)
            {
                var prev = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, (1f - energy.Energy.Value / 25f) * 0.55f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prev;
                if (energy.Exhausted)
                    GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 40), "EXHAUSTED - eat a mushroom to mine or fight again", centered);
            }

            var cave = CaveGenerator.Instance;
            if (cave != null && cave.IsGenerated)
                GUI.Label(new Rect(10, Screen.height - 30, 600, 24), $"Cave seed {cave.CurrentSeed}  rooms {cave.RoomTotal}  check {cave.Checksum}", style);

            var clock = DayClock.Instance;
            if (clock != null)
                GUI.Label(new Rect(0, 10, Screen.width, 50), $"Day {clock.Day.Value}   {DayClock.Format(clock.Minutes.Value)}", big);

            string list = "ORDER LIST\n" +
                          $"Moss sample   {inv.Moss.Value}/{inv.OrderMoss.Value}\n" +
                          $"Crystal       {inv.Crystal.Value}/{inv.OrderCrystal.Value}" +
                          (inv.OrderComplete ? "\nComplete" : "") +
                          $"\n\nHealth {(health != null ? health.Health.Value : 0)}   Money ${led.Money.Value}   Debt ${led.Debt.Value}" +
                          $"\nEnergy {(energy != null ? energy.Energy.Value : 0)}   Lamp {(energy != null ? energy.Lamp.Value : 0)}%" +
                          $"\nGlow Sticks {(thrower != null ? thrower.GlowSticks.Value : 0)} (Q)   Rock: right click";
            GUI.Label(new Rect(10, 40, 420, 220), list, style);

            if (health != null && health.IsDown && !(clock != null && clock.DayOver.Value))
                GUI.Label(new Rect(0, Screen.height * 0.4f, Screen.width, 60), "YOU ARE DOWN - wait for your team or the next day", big);

            if (clock != null && clock.ElevatorOpen.Value && !clock.DayOver.Value && Elevator.Instance != null)
                DrawElevator(Elevator.Instance, player.transform.position, nm.IsServer);

            if (clock != null && clock.DayOver.Value)
            {
                DrawSettlement(clock, led, nm.IsServer);
                return;
            }

            GUI.Label(new Rect(Screen.width / 2f - 4, Screen.height / 2f - 12, 20, 24), "+", style);
            if (interactor != null && !string.IsNullOrEmpty(interactor.PromptText))
                GUI.Label(new Rect(0, Screen.height / 2f + 20, Screen.width, 30), interactor.PromptText, centered);
        }

        void DrawElevator(Elevator el, Vector3 playerPos, bool isHost)
        {
            bool aboard = Elevator.IsOnPad(playerPos);
            var red = new GUIStyle(big) { fontSize = 26 };
            red.normal.textColor = aboard ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.45f, 0.35f);
            string head = $"ELEVATOR DEPARTS IN {Mathf.CeilToInt(el.SecondsLeft.Value)} s";
            string sub = aboard ? "You are aboard." : "GET TO THE LOBBY PAD or you are left behind (samples lost)!";
            GUI.Label(new Rect(0, 60, Screen.width, 40), head, red);
            GUI.Label(new Rect(0, 100, Screen.width, 30), $"{sub}   Aboard {el.Aboard.Value}/{el.Alive.Value}   Hold votes {el.HoldVotes.Value}   [N] hold/release", centered);
        }

        void DrawSettlement(DayClock clock, PlayerLedger led, bool isHost)
        {
            GUI.Box(new Rect(Screen.width / 2f - 260, Screen.height / 2f - 170, 520, 340), GUIContent.none);
            string text =
                $"18:00 - ELEVATOR   (Day {clock.Day.Value} count)\n\n" +
                (led.LastComplete.Value
                    ? $"Order list complete: rent ${led.LastRent.Value} covered.\n"
                    : $"Order list incomplete: ${led.LastDebtAdded.Value} added to debt.\n") +
                (led.LeftBehind.Value ? $"LEFT BEHIND: you missed the elevator and lost {led.LostSamples.Value} samples.\n" : "") +
                $"Surplus sold:  +${led.LastSold.Value}\n" +
                $"Debt paid:     -${led.LastDebtPaid.Value}\n\n" +
                $"Money ${led.Money.Value}     Debt ${led.Debt.Value}\n\n" +
                (isHost ? "[Enter] Start next day" : "Waiting for the host to start the next day...");
            GUI.Label(new Rect(Screen.width / 2f - 240, Screen.height / 2f - 150, 480, 300), text, style);
        }
    }
}
