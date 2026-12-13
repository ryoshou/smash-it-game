using System.IO;
using System.Linq;
using Game.Juice;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// The standing Meshy cat's Animator (specs 2026-12-12-meshy-standing-cat-design, 2026-12-13-cat-looks-design): it
    /// rests standing in Idle (↔ Doze, lying down), boxes in Guard while Aiming, cheers in Cheer while the ball flies,
    /// and plays Celebrate / Dance / Annoyed on their triggers. One controller, material (Meshy's own painted texture,
    /// Generated/&lt;skin&gt;.png) and prefab per cat in <see cref="Skins"/>, each scaled by <see cref="CatScale"/>.
    /// Safe to re-run.
    /// </summary>
    public static class CatAnimatorBuilder
    {
        /// <summary>Every cat, orange (the default) first; each is Generated/&lt;skin&gt;.fbx from build.sh cat-rig.</summary>
        public static readonly string[] Skins = { "Cat", "Cat_Calico", "Cat_Happy" };
        public static readonly string ModelPath = ModelPathOf(Skins[0]);
        /// <summary>The 1.0 m Meshy rig shown 0.66 m tall standing (owner 2026-12-11/12).</summary>
        public const float CatScale = 0.66f;
        private const float BlendSeconds = 0.12f;
        private const float PostureBlendSeconds = 0.3f;
        private const float DozeBlendSeconds = 0.5f;
        /// <summary>Waking from the lie-down: slower than a pose change, as getting up from the floor takes a moment.</summary>
        private const float WakeBlendSeconds = 0.4f;
        private const float Smoothness = 0.3f; // Meshy's soft toy finish: a little sheen, no plastic shine
        private static readonly string[] LoopingTakes = { "Doze", "Guard", "Cheer", "Idle" };
        private static readonly string[] Reactions = { "Celebrate", "Dance", "Annoyed" };

        public static string ModelPathOf(string skin) => $"Assets/_Game/Art/Generated/{skin}.fbx";
        private static string ControllerPathOf(string skin) => $"Assets/_Game/Animation/{skin}.controller";
        private static string PrefabPathOf(string skin) => $"Assets/_Game/Prefabs/{skin}.prefab";
        private static string TexturePathOf(string skin) => $"Assets/_Game/Art/Generated/{skin}.png";
        private static string BlinkTexturePathOf(string skin) => $"Assets/_Game/Art/Generated/{skin}_Blink.png";
        private static string MaterialPathOf(string skin) => $"Assets/_Game/Art/Materials/{skin}.mat";

        [MenuItem("Smash/Build Cat Animator")]
        public static GameObject[] BuildAll() => Skins.Select(Build).ToArray();

        private static GameObject Build(string skin)
        {
            NameAndLoopClips(skin);
            var controller = BuildController(skin);
            return BuildPrefab(skin, controller);
        }

        /// <summary>Always from the FBX's own takes, so takes added in Blender reach Unity.</summary>
        private static void NameAndLoopClips(string skin)
        {
            var importer = AssetImporter.GetAtPath(ModelPathOf(skin)) as ModelImporter
                ?? throw new FileNotFoundException($"{ModelPathOf(skin)} missing (run tools/blender/build.sh cat-rig)");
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

        private static AnimatorController BuildController(string skin)
        {
            string path = ControllerPathOf(skin);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (var flag in new[] { "Dozing", "Aiming", "Cheering" })
                controller.AddParameter(flag, AnimatorControllerParameterType.Bool);
            foreach (var trigger in Reactions)
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            var idle = State(machine, skin, "Idle");
            machine.defaultState = idle;
            var doze = State(machine, skin, "Doze");
            var guard = State(machine, skin, "Guard");
            var cheer = State(machine, skin, "Cheer");

            When(idle.AddTransition(doze), "Dozing", true, DozeBlendSeconds);
            When(doze.AddTransition(idle), "Dozing", false, WakeBlendSeconds);
            When(idle.AddTransition(guard), "Aiming", true, BlendSeconds);
            When(idle.AddTransition(cheer), "Cheering", true, BlendSeconds);
            When(guard.AddTransition(cheer), "Cheering", true, BlendSeconds);
            When(guard.AddTransition(idle), "Aiming", false, BlendSeconds);
            When(cheer.AddTransition(idle), "Cheering", false, BlendSeconds);
            foreach (var name in Reactions) AddReaction(machine, skin, name, idle, guard, cheer);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimatorState State(AnimatorStateMachine machine, string skin, string take)
        {
            var state = machine.AddState(take);
            state.motion = Clip(skin, take);
            return state;
        }

        /// <summary>A trigger from any state; back to Idle when the take ends, or cut short by a new pull or shot.</summary>
        private static void AddReaction(AnimatorStateMachine machine, string skin, string name, AnimatorState idle,
            AnimatorState guard, AnimatorState cheer)
        {
            var state = State(machine, skin, name);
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

        /// <summary>A take of that cat's FBX (Snapshot poses the cat with it too).</summary>
        public static AnimationClip Clip(string skin, string name)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ModelPathOf(skin)))
                if (asset is AnimationClip clip && clip.name == name && !clip.name.StartsWith("__preview")) return clip;
            throw new FileNotFoundException($"Cat take '{name}' missing in {ModelPathOf(skin)} (run tools/blender/build.sh cat-rig)");
        }

        private static GameObject BuildPrefab(string skin, AnimatorController controller)
        {
            var root = new GameObject(skin);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPathOf(skin)), root.transform);
            model.name = "Model";
            model.transform.localScale = Vector3.one * CatScale;
            var material = BuildMaterial(skin);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
            if (!model.TryGetComponent(out Animator animator)) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            AddBlink(model, skin);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPathOf(skin));
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>The blink: the cat's "eyes shut" texture, shown on its mesh by CatBlink.</summary>
        private static void AddBlink(GameObject model, string skin)
        {
            var closedEyes = AssetDatabase.LoadAssetAtPath<Texture2D>(BlinkTexturePathOf(skin))
                ?? throw new FileNotFoundException($"{BlinkTexturePathOf(skin)} missing (run tools/blender/build.sh cat-rig)");
            var face = model.GetComponentInChildren<SkinnedMeshRenderer>()
                ?? throw new InvalidDataException($"{ModelPathOf(skin)} has no skinned mesh to blink");
            var blink = model.AddComponent<CatBlink>();
            var serialized = new SerializedObject(blink);
            serialized.FindProperty("face").objectReferenceValue = face;
            serialized.FindProperty("closedEyes").objectReferenceValue = closedEyes;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>URP Lit with Meshy's painted texture: the cat is the one model off the shared atlas.</summary>
        private static Material BuildMaterial(string skin)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePathOf(skin))
                ?? throw new FileNotFoundException($"{TexturePathOf(skin)} missing (run tools/blender/build.sh cat-rig)");
            string path = MaterialPathOf(skin);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", Smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
