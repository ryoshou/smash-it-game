using System;
using Game.Core;
using Game.Juice;
using Game.View;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>The slingshot: Meshy's wooden fork, two rubber bands, the loaded yarn ball in a leather pouch, preview dots.</summary>
    internal static class SlingshotSceneParts
    {
        private const string JuiceConfigPath = PrototypeAssetBuilder.ConfigFolder + "/JuiceConfig.asset";
        private const float ForkHeight = 0.16f;
        private const float BandWidth = 0.032f;
        /// <summary>Rounded band ends, so they read as soft rubber rather than flat strips.</summary>
        private const int BandCapVertices = 4;
        private const float PouchSize = 0.12f;
        /// <summary>The yarn model's diameter (tools/blender/meshy/fit.py).</summary>
        private const float YarnModelDiameter = 0.18f;
        /// <summary>The bands hold the ball this far out from its centre (share of the pouch's size): at its sides.</summary>
        private const float BandGripShare = 0.42f;
        private static readonly Color Rubber = new Color(0.92f, 0.24f, 0.22f);
        private static readonly Color Leather = new Color(0.62f, 0.40f, 0.24f);
        /// <summary>The leather pouch: a flattened cradle under the loaded ball, a little toward the player.</summary>
        private static readonly Vector3 PouchCupSize = new Vector3(0.11f, 0.035f, 0.07f);
        private static readonly Vector3 PouchCupOffset = new Vector3(0f, -0.05f, -0.005f);
        private const float DotSize = 0.035f;
        /// <summary>The last dot's size, as a share of the first: the line thins toward where the ball is going.</summary>
        private const float DotTipScale = 0.5f;

        public static SlingshotView BuildSlingshot(Transform pouch, float previewSeconds, string materialsFolder, Func<string, Color, Material> material)
        {
            var rubber = material("SlingshotBand", Rubber);
            var root = new GameObject("Slingshot").transform;
            root.position = pouch.position + new Vector3(0f, -ForkHeight, 0.06f);

            // The generated Y frame: its origin is this root and its band anchors sit at the fork tips.
            var frame = PrototypeSceneBuilder.ArtVisual(root, "Generated/Slingshot.fbx",
                TexturedMaterials.Load("Slingshot", "tools/blender/build.sh meshy"), Vector3.zero, 1f);
            var left = frame.Find("BandAnchorL");
            var right = frame.Find("BandAnchorR");

            // The loaded ball: the same yarn model the shot flies as, at the pouch's size.
            var pouchVisual = new GameObject("Pouch Visual").transform;
            pouchVisual.SetParent(root, false);
            pouchVisual.position = pouch.position;
            PrototypeSceneBuilder.ArtVisual(pouchVisual, "Generated/YarnBall.fbx", PrototypeSceneBuilder.YarnMaterial(), Vector3.zero,
                PouchSize / YarnModelDiameter);
            PouchCup(pouchVisual, material("SlingshotPouch", Leather));

            var view = root.gameObject.AddComponent<SlingshotView>();
            PrototypeSceneBuilder.SetReference(view, "juice", LoadOrCreateJuice());
            PrototypeSceneBuilder.SetReference(view, "pouchRest", pouch);
            PrototypeSceneBuilder.SetReference(view, "pouchVisual", pouchVisual);
            PrototypeSceneBuilder.SetReference(view, "forkLeftTip", left);
            PrototypeSceneBuilder.SetReference(view, "forkRightTip", right);
            PrototypeSceneBuilder.SetReference(view, "bandLeft", Band(root, "Band Left", rubber));
            PrototypeSceneBuilder.SetReference(view, "bandRight", Band(root, "Band Right", rubber));
            var settings = new SerializedObject(view);
            settings.FindProperty("bandGrip").floatValue = PouchSize * BandGripShare;
            settings.ApplyModifiedPropertiesWithoutUndo();
            SetDots(view, root, previewSeconds, material("PreviewDot", Color.white));
            return view;
        }

        private static LineRenderer Band(Transform root, string name, Material rubber)
        {
            var band = new GameObject(name).AddComponent<LineRenderer>();
            band.transform.SetParent(root, false);
            band.positionCount = 2;
            band.useWorldSpace = true;
            band.widthMultiplier = BandWidth;
            band.sharedMaterial = rubber;
            band.numCapVertices = BandCapVertices;
            band.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return band;
        }

        private static void PouchCup(Transform pouchVisual, Material leather)
        {
            var cup = PrototypeSceneBuilder.Visual(PrimitiveType.Sphere, pouchVisual, "Pouch Cup", leather);
            cup.localPosition = PouchCupOffset;
            cup.localScale = PouchCupSize;
            cup.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void SetDots(SlingshotView view, Transform root, float previewSeconds, Material dotMaterial)
        {
            var so = new SerializedObject(view);
            var dots = so.FindProperty("dots");
            int count = TrajectoryMath.DotCount(previewSeconds, Time.fixedDeltaTime);
            dots.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                var dot = PrototypeSceneBuilder.Visual(PrimitiveType.Sphere, root, $"Dot {i}", dotMaterial);
                dot.localScale = Vector3.one * (DotSize * TrajectoryMath.DotScale(i, count, DotTipScale));
                dot.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dots.GetArrayElementAtIndex(i).objectReferenceValue = dot;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static JuiceConfig LoadOrCreateJuice()
        {
            var juice = AssetDatabase.LoadAssetAtPath<JuiceConfig>(JuiceConfigPath);
            if (juice != null) return juice;
            juice = ScriptableObject.CreateInstance<JuiceConfig>();
            AssetDatabase.CreateAsset(juice, JuiceConfigPath);
            return juice;
        }
    }
}
