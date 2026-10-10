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

        void Update()
        {
            var nm = NetworkManager.Singleton;
            var clock = DayClock.Instance;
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

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                style.normal.textColor = Color.white;
                big = new GUIStyle(style) { fontSize = 32, alignment = TextAnchor.UpperCenter };
                centered = new GUIStyle(style) { alignment = TextAnchor.UpperCenter };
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
                          $"\n\nMoney ${led.Money.Value}   Debt ${led.Debt.Value}";
            GUI.Label(new Rect(10, 40, 360, 160), list, style);

            if (clock != null && clock.DayOver.Value)
            {
                DrawSettlement(clock, led, nm.IsServer);
                return;
            }

            GUI.Label(new Rect(Screen.width / 2f - 4, Screen.height / 2f - 12, 20, 24), "+", style);
            if (interactor != null && !string.IsNullOrEmpty(interactor.PromptText))
                GUI.Label(new Rect(0, Screen.height / 2f + 20, Screen.width, 30), interactor.PromptText, centered);
        }

        void DrawSettlement(DayClock clock, PlayerLedger led, bool isHost)
        {
            GUI.Box(new Rect(Screen.width / 2f - 260, Screen.height / 2f - 170, 520, 340), GUIContent.none);
            string text =
                $"18:00 - ELEVATOR   (Day {clock.Day.Value} count)\n\n" +
                (led.LastComplete.Value
                    ? $"Order list complete: rent ${led.LastRent.Value} covered.\n"
                    : $"Order list incomplete: ${led.LastDebtAdded.Value} added to debt.\n") +
                $"Surplus sold:  +${led.LastSold.Value}\n" +
                $"Debt paid:     -${led.LastDebtPaid.Value}\n\n" +
                $"Money ${led.Money.Value}     Debt ${led.Debt.Value}\n\n" +
                (isHost ? "[Enter] Start next day" : "Waiting for the host to start the next day...");
            GUI.Label(new Rect(Screen.width / 2f - 240, Screen.height / 2f - 150, 480, 300), text, style);
        }
    }
}
