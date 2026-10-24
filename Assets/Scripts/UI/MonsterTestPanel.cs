using System.Collections.Generic;
using RockBottom.Core;
using RockBottom.Monsters;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.UI
{
    /// <summary>
    /// Test panel for the monster test scene (F2 shows and hides it; while it is open the cursor is free).
    /// Spawns monsters ahead of the player, adds / controls dummy players and has a few reset buttons. Host only.
    /// </summary>
    public class MonsterTestPanel : MonoBehaviour
    {
        public static bool Open = true;

        string status = "";
        Vector2 scroll;
        GUIStyle label, header, button, toggle;

        void Start() { ApplyCursor(); }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame) { Open = !Open; ApplyCursor(); }
            if (Open && (Cursor.lockState != CursorLockMode.None || !Cursor.visible)) ApplyCursor();   // the player script locks the cursor on spawn
        }

        void ApplyCursor()
        {
            Cursor.lockState = Open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = Open;
        }

        void Styles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            header = new GUIStyle(label) { fontSize = 15, fontStyle = FontStyle.Bold };
            header.normal.textColor = new Color(1f, 0.85f, 0.4f);
            button = new GUIStyle(GUI.skin.button) { fontSize = 14 };
            toggle = new GUIStyle(GUI.skin.toggle) { fontSize = 14 };
        }

        static NetworkObject LocalPlayer
        {
            get { var nm = NetworkManager.Singleton; return nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null; }
        }

        /// <summary>A floor point a few metres in front of the local player.</summary>
        static Vector3 Ahead(float metres)
        {
            var po = LocalPlayer; if (po == null) return Vector3.up;
            var f = po.transform.forward; f.y = 0f; f.Normalize();
            var p = po.transform.position + f * metres;
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 12f, ~0, QueryTriggerInteraction.Ignore)) p = h.point;
            return p;
        }

        void OnGUI()
        {
            if (!Open) { GUI.Label(new Rect(10, 10, 300, 24), "F2: test panel"); return; }
            Styles();
            var nm = NetworkManager.Singleton;
            var area = new Rect(10, 10, 340, Screen.height - 20);
            var prev = GUI.color;
            GUI.color = new Color(0.07f, 0.07f, 0.09f, 0.94f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = prev;
            GUILayout.BeginArea(new Rect(area.x + 8, area.y + 6, area.width - 16, area.height - 12));
            GUILayout.Label("MONSTER TEST  (F2 hides)", header);
            if (nm == null || !nm.IsServer) { GUILayout.Label("Waiting for the host to start...", label); GUILayout.EndArea(); return; }

            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label("Monsters (spawn 10 m ahead)", header);
            foreach (var def in MonsterRegistry.All)
            {
                if (def.id == "spider" || def.id == "bellboy") continue;   // they need the full cave spawner, not in this scene
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(def.label, button)) { MonsterRegistry.Spawn(def.id, Ahead(10f)); status = "Spawned " + def.label; }
                GUILayout.Label("alive: " + def.count(), label, GUILayout.Width(80));
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Clear all monsters", button)) status = "Removed " + ClearMonsters() + " monster(s)";

            GUILayout.Space(8);
            var shark = FindFirstObjectByType<StoneSharkAI>();
            GUILayout.Label("Stone Shark" + (shark != null ? "  [" + shark.DebugState + "]" : "  (none spawned)"), header);
            if (shark != null)
            {
                var meH = LocalPlayer != null ? LocalPlayer.GetComponent<PlayerHealth>() : null;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Surface (fin)", button)) shark.DebugSurface();
                if (GUILayout.Button("Dive", button)) shark.DebugDive();
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Attack ME (warn + bite)", button) && meH != null) { shark.DebugAttack(meH); status = "Shark hunts you"; }
                if (GUILayout.Button("Attack nearest dummy", button))
                {
                    DummyPlayer best = null; float bd = 1e9f;
                    foreach (var d in Roster.Dummies) if (d != null && LocalPlayer != null) { float dd = (d.transform.position - LocalPlayer.transform.position).sqrMagnitude; if (dd < bd) { bd = dd; best = d; } }
                    if (best != null) { shark.DebugAttack(best.GetComponent<PlayerHealth>()); status = "Shark hunts a dummy"; } else status = "No dummies";
                }
            }

            GUILayout.Space(8);
            GUILayout.Label("Dummy players (" + Roster.Dummies.Count + ")", header);
            if (GUILayout.Button("Add dummy (4 m ahead)", button)) AddDummy();
            if (GUILayout.Button("Remove all dummies", button)) RemoveDummies();
            GUILayout.Label("Behaviour:", label);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Stand", button)) SetMode(DummyPlayer.Mode.Stand);
            if (GUILayout.Button("Follow me", button)) SetMode(DummyPlayer.Mode.FollowHost);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Wander", button)) SetMode(DummyPlayer.Mode.Wander);
            if (GUILayout.Button("Watch monster", button)) SetMode(DummyPlayer.Mode.WatchMonster);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Shout (12 m)", button)) foreach (var d in Roster.Dummies) d.ServerShout(12f);
            if (GUILayout.Button("Shout (28 m)", button)) foreach (var d in Roster.Dummies) d.ServerShout(28f);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Bring dummies to me", button)) { int i = 0; foreach (var d in Roster.Dummies) d.ServerTeleport(Ahead(3f + i++ * 1.2f) + Vector3.up * 0.2f); }

            GUILayout.Space(8);
            GUILayout.Label("Me", header);
            var me = LocalPlayer != null ? LocalPlayer.GetComponent<PlayerHealth>() : null;
            if (GUILayout.Button("Reset my health and status", button) && me != null) { me.ServerReset(); status = "Reset"; }
            if (GUILayout.Button("Reset all dummies", button)) foreach (var d in Roster.Dummies) d.GetComponent<PlayerHealth>().ServerReset();
            if (GUILayout.Button("Back to start", button) && me != null) { Roster.Teleport(me, RockBottom.World.MonsterTestArena.StartPoint); }
            if (me != null) me.GodMode = GUILayout.Toggle(me.GodMode, " God mode (take no damage)", toggle);
            Balance.P.tickNeedsTeam = GUILayout.Toggle(Balance.P.tickNeedsTeam, " Neural Tick needs 2+ players", toggle);

            GUILayout.Space(8);
            GUILayout.Label(status, label);
            GUILayout.Label("Keys: WASD, mouse, LMB pickaxe, RMB throw rock, E use, F3 PS1 look, F1 dev panel", label);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void AddDummy()
        {
            var prefab = Resources.Load<GameObject>("Test/DummyPlayerNet");
            if (prefab == null) { status = "Dummy prefab missing (Resources/Test/DummyPlayerNet)"; return; }
            var go = Instantiate(prefab, Ahead(4f) + Vector3.up * 0.2f, Quaternion.identity);
            go.GetComponent<NetworkObject>().Spawn(true);
            status = "Dummy added";
        }

        void RemoveDummies()
        {
            foreach (var d in new List<DummyPlayer>(Roster.Dummies))
                if (d != null && d.IsSpawned) d.NetworkObject.Despawn(true);
            status = "Dummies removed";
        }

        void SetMode(DummyPlayer.Mode m) { foreach (var d in Roster.Dummies) d.mode = m; status = "Dummy mode: " + m; }

        static int ClearMonsters()
        {
            int n = 0;
            foreach (var b in FindObjectsByType<NetworkBehaviour>(FindObjectsSortMode.None))
            {
                if (b is DummyPlayer || b.GetComponent<DummyPlayer>() != null) continue;
                if (!(b is IMeleeTarget) && !(b is SpiderAI) && !(b is BellboyAI)) continue;
                if (b.IsSpawned) { b.NetworkObject.Despawn(true); n++; }
            }
            return n;
        }
    }
}
