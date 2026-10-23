using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Sets the Hazmat model and the Mixamo clips in Assets/Models/Players/Hazmat/Anims up as Humanoid, bakes root motion, sets loops,
    /// and builds Resources/Avatar/HazmatAnimator.controller. Run again after adding clips: Tools > Characters > Setup Hazmat animations.
    /// </summary>
    public static class HazmatAnimSetup
    {
        const string Dir = "Assets/Models/Players/Hazmat/Anims";
        const string ModelPath = "Assets/Models/Players/Hazmat/Hazmat_Rigged.fbx";
        const string AnimsPath = "Assets/Models/Players/Hazmat/Hazmat_Anims.fbx";
        const string ControllerPath = "Assets/Resources/Avatar/HazmatAnimator.controller";

        // file name (without .fbx) -> clip name, looping
        static readonly (string file, string clip, bool loop)[] Clips =
        {
            ("Breathing Idle", "Idle", true), ("Walking", "Walk", true), ("Running", "Run", true),
            ("Crouching Idle", "CrouchIdle", true), ("Crouched Walking", "CrouchWalk", true),
            ("Jump", "Jump", false), ("Falling", "Fall", true), ("Dying", "Die", false),
            ("Zombie Reaction Hit", "Hit", false), ("Standing Melee Attack Downward", "Swing", false),
            ("Hip Hop Dancing", "Dance1", true), ("House Dancing", "Dance2", true), ("Wave Hip Hop Dance", "Dance3", true),
            ("Rifle Idle", "RifleIdle", true), ("Rifle Walk", "RifleWalk", true), ("Rifle Run", "RifleRun", true), ("Rifle Crouch Walk", "RifleCrouchWalk", true),
        };

        [MenuItem("Tools/Characters/Setup Hazmat animations")]
        public static void Run()
        {
            // 1. the static model: Humanoid from itself, no clips
            var mi = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = false;
            mi.SaveAndReimport();
            var modelAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(ModelPath);
            Debug.Log("[HazmatAnimSetup] model avatar valid=" + (modelAvatar != null && modelAvatar.isValid) + " human=" + (modelAvatar != null && modelAvatar.isHuman));

            // 2. the clips: baked in Blender onto this exact skeleton (Hazmat_Anims.fbx), sharing the model's avatar
            var ai = (ModelImporter)AssetImporter.GetAtPath(AnimsPath);
            ai.animationType = ModelImporterAnimationType.Human;
            ai.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            ai.sourceAvatar = modelAvatar;
            ai.importAnimation = true;
            var defaults = ai.defaultClipAnimations;
            var list = new List<ModelImporterClipAnimation>();
            var loops = new Dictionary<string, bool>();
            foreach (var c in Clips) loops[c.clip] = c.loop;
            foreach (var d in defaults)
            {
                string nm = d.name.Contains("|") ? d.name.Substring(d.name.LastIndexOf('|') + 1) : d.name;
                if (!loops.ContainsKey(nm)) continue;
                var ca = d; ca.name = nm; ca.loopTime = loops[nm]; ca.loopPose = loops[nm];
                ca.lockRootRotation = true; ca.lockRootHeightY = true; ca.lockRootPositionXZ = true;   // hips only move vertically in the baked clips
                ca.keepOriginalOrientation = true; ca.keepOriginalPositionY = true; ca.keepOriginalPositionXZ = true;
                list.Add(ca);
            }
            ai.clipAnimations = list.ToArray();
            ai.SaveAndReimport();
            Debug.Log("[HazmatAnimSetup] clips=" + list.Count + " of " + defaults.Length + " takes");

            var clipAssets = new Dictionary<string, AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AnimsPath))
                if (o is AnimationClip ac && !ac.name.StartsWith("__preview")) clipAssets[ac.name] = ac;

            // 3. the controller
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Avatar")) AssetDatabase.CreateFolder("Assets/Resources", "Avatar");
            AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Down", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Dance", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Swing", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ctrl.parameters[2].defaultBool = true;
            var ps = ctrl.parameters; ps[2].defaultBool = true; ctrl.parameters = ps;

            var sm = ctrl.layers[0].stateMachine;
            AnimationClip C(string n) { clipAssets.TryGetValue(n, out var cl); return cl; }

            var loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree locoTree);
            locoTree.blendParameter = "Speed"; locoTree.useAutomaticThresholds = false;
            if (C("Idle")) locoTree.AddChild(C("Idle"), 0f);
            if (C("Walk")) locoTree.AddChild(C("Walk"), 4f);
            if (C("Run")) locoTree.AddChild(C("Run"), 6.5f);
            var locoState = FindState(sm, "Locomotion");

            var crouchState = sm.AddState("Crouch");
            var crouchTree = new BlendTree { name = "Crouch", blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(crouchTree, ctrl);
            if (C("CrouchIdle")) crouchTree.AddChild(C("CrouchIdle"), 0f);
            if (C("CrouchWalk")) crouchTree.AddChild(C("CrouchWalk"), 2f);
            crouchState.motion = crouchTree;

            var fall = sm.AddState("Fall"); fall.motion = C("Fall");
            var jump = sm.AddState("Jump"); jump.motion = C("Jump");
            var die = sm.AddState("Die"); die.motion = C("Die");
            var dances = new AnimatorState[3];
            for (int i = 0; i < 3; i++) { dances[i] = sm.AddState("Dance" + (i + 1)); dances[i].motion = C("Dance" + (i + 1)); }

            foreach (var rn in new[] { "RifleIdle", "RifleWalk", "RifleRun", "RifleCrouchWalk" }) { var rs = sm.AddState(rn); rs.motion = C(rn); }   // no transitions: entered by the test panel / future weapon code

            sm.defaultState = locoState;
            T(locoState, crouchState, 0.15f, ("Crouch", true));
            T(crouchState, locoState, 0.15f, ("Crouch", false));
            T(locoState, fall, 0.1f, ("Grounded", false)); T(crouchState, fall, 0.1f, ("Grounded", false));
            T(fall, locoState, 0.1f, ("Grounded", true));
            var jt = sm.AddAnyStateTransition(jump); jt.hasExitTime = false; jt.duration = 0.05f; jt.AddCondition(AnimatorConditionMode.If, 0, "Jump"); jt.canTransitionToSelf = false;
            var jOut = jump.AddTransition(fall); jOut.hasExitTime = true; jOut.exitTime = 0.7f; jOut.duration = 0.15f;
            var dt = sm.AddAnyStateTransition(die); dt.hasExitTime = false; dt.duration = 0.1f; dt.AddCondition(AnimatorConditionMode.If, 0, "Down"); dt.canTransitionToSelf = false;
            var dOut = die.AddTransition(locoState); dOut.hasExitTime = false; dOut.duration = 0.2f; dOut.AddCondition(AnimatorConditionMode.IfNot, 0, "Down");
            for (int i = 0; i < 3; i++)
            {
                var a = sm.AddAnyStateTransition(dances[i]); a.hasExitTime = false; a.duration = 0.2f; a.canTransitionToSelf = false; a.AddCondition(AnimatorConditionMode.Equals, i + 1, "Dance");
                var b = dances[i].AddTransition(locoState); b.hasExitTime = false; b.duration = 0.2f; b.AddCondition(AnimatorConditionMode.Equals, 0, "Dance");
            }

            // upper body layer: swing and hit reaction play over walking
            var mask = new AvatarMask { name = "UpperBody" };
            foreach (AvatarMaskBodyPart part in System.Enum.GetValues(typeof(AvatarMaskBodyPart)))
            {
                if (part == AvatarMaskBodyPart.LastBodyPart) continue;
                bool upper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                          || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
                mask.SetHumanoidBodyPartActive(part, upper);
            }
            AssetDatabase.AddObjectToAsset(mask, ctrl);
            var layer = new AnimatorControllerLayer { name = "Upper", defaultWeight = 1f, avatarMask = mask, stateMachine = new AnimatorStateMachine { name = "Upper" } };
            AssetDatabase.AddObjectToAsset(layer.stateMachine, ctrl);
            var empty = layer.stateMachine.AddState("Empty");
            var swing = layer.stateMachine.AddState("Swing"); swing.motion = C("Swing");
            var hit = layer.stateMachine.AddState("Hit"); hit.motion = C("Hit");
            layer.stateMachine.defaultState = empty;
            var s1 = layer.stateMachine.AddAnyStateTransition(swing); s1.hasExitTime = false; s1.duration = 0.05f; s1.AddCondition(AnimatorConditionMode.If, 0, "Swing"); s1.canTransitionToSelf = true;
            var s2 = swing.AddTransition(empty); s2.hasExitTime = true; s2.exitTime = 0.85f; s2.duration = 0.15f;
            var h1 = layer.stateMachine.AddAnyStateTransition(hit); h1.hasExitTime = false; h1.duration = 0.05f; h1.AddCondition(AnimatorConditionMode.If, 0, "Hit"); h1.canTransitionToSelf = true;
            var h2 = hit.AddTransition(empty); h2.hasExitTime = true; h2.exitTime = 0.85f; h2.duration = 0.15f;
            ctrl.AddLayer(layer);

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            Debug.Log("[HazmatAnimSetup] controller built with " + clipAssets.Count + " clips");
        }

        static AnimatorState FindState(AnimatorStateMachine sm, string name)
        {
            foreach (var s in sm.states) if (s.state.name == name) return s.state;
            return null;
        }

        static void T(AnimatorState from, AnimatorState to, float dur, (string p, bool v) cond)
        {
            var t = from.AddTransition(to); t.hasExitTime = false; t.duration = dur;
            t.AddCondition(cond.v ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, cond.p);
        }
        static void T(AnimatorState from, AnimatorState to, float dur, (string p, bool v) cond, bool unused = false) { T(from, to, dur, cond); }
    }
}
