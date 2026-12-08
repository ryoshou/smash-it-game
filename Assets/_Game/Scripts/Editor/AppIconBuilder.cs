using System.IO;
using Game.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// Renders the app icon and the Play feature graphic from the game itself (Play soft-launch spec §5.5): the cat beside
    /// the loaded slingshot, keycaps flying off, on the Home Office accent. The cat is lifted to the slingshot's height
    /// (the plain background shows no floor). Android shows only the middle 72 of an adaptive foreground's 108 dp, so the
    /// adaptive foreground is the same shot taken wider, over a plain accent background layer. Re-run when the final cat
    /// lands.
    /// </summary>
    public static class AppIconBuilder
    {
        public const string IconFolder = "Assets/_Game/Art/Generated/Icon";
        public const string MasterPath = IconFolder + "/icon-1024.png";
        public const string AdaptiveForegroundPath = IconFolder + "/adaptive-fg-432.png";
        public const string AdaptiveBackgroundPath = IconFolder + "/adaptive-bg-432.png";
        public const string PlayIconPath = "docs/store/play-icon-512.png";
        public const string FeatureGraphicPath = "docs/store/feature-graphic.png";

        private const int MasterSize = 1024;
        private const int AdaptiveSize = 432;
        private const int PlayIconSize = 512;
        private const int FeatureWidth = 1024;
        private const int FeatureHeight = 500;
        private const float IconFieldOfView = 30f;
        /// <summary>The adaptive foreground's visible part is 72 of its 108 dp: widen the view by 108/72.</summary>
        private const float AdaptiveWidening = 108f / 72f;
        private const float FeatureFieldOfView = 26f;
        private const string CelebrateTake = "Celebrate";
        private const float CelebrateSeconds = 0.45f;

        /// <summary>Camera framing, in metres around the cat and slingshot (found by eye; re-tune for a new cat).</summary>
        private static readonly Vector3 IconLookAt = new Vector3(-0.06f, 0.96f, -2.3f);
        private static readonly Vector3 IconCameraOffset = new Vector3(0.15f, 0.12f, -1.62f);
        private static readonly Vector3 FeatureLookAt = new Vector3(0.3f, 0.95f, -2.3f);
        private static readonly Vector3 FeatureCameraOffset = new Vector3(0.1f, 0.1f, -1.9f);

        /// <summary>The cat beside the slingshot, turned towards it and the camera.</summary>
        private static readonly Vector3 CatAt = new Vector3(-0.24f, 0.36f, -2.22f);
        private const float CatYaw = 160f;

        /// <summary>Keycaps mid-flight above and behind the slingshot: position, then Euler rotation.</summary>
        private static readonly (PropKind kind, Vector3 at, Vector3 euler)[] FlyingKeycaps =
        {
            (PropKind.Keycap1u, new Vector3(0.17f, 1.2f, -2.3f), new Vector3(25f, 35f, 18f)),
            (PropKind.Keycap1u, new Vector3(0.27f, 1.04f, -2.26f), new Vector3(-20f, 140f, -30f)),
            (PropKind.Keycap2u, new Vector3(0.03f, 1.28f, -2.34f), new Vector3(10f, -25f, 40f)),
        };

        [MenuItem("Smash/Render App Icon")]
        public static void Render()
        {
            var accent = AssetDatabase.LoadAssetAtPath<RoomTheme>(HomeOfficeBuilder.ThemePath).accent;
            var icon = RenderScene(MasterSize, MasterSize, IconLookAt, IconCameraOffset, IconFieldOfView, accent, null);
            Write(MasterPath, icon);
            Write(PlayIconPath, Scaled(icon, PlayIconSize, PlayIconSize));
            float adaptiveFieldOfView = 2f * Mathf.Atan(AdaptiveWidening * Mathf.Tan(IconFieldOfView * 0.5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg;
            Write(AdaptiveForegroundPath,
                RenderScene(AdaptiveSize, AdaptiveSize, IconLookAt, IconCameraOffset, adaptiveFieldOfView, accent, null));
            Write(AdaptiveBackgroundPath, Solid(AdaptiveSize, accent));
            var feature = RenderScene(FeatureWidth, FeatureHeight, FeatureLookAt, FeatureCameraOffset, FeatureFieldOfView, accent,
                ReleaseSettings.GameTitle);
            Write(FeatureGraphicPath, feature);
            AssetDatabase.Refresh();
            Debug.Log($"[AppIconBuilder] wrote {MasterPath}, {PlayIconPath}, {AdaptiveForegroundPath}, {AdaptiveBackgroundPath}, " +
                      FeatureGraphicPath);
        }

        private static Texture2D RenderScene(int width, int height, Vector3 lookAt, Vector3 cameraOffset, float fieldOfView,
            Color background, string wordmark)
        {
            EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath, OpenSceneMode.Single);
            HideDesks();
            PoseCat();
            PlaceKeycaps();
            var camera = Camera.main;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.fieldOfView = fieldOfView;
            camera.transform.position = lookAt + cameraOffset;
            camera.transform.LookAt(lookAt);
            if (wordmark != null) AddWordmark(camera, wordmark);
            DrawBands();
            return Capture(camera, width, height);
        }

        /// <summary>The desks would fill the frame behind the cat; the icon is the cat, the slingshot and the flying keys.</summary>
        private static void HideDesks()
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name.Contains("Desk")) root.SetActive(false);
        }

        private static void PoseCat()
        {
            var cat = GameObject.Find("Cat");
            cat.transform.SetPositionAndRotation(CatAt, Quaternion.Euler(0f, CatYaw, 0f));
            var animator = cat.GetComponentInChildren<Animator>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(CatAnimatorBuilder.ModelPath))
                if (asset is AnimationClip clip && clip.name == CelebrateTake)
                    clip.SampleAnimation(animator.gameObject, CelebrateSeconds);
        }

        private static void PlaceKeycaps()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PropCatalog>(PrototypeAssetBuilder.CatalogPath);
            int variant = 0;
            foreach (var (kind, at, euler) in FlyingKeycaps)
            {
                var spec = catalog.Get(kind);
                var prefab = spec.Variant(variant++ % spec.variants.Length).prefab;
                Object.Instantiate(prefab, at, Quaternion.Euler(euler));
            }
        }

        /// <summary>The slingshot's bands are drawn by SlingshotView every frame; edit mode runs none.</summary>
        private static void DrawBands()
        {
            var view = Object.FindAnyObjectByType<Game.View.SlingshotView>();
            typeof(Game.View.SlingshotView)
                .GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(view, null);
        }

        /// <summary>The game's title look (UiStyle.Title) on a camera-space canvas, so the render includes it.</summary>
        private static void AddWordmark(Camera camera, string text)
        {
            var canvasObject = new GameObject("Wordmark", typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 0.5f;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(FeatureWidth, FeatureHeight);
            var label = UiSceneParts.Label("Title", canvasObject.transform, text, 110, TextAnchor.MiddleCenter);
            UiSceneParts.Place(label.rectTransform, new Vector2(0.5f, 0.3f), new Vector2(0.98f, 0.7f), Vector2.zero, Vector2.zero);
            label.rectTransform.localEulerAngles = new Vector3(0f, 0f, 4f);
            UiStyle.Title(label);
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = 110;
            label.resizeTextMinSize = 40;
        }

        private static Texture2D Capture(Camera camera, int width, int height)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { antiAliasing = 8 };
            camera.aspect = (float)width / height;
            var pipeline = GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (pipeline != null) pipeline.useSRPBatcher = false; // see Snapshot.Render (not saved)
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else
            {
                camera.targetTexture = target;
                camera.Render();
            }
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            camera.targetTexture = null;
            RenderTexture.active = null;
            target.Release();
            return image;
        }

        private static Texture2D Scaled(Texture2D source, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(target);
            return image;
        }

        private static Texture2D Solid(int size, Color color)
        {
            var image = new Texture2D(size, size, TextureFormat.RGB24, false);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            image.SetPixels32(pixels);
            image.Apply();
            return image;
        }

        private static void Write(string path, Texture2D image)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
    }
}
