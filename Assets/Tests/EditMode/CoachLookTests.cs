using System.IO;
using Game.Editor;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>
    /// The first-play guide shows the ball the player will actually throw: the Meshy yarn ball, and a trail drawn like
    /// the in-game aim line (white dots that thin toward where the ball is going).
    /// </summary>
    public sealed class CoachLookTests
    {
        private const float TipScale = 0.5f;  // the aim line's last dot, as a share of its first (SlingshotSceneParts)

        private Scene scene;

        [TearDown]
        public void TearDown()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void YarnSprite_IsTheBallOnAClearBackground()
        {
            Assert.IsTrue(File.Exists(YarnBallSprite.Path), $"{YarnBallSprite.Path} missing (run the scene rebuild)");
            var image = new Texture2D(2, 2);
            image.LoadImage(File.ReadAllBytes(YarnBallSprite.Path));
            Assert.Less(image.GetPixel(2, 2).a, 0.05f, "corner should be clear");
            var middle = image.GetPixel(image.width / 2, image.height / 2);
            Assert.Greater(middle.a, 0.95f, "middle should be solid ball");
            Assert.Greater(middle.r, middle.b, "the yarn ball is red, not blue");
        }

        [Test]
        public void GhostBall_ShowsTheYarnBall()
        {
            var ghost = Find("Ghost Ball").GetComponent<Image>();
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Sprite>(YarnBallSprite.Path), ghost.sprite);
            Assert.AreEqual(Color.white, ghost.color, "the picture keeps its own colours");
        }

        [Test]
        public void Trail_LooksLikeTheAimLine()
        {
            var first = Find("Trail 0");
            var last = Find($"Trail {CoachSceneParts.TrailDots - 1}");
            foreach (var dot in new[] { first, last })
            {
                var c = dot.GetComponent<Image>().color;
                Assert.AreEqual(1f, Mathf.Min(c.r, c.g, c.b), 1e-3f, $"{dot.name} should be white like the aim dots");
            }
            Assert.AreEqual(TipScale, last.sizeDelta.x / first.sizeDelta.x, 1e-3f, "the trail thins like the aim line");
        }

        private RectTransform Find(string name)
        {
            scene = EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath, OpenSceneMode.Additive);
            var coach = Object.FindAnyObjectByType<CoachOverlay>(FindObjectsInactive.Include);
            Assert.IsNotNull(coach, "the scene has no guide");
            foreach (var rect in coach.GetComponentsInChildren<RectTransform>(true))
                if (rect.name == name) return rect;
            Assert.Fail($"guide has no {name}");
            return null;
        }
    }
}
