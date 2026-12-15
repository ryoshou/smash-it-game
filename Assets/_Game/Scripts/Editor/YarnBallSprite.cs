using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Editor
{
    /// <summary>
    /// A picture of the real yarn ball for the first-play guide's ghost ball: the ball prefab rendered alone on a clear
    /// background, lit like the room, saved as a sprite. Rendered once when missing; `Smash/Render Yarn Ball Sprite`
    /// redraws it after the ball model changes.
    /// </summary>
    public static class YarnBallSprite
    {
        public const string Path = "Assets/_Game/Art/Generated/Ui/YarnBallGhost.png";
        private const int Size = 256;
        private const float CameraDistance = 3f;
        private const float FieldOfView = 20f;      // the 1 m ball fills about nine tenths of the frame
        private static readonly Vector3 LightEuler = new Vector3(40f, -30f, 0f);
        private static readonly Color AmbientLight = new Color(0.55f, 0.5f, 0.5f);

        /// <summary>The sprite, rendered from the ball prefab first if it isn't on disk yet.</summary>
        public static Sprite LoadOrRender(GameObject ballPrefab)
        {
            if (!File.Exists(Path)) Render(ballPrefab);
            return AssetDatabase.LoadAssetAtPath<Sprite>(Path);
        }

        [MenuItem("Smash/Render Yarn Ball Sprite")]
        public static void RenderMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Render(AssetDatabase.LoadAssetAtPath<GameObject>(PrototypeSceneBuilder.PrefabsFolder + "/YarnBall.prefab"));
            EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath, OpenSceneMode.Single);
        }

        /// <summary>Renders in a fresh scene of its own (it replaces the open one; the scene build opens its own next).</summary>

        public static void Render(GameObject ballPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ball = (GameObject)PrefabUtility.InstantiatePrefab(ballPrefab, scene);
            ball.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEuler);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.fieldOfView = FieldOfView;
            camera.transform.position = new Vector3(0f, 0f, -CameraDistance);
            camera.transform.LookAt(Vector3.zero);
            Write(Capture(camera));
        }

        private static Texture2D Capture(Camera camera)
        {
            var ambient = RenderSettings.ambientLight;
            RenderSettings.ambientLight = AmbientLight;
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            camera.aspect = 1f;
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else
            {
                camera.targetTexture = target;
                camera.Render();
            }
            RenderTexture.active = target;
            var image = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            image.Apply();
            camera.targetTexture = null;
            RenderTexture.active = null;
            target.Release();
            RenderSettings.ambientLight = ambient;
            return image;
        }

        private static void Write(Texture2D image)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            File.WriteAllBytes(Path, image.EncodeToPNG());
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
    }
}
