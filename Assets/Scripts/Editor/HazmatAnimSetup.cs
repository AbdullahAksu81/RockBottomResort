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
        const string Mx = "Assets/Models/Players/Hazmat/Mixamo/";
        const string Old = "Assets/Models/Players/Hazmat/Anims/";
        const string ModelPath = Mx + "Hazmat_Mixamo.fbx";
        const string ControllerPath = "Assets/Resources/Avatar/HazmatAnimator.controller";

        // asset path -> clip name, looping. All clips are on the standard Mixamo skeleton and share the model's avatar.
        static readonly (string path, string clip, bool loop)[] Clips =
        {
            (Mx + "Clip_Idle.fbx", "Idle", true), (Mx + "Clip_Walk.fbx", "Walk", true), (Mx + "Clip_Run.fbx", "Run", true),
            (Mx + "Clip_CrouchIdle.fbx", "CrouchIdle", true), (Mx + "Clip_CrouchWalk.fbx", "CrouchWalk", true), (Mx + "Clip_Fall.fbx", "Fall", true),
            (Mx + "Clip_Jump.fbx", "Jump", false), (Mx + "Clip_JumpUp.fbx", "JumpUp", false), (Mx + "Clip_JumpNew.fbx", "JumpNew", false), (Old + "Dying.fbx", "Die", false),
            (Old + "Zombie Reaction Hit.fbx", "Hit", false), (Old + "Standing Melee Attack Downward.fbx", "Swing", false),
            (Old + "Hip Hop Dancing.fbx", "Dance1", true), (Old + "House Dancing.fbx", "Dance2", true), (Old + "Wave Hip Hop Dance.fbx", "Dance3", true),
            (Old + "Rifle Idle.fbx", "RifleIdle", true), (Old + "Rifle Walk.fbx", "RifleWalk", true), (Old + "Rifle Run.fbx", "RifleRun", true), (Old + "Rifle Crouch Walk.fbx", "RifleCrouchWalk", true),
        };

        [MenuItem("Tools/Characters/Setup Hazmat animations")]
        public static void Run()
        {
            // 1. the Mixamo-rigged model: Humanoid from itself, no clips
            var mi = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = false;
            mi.SaveAndReimport();
            var modelAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(ModelPath);
            Debug.Log("[HazmatAnimSetup] model avatar valid=" + (modelAvatar != null && modelAvatar.isValid) + " human=" + (modelAvatar != null && modelAvatar.isHuman));

            // 2. every clip file: Humanoid, avatar copied from the model, one clip, root baked into the pose
            var clipAssets = new Dictionary<string, AnimationClip>();
            foreach (var c in Clips)
            {
                var ci = AssetImporter.GetAtPath(c.path) as ModelImporter;
                if (ci == null) { Debug.LogWarning("[HazmatAnimSetup] missing " + c.path); continue; }
                ci.animationType = ModelImporterAnimationType.Human;
                ci.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                ci.sourceAvatar = modelAvatar;
                ci.importAnimation = true;
                var ca = ci.defaultClipAnimations[0];
                ca.name = c.clip; ca.loopTime = c.loop; ca.loopPose = c.loop;
                ca.lockRootRotation = true; ca.lockRootHeightY = true; ca.lockRootPositionXZ = false;   // XZ must NOT be baked into the pose (Mixamo runs turned the root path into a 0.5 m side sway); Jump_new is played exactly as downloaded
                ca.keepOriginalOrientation = true; ca.keepOriginalPositionY = true; ca.keepOriginalPositionXZ = false;
                if (c.clip == "JumpUp") ca.firstFrame = 13;   // skip the 0.43 s crouch wind-up: in game the player is already airborne when the jump starts, so the clip begins at the leap
                ci.clipAnimations = new[] { ca };
                ci.SaveAndReimport();
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(c.path))
                    if (o is AnimationClip ac && !ac.name.StartsWith("__preview")) clipAssets[ac.name] = ac;
            }
            Debug.Log("[HazmatAnimSetup] clips=" + clipAssets.Count);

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
            var cch = crouchTree.children; for (int i = 0; i < cch.Length; i++) if (cch[i].motion != null && cch[i].motion.name == "CrouchWalk") cch[i].timeScale = 1f;
            crouchTree.children = cch;
            crouchState.motion = crouchTree;

            var fall = sm.AddState("Fall"); fall.motion = C("Fall");
            var jump = sm.AddState("Jump"); jump.motion = C("JumpNew") != null ? C("JumpNew") : (C("JumpUp") != null ? C("JumpUp") : C("Jump"));   // JumpUp is 0.83 s (fits a real jump); Jump is a 2.6 s cinematic one
            var die = sm.AddState("Die"); die.motion = C("Die");
            var dances = new AnimatorState[3];
            for (int i = 0; i < 3; i++) { dances[i] = sm.AddState("Dance" + (i + 1)); dances[i].motion = C("Dance" + (i + 1)); }

            foreach (var rn in new[] { "RifleIdle", "RifleWalk", "RifleRun", "RifleCrouchWalk" }) { var rs = sm.AddState(rn); rs.motion = C(rn); }   // no transitions: entered by the test panel / future weapon code

            sm.defaultState = locoState;
            T(locoState, crouchState, 0.05f, ("Crouch", true));   // quick: the clips are already in the crouched pose from frame 0
            T(crouchState, locoState, 0.05f, ("Crouch", false));
            T(locoState, fall, 0.1f, ("Grounded", false)); T(crouchState, fall, 0.1f, ("Grounded", false));
            T(fall, locoState, 0.1f, ("Grounded", true));
            var jt = sm.AddAnyStateTransition(jump); jt.hasExitTime = false; jt.duration = 0.05f; jt.AddCondition(AnimatorConditionMode.If, 0, "Jump"); jt.AddCondition(AnimatorConditionMode.IfNot, 0, "Down"); jt.canTransitionToSelf = true;   // a second jump restarts the clip immediately instead of waiting for the first to finish
            // the whole clip plays (crouch, leap, landing); afterwards back to normal, or to the fall pose if still in the air
            var jOut = jump.AddTransition(locoState); jOut.hasExitTime = true; jOut.exitTime = 0.95f; jOut.duration = 0.15f; jOut.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            jump.speed = 2f;   // 2.17 s clip played at double speed (~1.1 s), closer to the 0.66 s physics jump
            // landed and moving or crouching: leave the jump clip at once instead of waiting for it to finish
            var jMove = jump.AddTransition(locoState); jMove.hasExitTime = false; jMove.duration = 0.1f; jMove.AddCondition(AnimatorConditionMode.If, 0, "Grounded"); jMove.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
            var jCrouch = jump.AddTransition(crouchState); jCrouch.hasExitTime = false; jCrouch.duration = 0.1f; jCrouch.AddCondition(AnimatorConditionMode.If, 0, "Grounded"); jCrouch.AddCondition(AnimatorConditionMode.If, 0, "Crouch");
            var jOut2 = jump.AddTransition(fall); jOut2.hasExitTime = true; jOut2.exitTime = 0.95f; jOut2.duration = 0.15f; jOut2.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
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
