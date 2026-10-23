using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.World
{
    /// <summary>
    /// TEMPORARY model check: puts a static T-pose Bellboy in front of the cave elevator door once the cave exists.
    /// Delete this file when the model is signed off.
    /// </summary>
    public class BellboyTPoseTest : MonoBehaviour
    {
        Animation anim;
        static readonly string[] Clips = { "idle", "yurume", "kos", "ding", "surukle" };

        void PlayBell(UnityEngine.InputSystem.Controls.KeyControl key, string clip)
        {
            if (!key.wasPressedThisFrame) return;
            var c = Resources.Load<AudioClip>("Audio/Monsters/Bellboy/" + clip);
            if (c != null) AudioSource.PlayClipAtPoint(c, transform.position + Vector3.up, 1f);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || anim == null) return;
            PlayBell(kb.digit6Key, "bell_ding"); PlayBell(kb.digit7Key, "bell_double"); PlayBell(kb.digit8Key, "bell_long");
            if (kb.digit0Key.wasPressedThisFrame) { anim.Stop(); anim.enabled = false; }
            for (int i = 0; i < Clips.Length; i++)
            {
                var key = i == 0 ? kb.digit1Key : i == 1 ? kb.digit2Key : i == 2 ? kb.digit3Key : i == 3 ? kb.digit4Key : kb.digit5Key;
                if (key.wasPressedThisFrame) { anim.enabled = true; anim.wrapMode = Clips[i] == "ding" ? WrapMode.Once : WrapMode.Loop; anim.Stop(); anim.Play(Clips[i]); }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("BellboyTPoseTest");
            go.AddComponent<BellboyTPoseTest>();
        }

        IEnumerator Start()
        {
            Cabin cabin = null;
            for (float t = 0f; t < 30f && cabin == null; t += 0.5f)
            {
                yield return new WaitForSeconds(0.5f);
                foreach (var c in FindObjectsByType<Cabin>(FindObjectsSortMode.None))
                    if (c.name == "CabinCave") cabin = c;
            }
            if (cabin == null) yield break;
            yield return new WaitForSeconds(2f); // let the cave finish building

            var prefab = Resources.Load<GameObject>("Monsters/BellboyModel");
            if (prefab == null) { Debug.LogWarning("[BellboyTPoseTest] BellboyModel not found"); yield break; }

            // door is on the cabin's -Z side; stand 4.2 m out, facing the cabin (the model faces +Z)
            Vector3 pos = cabin.transform.TransformPoint(new Vector3(0f, 0f, -Cabin.HalfDepth - 1.7f));
            if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore))
                pos.y = hit.point.y;

            var inst = Instantiate(prefab, pos, cabin.transform.rotation);
            inst.name = "BellboyTPose";
            anim = inst.GetComponentInChildren<Animation>();
            if (anim != null) { anim.Stop(); anim.playAutomatically = false; anim.enabled = false; }
            foreach (var col in inst.GetComponentsInChildren<Collider>()) col.enabled = false;
            Debug.Log("[BellboyTPoseTest] placed at " + pos);
        }
    }
}
