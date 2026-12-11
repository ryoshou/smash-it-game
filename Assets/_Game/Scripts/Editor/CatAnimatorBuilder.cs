using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// The cat's Animator: Idle (loops) ↔ Aim (pose sampled by the Pull parameter); Release / Celebrate / Annoyed
    /// triggers from any state, each returning to Idle; Idle ↔ Cheer (loops while Cheering: the ball is in flight);
    /// Idle → Lick / Box (idle fidget triggers, back to Idle); Idle ↔ Doze (loops while Dozing). Also writes the Cat
    /// prefab, scaled by <see cref="CatScale"/>. Safe to re-run.
    /// </summary>
    public static class CatAnimatorBuilder
    {
        public const string ModelPath = "Assets/_Game/Art/Generated/Cat.fbx";
        public const string ControllerPath = "Assets/_Game/Animation/Cat.controller";
        public const string PrefabPath = "Assets/_Game/Prefabs/Cat.prefab";
        /// <summary>The 0.8 m model shown at 0.66 m: smaller on screen beside the slingshot (owner 2026-12-11).</summary>
        public const float CatScale = 0.825f;
        private const float BlendSeconds = 0.12f;
        private const float DozeBlendSeconds = 0.5f;
        private static readonly string[] LoopingTakes = { "Idle", "Cheer", "Doze" };
        private static readonly string[] AnyStateTriggers = { "Release", "Celebrate", "Annoyed" };
        private static readonly string[] FidgetTriggers = { "Lick", "Box" };

        [MenuItem("Smash/Build Cat Animator")]
        public static GameObject BuildAll()
        {
            NameAndLoopClips();
            var controller = BuildController();
            return BuildPrefab(controller);
        }

        /// <summary>Always from the FBX's own takes, so takes added in Blender reach Unity.</summary>
        private static void NameAndLoopClips()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = TakeName(clip.takeName);
                clip.loopTime = LoopingTakes.Contains(clip.name);
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        /// <summary>FBX takes are named "Rig|Action"; the clip keeps the action name.</summary>
        private static string TakeName(string take) => take.Contains("|") ? take.Substring(take.LastIndexOf('|') + 1) : take;

        private static AnimatorController BuildController()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ControllerPath));
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Aiming", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Pull", AnimatorControllerParameterType.Float);
            controller.AddParameter("Cheering", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Dozing", AnimatorControllerParameterType.Bool);
            foreach (var trigger in AnyStateTriggers.Concat(FidgetTriggers))
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            var idle = machine.AddState("Idle");
            idle.motion = Clip("Idle");
            machine.defaultState = idle;

            var aim = machine.AddState("Aim");
            aim.motion = Clip("Aim");
            aim.timeParameterActive = true;
            aim.timeParameter = "Pull";
            BoolTransition(idle.AddTransition(aim), "Aiming", true, BlendSeconds);
            BoolTransition(aim.AddTransition(idle), "Aiming", false, BlendSeconds);

            AddLoop(machine, idle, "Cheer", "Cheering", BlendSeconds);
            AddLoop(machine, idle, "Doze", "Dozing", DozeBlendSeconds);
            foreach (var name in AnyStateTriggers) AddAnyStateOneShot(machine, idle, name);
            foreach (var name in FidgetTriggers) AddIdleOneShot(machine, idle, name);
            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>Idle ↔ a looping state while a bool holds.</summary>
        private static void AddLoop(AnimatorStateMachine machine, AnimatorState idle, string name, string flag, float blend)
        {
            var state = machine.AddState(name);
            state.motion = Clip(name);
            BoolTransition(idle.AddTransition(state), flag, true, blend);
            BoolTransition(state.AddTransition(idle), flag, false, BlendSeconds);
        }

        /// <summary>A trigger from any state, back to Idle when the take ends.</summary>
        private static void AddAnyStateOneShot(AnimatorStateMachine machine, AnimatorState idle, string name)
        {
            var state = machine.AddState(name);
            state.motion = Clip(name);
            var enter = machine.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0f, name);
            enter.duration = BlendSeconds;
            enter.hasExitTime = false;
            enter.canTransitionToSelf = false;
            ReturnToIdle(state, idle);
        }

        /// <summary>A trigger only from Idle (a fidget never interrupts aiming or a reaction).</summary>
        private static void AddIdleOneShot(AnimatorStateMachine machine, AnimatorState idle, string name)
        {
            var state = machine.AddState(name);
            state.motion = Clip(name);
            var enter = idle.AddTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0f, name);
            enter.duration = BlendSeconds;
            enter.hasExitTime = false;
            ReturnToIdle(state, idle);
        }

        private static void ReturnToIdle(AnimatorState state, AnimatorState idle)
        {
            var leave = state.AddTransition(idle);
            leave.hasExitTime = true;
            leave.exitTime = 1f;
            leave.duration = BlendSeconds;
        }

        private static void BoolTransition(AnimatorStateTransition transition, string parameter, bool value, float blend)
        {
            transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
            transition.hasExitTime = false;
            transition.duration = blend;
        }

        private static AnimationClip Clip(string name)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
                if (asset is AnimationClip clip && clip.name == name && !clip.name.StartsWith("__preview")) return clip;
            throw new FileNotFoundException($"Cat take '{name}' missing in {ModelPath} (run tools/blender/build.sh cat-ai)");
        }

        private static GameObject BuildPrefab(AnimatorController controller)
        {
            var root = new GameObject("Cat");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), root.transform);
            model.name = "Model";
            model.transform.localScale = Vector3.one * CatScale;
            var material = AtlasMaterialBuilder.Load("TinyTreats");
            foreach (var renderer in model.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
            if (!model.TryGetComponent(out Animator animator)) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
