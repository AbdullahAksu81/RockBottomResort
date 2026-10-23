using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using RockBottom.Core;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Sends control frames between machines so a monster can make one player's keys drive another player's body.
    /// No prefab changes: it rides on NGO named messages and a small driver object that creates itself.
    ///
    /// Host API:
    ///   ServerSteer(controller, body)     the controller's keyboard and mouse now drive the body's player (Ruh Değiştirici calls it twice for a swap)
    ///   ServerBeginScripted(body) + ServerPushScripted(body, frame)   scripted input from the host's own code (Neural Tick)
    ///   ServerRelease(body)               give the body back to its owner
    /// The body's owner machine runs the movement as usual, only the source of the frames changes (see PlayerControls.SetOverride).
    /// </summary>
    public static class InputRelay
    {
        const string MsgSend = "rb.in.send";     // host -> controller: start or stop streaming your own frames
        const string MsgOverride = "rb.in.ovr";  // host -> body owner: start or stop taking outside frames
        const string MsgFrame = "rb.in.frame";   // controller -> host
        const string MsgDrive = "rb.in.drive";   // host -> body owner
        const string MsgPull = "rb.in.pull";     // host -> player: walk toward this point (Disco Eye)

        /// <summary>How often a controller streams its input, per second.</summary>
        public const float SendRate = 30f;

        static readonly Dictionary<ulong, ulong> routes = new Dictionary<ulong, ulong>(); // controller -> body (host only)
        static readonly HashSet<ulong> scripted = new HashSet<ulong>();                    // bodies driven by host code (host only)
        static bool registered;
        static bool sending;                                                              // this machine is a controller right now
        static PlayerControls.Frame acc;
        static float nextSend;

        // ================= host API =================

        public static void ServerSteer(ulong controllerClientId, ulong bodyClientId)
        {
            if (!IsServer || controllerClientId == bodyClientId) return;
            routes[controllerClientId] = bodyClientId;
            Deliver(controllerClientId, MsgSend, w => w.WriteValueSafe(true));      // no-op for a dummy controller (it injects its own frames)
            var db = Roster.DummyOf(bodyClientId);
            if (db != null) db.SetSteered(true);
            else Deliver(bodyClientId, MsgOverride, w => w.WriteValueSafe(true));
        }

        /// <summary>Host: pull this player toward a point for the next half second. Call it again to keep pulling.</summary>
        public static void ServerPull(ulong clientId, Vector3 target, float speed = 1f)
        {
            if (!IsServer) return;
            var d = Roster.DummyOf(clientId);
            if (d != null) { d.SetPull(target, speed); return; }
            Deliver(clientId, MsgPull, w => { w.WriteValueSafe(target); w.WriteValueSafe(speed); }, NetworkDelivery.UnreliableSequenced);
        }

        public static void ServerBeginScripted(ulong bodyClientId)
        {
            if (!IsServer) return;
            scripted.Add(bodyClientId);
            var db = Roster.DummyOf(bodyClientId);
            if (db != null) db.SetSteered(true);
            else Deliver(bodyClientId, MsgOverride, w => w.WriteValueSafe(true));
        }

        public static void ServerPushScripted(ulong bodyClientId, in PlayerControls.Frame frame)
        {
            if (!IsServer || !scripted.Contains(bodyClientId)) return;
            var f = frame;
            DeliverFrame(bodyClientId, f);
        }

        /// <summary>Whoever was steering this body (a player or the host's script) stops; the owner gets the body back.</summary>
        public static void ServerRelease(ulong bodyClientId)
        {
            if (!IsServer) return;
            var stopped = new List<ulong>();
            foreach (var kv in routes) if (kv.Value == bodyClientId) stopped.Add(kv.Key);
            foreach (var c in stopped)
            {
                routes.Remove(c);
                if (!routes.ContainsKey(c)) Deliver(c, MsgSend, w => w.WriteValueSafe(false));
            }
            scripted.Remove(bodyClientId);
            var db = Roster.DummyOf(bodyClientId);
            if (db != null) db.SetSteered(false);
            else Deliver(bodyClientId, MsgOverride, w => w.WriteValueSafe(false));
        }

        /// <summary>Host: is this id the controller of some steered body?</summary>
        public static bool ServerIsController(ulong controllerClientId) => routes.ContainsKey(controllerClientId);

        /// <summary>Host: a dummy controller's frame goes to the body it steers (a real controller streams over the network instead).</summary>
        public static void ServerInjectFrame(ulong controllerClientId, in PlayerControls.Frame frame)
        {
            if (!IsServer || !routes.TryGetValue(controllerClientId, out ulong body)) return;
            var f = frame;
            DeliverFrame(body, f);
        }

        static void DeliverFrame(ulong body, PlayerControls.Frame f)
        {
            var d = Roster.DummyOf(body);
            if (d != null) { d.PushFrame(f); return; }
            Deliver(body, MsgDrive, w => WriteFrame(w, f), NetworkDelivery.UnreliableSequenced);
        }

        /// <summary>Is someone (player or script) steering this body?</summary>
        public static bool ServerIsSteered(ulong bodyClientId)
        {
            if (scripted.Contains(bodyClientId)) return true;
            foreach (var kv in routes) if (kv.Value == bodyClientId) return true;
            return false;
        }

        /// <summary>Clear everything (new day, host shutting down).</summary>
        public static void ServerReleaseAll()
        {
            if (!IsServer) { routes.Clear(); scripted.Clear(); return; }
            var bodies = new HashSet<ulong>(scripted);
            foreach (var kv in routes) bodies.Add(kv.Value);
            foreach (var b in bodies) ServerRelease(b);
            routes.Clear(); scripted.Clear();
        }

        // ================= plumbing =================

        static NetworkManager NM => NetworkManager.Singleton;
        static bool IsServer => NM != null && NM.IsServer;

        static void Deliver(ulong clientId, string name, System.Action<FastBufferWriter> write, NetworkDelivery delivery = NetworkDelivery.ReliableSequenced)
        {
            if (NM == null || !NM.IsListening) return;
            if (Roster.IsDummy(clientId)) return;
            if (clientId == NM.LocalClientId)
            {
                // Same machine (the host steering itself or being steered): no network hop, run the handler directly.
                using (var w = new FastBufferWriter(64, Allocator.Temp))
                {
                    write(w);
                    using (var r = new FastBufferReader(w, Allocator.Temp)) HandleClientSide(name, r);
                }
                return;
            }
            using (var w = new FastBufferWriter(64, Allocator.Temp))
            {
                write(w);
                NM.CustomMessagingManager.SendNamedMessage(name, clientId, w, delivery);
            }
        }

        static void HandleClientSide(string name, FastBufferReader r)
        {
            var local = NM != null && NM.LocalClient != null ? NM.LocalClient.PlayerObject : null;
            if (name == MsgSend)
            {
                r.ReadValueSafe(out bool on);
                sending = on; acc = default;
                if (on && local != null) PlayerControls.Of(local);
            }
            else if (name == MsgOverride)
            {
                r.ReadValueSafe(out bool on);
                if (local != null) PlayerControls.Of(local).SetOverride(on);
            }
            else if (name == MsgPull)
            {
                r.ReadValueSafe(out Vector3 t); r.ReadValueSafe(out float sp);
                if (local != null) PlayerControls.Of(local).SetPull(t, sp);
            }
            else if (name == MsgDrive)
            {
                ReadFrame(r, out var f);
                if (local != null) PlayerControls.Of(local).PushOverride(f);
            }
        }

        internal static void Register()
        {
            if (registered || NM == null || !NM.IsListening) return;
            registered = true;
            var cm = NM.CustomMessagingManager;
            cm.RegisterNamedMessageHandler(MsgSend, (s, r) => HandleClientSide(MsgSend, r));
            cm.RegisterNamedMessageHandler(MsgOverride, (s, r) => HandleClientSide(MsgOverride, r));
            cm.RegisterNamedMessageHandler(MsgDrive, (s, r) => HandleClientSide(MsgDrive, r));
            cm.RegisterNamedMessageHandler(MsgPull, (s, r) => HandleClientSide(MsgPull, r));
            cm.RegisterNamedMessageHandler(MsgFrame, OnHostReceivedFrame);
            NM.OnClientDisconnectCallback += OnDisconnected;
        }

        internal static void Unregister()
        {
            if (!registered) return;
            registered = false; sending = false; acc = default;
            routes.Clear(); scripted.Clear();
            if (NM != null) NM.OnClientDisconnectCallback -= OnDisconnected;
        }

        static void OnDisconnected(ulong clientId)
        {
            if (!IsServer) return;
            ServerRelease(clientId);                       // nobody steers a body that left
            if (routes.Remove(clientId)) { }               // and a leaving controller stops steering
            var bodies = new List<ulong>();
            foreach (var kv in routes) if (kv.Key == clientId) bodies.Add(kv.Value);
            foreach (var b in bodies) ServerRelease(b);
        }

        static void OnHostReceivedFrame(ulong sender, FastBufferReader r)
        {
            if (!IsServer) return;
            ReadFrame(r, out var f);
            if (!routes.TryGetValue(sender, out ulong body)) return;   // not a controller: ignore
            DeliverFrame(body, f);
        }

        /// <summary>Controller side, called every frame by the driver: batch the local frames and send them at SendRate.</summary>
        internal static void ControllerTick()
        {
            if (!sending || NM == null || !NM.IsListening) return;
            var local = NM.LocalClient != null ? NM.LocalClient.PlayerObject : null;
            if (local == null) return;
            var pc = PlayerControls.Of(local);
            var f = pc.LocalGated;   // zero while a menu is open: the partner stands still
            acc.move = f.move;
            acc.look += f.look;
            acc.sprintHeld = f.sprintHeld; acc.crouchHeld = f.crouchHeld; acc.interactHeld = f.interactHeld;
            acc.jumpPressed |= f.jumpPressed; acc.primaryPressed |= f.primaryPressed; acc.secondaryPressed |= f.secondaryPressed;
            acc.interactPressed |= f.interactPressed; acc.dropPressed |= f.dropPressed;
            if (Time.unscaledTime < nextSend) return;
            nextSend = Time.unscaledTime + 1f / SendRate;
            var send = acc; acc.look = Vector2.zero;
            acc.jumpPressed = acc.primaryPressed = acc.secondaryPressed = acc.interactPressed = acc.dropPressed = false;

            if (NM.IsServer) { OnHostReceivedFrame(NM.LocalClientId, ToReader(send)); return; }
            using (var w = new FastBufferWriter(32, Allocator.Temp))
            {
                WriteFrame(w, send);
                NM.CustomMessagingManager.SendNamedMessage(MsgFrame, NetworkManager.ServerClientId, w, NetworkDelivery.UnreliableSequenced);
            }
        }

        static FastBufferReader ToReader(PlayerControls.Frame f)
        {
            using (var w = new FastBufferWriter(32, Allocator.Temp))
            {
                WriteFrame(w, f);
                return new FastBufferReader(w, Allocator.Temp);
            }
        }

        // ---- wire format: 2 sbyte move, 2 float look, 1 byte flags ----
        static void WriteFrame(FastBufferWriter w, PlayerControls.Frame f)
        {
            w.WriteValueSafe((sbyte)Mathf.RoundToInt(Mathf.Clamp(f.move.x, -1f, 1f) * 127f));
            w.WriteValueSafe((sbyte)Mathf.RoundToInt(Mathf.Clamp(f.move.y, -1f, 1f) * 127f));
            w.WriteValueSafe(f.look.x); w.WriteValueSafe(f.look.y);
            byte b = 0;
            if (f.jumpPressed) b |= 1; if (f.sprintHeld) b |= 2; if (f.crouchHeld) b |= 4; if (f.primaryPressed) b |= 8;
            if (f.secondaryPressed) b |= 16; if (f.interactPressed) b |= 32; if (f.interactHeld) b |= 64; if (f.dropPressed) b |= 128;
            w.WriteValueSafe(b);
        }

        static void ReadFrame(FastBufferReader r, out PlayerControls.Frame f)
        {
            r.ReadValueSafe(out sbyte mx); r.ReadValueSafe(out sbyte my);
            r.ReadValueSafe(out float lx); r.ReadValueSafe(out float ly);
            r.ReadValueSafe(out byte b);
            f = new PlayerControls.Frame
            {
                move = new Vector2(mx / 127f, my / 127f), look = new Vector2(lx, ly),
                jumpPressed = (b & 1) != 0, sprintHeld = (b & 2) != 0, crouchHeld = (b & 4) != 0, primaryPressed = (b & 8) != 0,
                secondaryPressed = (b & 16) != 0, interactPressed = (b & 32) != 0, interactHeld = (b & 64) != 0, dropPressed = (b & 128) != 0,
            };
        }
    }

    /// <summary>Keeps InputRelay registered while a network session runs and ticks the controller side. Creates itself.</summary>
    public class InputRelayDriver : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var go = new GameObject("InputRelayDriver");
            DontDestroyOnLoad(go);
            go.AddComponent<InputRelayDriver>();
        }

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening) { InputRelay.Register(); InputRelay.ControllerTick(); }
            else InputRelay.Unregister();
        }
    }
}
