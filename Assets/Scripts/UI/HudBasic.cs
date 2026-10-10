using RockBottom.Core;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.UI
{
    /// <summary>Throwaway IMGUI HUD for Prototype 0: clock, order list, prompt.</summary>
    public class HudBasic : MonoBehaviour
    {
        GUIStyle style, big;

        void OnGUI()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.LocalClient == null || nm.LocalClient.PlayerObject == null) return;
            var player = nm.LocalClient.PlayerObject;
            var inv = player.GetComponent<PlayerInventory>();
            var interactor = player.GetComponent<PlayerInteractor>();

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                style.normal.textColor = Color.white;
                big = new GUIStyle(style) { fontSize = 32, alignment = TextAnchor.UpperCenter };
            }

            var clock = DayClock.Instance;
            if (clock != null)
            {
                GUI.Label(new Rect(0, 10, Screen.width, 50), DayClock.Format(clock.Minutes.Value), big);
                if (clock.DayOver.Value)
                {
                    string msg = inv.OrderComplete ? "18:00 - Elevator. Order list complete: rent covered." : "18:00 - Elevator. Order list incomplete: shortfall added to debt.";
                    GUI.Label(new Rect(0, Screen.height * 0.4f, Screen.width, 60), msg, big);
                }
            }

            string list = "ORDER LIST\n" +
                          $"Moss sample   {inv.Moss.Value}/{inv.OrderMoss.Value}\n" +
                          $"Crystal       {inv.Crystal.Value}/{inv.OrderCrystal.Value}" +
                          (inv.OrderComplete ? "\nComplete" : "");
            GUI.Label(new Rect(10, 40, 360, 120), list, style);

            GUI.Label(new Rect(Screen.width / 2f - 4, Screen.height / 2f - 12, 20, 24), "+", style);
            if (interactor != null && !string.IsNullOrEmpty(interactor.PromptText))
            {
                var centered = new GUIStyle(style) { alignment = TextAnchor.UpperCenter };
                GUI.Label(new Rect(0, Screen.height / 2f + 20, Screen.width, 30), interactor.PromptText, centered);
            }
        }
    }
}
