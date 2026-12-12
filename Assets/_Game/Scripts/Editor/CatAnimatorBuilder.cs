using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// The standing Meshy cat's Animator (spec 2026-12-12-meshy-standing-cat-design): it rests in Sit (↔ Doze), gets
    /// up through StandUp to Idle while not Sitting, boxes in Guard while Aiming, cheers in Cheer while the ball flies,
    /// plays Celebrate / Dance / Annoyed on their triggers, and sits back down through SitDown. Also writes the Cat
    /// prefab, scaled by <see cref="CatScale"/>. Safe to re-run.
    /// </summary>
    public static class CatAnimatorBuilder
    {
        public const string ModelPath = "Assets/_Game/Art/Generated/Cat.fbx";
        public const string ControllerPath = "Assets/_Game/Animation/Cat.controller";
        public const string PrefabPath = "Assets/_Game/Prefabs/Cat.prefab";
        /// <summary>The 1.0 m Meshy rig shown 0.66 m tall standing (owner 2026-12-11/12).</summary>
        public const float CatScale = 0.66f;
        private const float BlendSeconds = 0.12f;
        private const float PostureBlendSeconds = 0.3f;
        private const float DozeBlendSeconds = 0.5f;
        /// <summary>Getting up when the player pulls: Meshy's 2.5 s stand-up played faster so the guard comes in time.</summary>
        private const float StandUpSpeed = 1.6f;
        private static readonly string[] LoopingTakes = { "Sit", "Doze", "Guard", "Cheer", "Idle" };
        private static readonly string[] Reactions = { "Celebrate", "Dance", "Annoyed" };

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

        /// <summary>FBX takes are named "Armature|…|Action"; the clip keeps the action name.</summary>
        private static string TakeName(string take) => take.Contains("|") ? take.Substring(take.LastIndexOf('|') + 1) : take;

        private static AnimatorController BuildController()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ControllerPath));
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(new AnimatorControllerParameter
                { name = "Sitting", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            foreach (var flag in new[] { "Dozing", "Aiming", "Cheering" })
                controller.AddParameter(flag, AnimatorControllerParameterType.Bool);
            foreach (var trigger in Reactions)
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            var sit = State(machine, "Sit");
            machine.defaultState = sit;
            var doze = State(machine, "Doze");
            var standUp = State(machine, "StandUp");
            standUp.speed = StandUpSpeed;
            var idle = State(machine, "Idle");
            var guard = State(machine, "Guard");
            var cheer = State(machine, "Cheer");
            var sitDown = State(machine, "SitDown");

            When(sit.AddTransition(doze), "Dozing", true, DozeBlendSeconds);
            When(doze.AddTransition(sit), "Dozing", false, PostureBlendSeconds);
            When(sit.AddTransition(standUp), "Sitting", false, PostureBlendSeconds);
            When(doze.AddTransition(standUp), "Sitting", false, PostureBlendSeconds);
            AtEnd(standUp, idle);
            When(idle.AddTransition(guard), "Aiming", true, BlendSeconds);
            When(idle.AddTransition(cheer), "Cheering", true, BlendSeconds);
            When(guard.AddTransition(cheer), "Cheering", true, BlendSeconds);
            When(guard.AddTransition(idle), "Aiming", false, BlendSeconds);
            When(cheer.AddTransition(idle), "Cheering", false, BlendSeconds);
            When(idle.AddTransition(sitDown), "Sitting", true, PostureBlendSeconds);
            When(sitDown.AddTransition(standUp), "Sitting", false, PostureBlendSeconds); // a pull landing mid-blend
            AtEnd(sitDown, sit);
            foreach (var name in Reactions) AddReaction(machine, name, idle, guard, cheer);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimatorState State(AnimatorStateMachine machine, string take)
        {
            var state = machine.AddState(take);
            state.motion = Clip(take);
            return state;
        }

        /// <summary>A trigger from any state; back to Idle when the take ends, or cut short by a new pull or shot.</summary>
        private static void AddReaction(AnimatorStateMachine machine, string name, AnimatorState idle,
            AnimatorState guard, AnimatorState cheer)
        {
            var state = State(machine, name);
            var enter = machine.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0f, name);
            enter.duration = BlendSeconds;
            enter.hasExitTime = false;
            enter.canTransitionToSelf = false;
            AtEnd(state, idle);
            When(state.AddTransition(guard), "Aiming", true, BlendSeconds);
            When(state.AddTransition(cheer), "Cheering", true, BlendSeconds);
        }

        private static void AtEnd(AnimatorState from, AnimatorState to)
        {
            var leave = from.AddTransition(to);
            leave.hasExitTime = true;
            leave.exitTime = 1f;
            leave.duration = PostureBlendSeconds;
        }

        private static void When(AnimatorStateTransition transition, string parameter, bool value, float blend)
        {
            transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
            transition.hasExitTime = false;
            transition.duration = blend;
        }

        private static AnimationClip Clip(string name)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
                if (asset is AnimationClip clip && clip.name == name && !clip.name.StartsWith("__preview")) return clip;
            throw new FileNotFoundException($"Cat take '{name}' missing in {ModelPath} (run tools/blender/build.sh cat-rig)");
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
