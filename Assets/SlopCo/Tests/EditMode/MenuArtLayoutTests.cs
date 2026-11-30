using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SlopCo.Core;
using SlopCo.UI;

namespace SlopCo.Tests.EditMode
{
    /// <summary>
    /// Title logo, map-button thumbnails and help pictures against the live Bootstrap.unity, with the
    /// <see cref="ShopLayoutTests"/> analytic canvas math.
    /// </summary>
    public class MenuArtLayoutTests
    {
        private Scene _scene;
        private static readonly string[] MapButtons = { "Map1Btn", "Map2Btn", "Map3Btn", "Map4Btn", "RandomBtn" };

        [OneTimeSetUp]
        public void OpenScene()
        {
            _scene = EditorSceneManager.OpenScene("Assets/SlopCo/Scenes/Bootstrap.unity", OpenSceneMode.Additive);
        }

        [OneTimeTearDown]
        public void CloseScene()
        {
            EditorSceneManager.CloseScene(_scene, true);
        }

        private static Rect CanvasRect(float screenW, float screenH)
        {
            float h = 1920f * screenH / screenW;
            return new Rect(-960f, -h / 2f, 1920f, h);
        }

        private static Rect ChildRect(RectTransform rt, Rect parent)
        {
            Vector2 aMin = parent.min + Vector2.Scale(rt.anchorMin, parent.size);
            Vector2 aMax = parent.min + Vector2.Scale(rt.anchorMax, parent.size);
            Vector2 size = (aMax - aMin) + rt.sizeDelta;
            Vector2 pivotPt = aMin + Vector2.Scale(aMax - aMin, rt.pivot) + rt.anchoredPosition;
            Vector2 min = pivotPt - Vector2.Scale(size, rt.pivot);
            return new Rect(min, size);
        }

        private static Rect ResolveRect(Transform t, Rect canvasRect)
        {
            var chain = new List<RectTransform>();
            for (var cur = t; cur != null && cur.GetComponent<Canvas>() == null; cur = cur.parent)
                chain.Add(cur.GetComponent<RectTransform>());
            chain.Reverse();
            Rect rect = canvasRect;
            foreach (var rt in chain) rect = ChildRect(rt, rect);
            return rect;
        }

        private Transform Find(string path)
        {
            var parts = path.Split(new[] { '/' }, 2);
            foreach (var go in _scene.GetRootGameObjects())
                if (go.name == parts[0]) return go.transform.Find(parts[1]);
            return null;
        }

        private static void AssertContains(Rect outer, Rect inner, string what)
        {
            Assert.That(inner.xMin, Is.GreaterThanOrEqualTo(outer.xMin), what + " left");
            Assert.That(inner.xMax, Is.LessThanOrEqualTo(outer.xMax), what + " right");
            Assert.That(inner.yMin, Is.GreaterThanOrEqualTo(outer.yMin), what + " bottom");
            Assert.That(inner.yMax, Is.LessThanOrEqualTo(outer.yMax), what + " top");
        }

        [TestCase(Language.English, 1920f, 1080f)]
        [TestCase(Language.English, 2560f, 1080f)]
        [TestCase(Language.Korean, 1920f, 1080f)]
        [TestCase(Language.Korean, 2560f, 1080f)]
        public void TitleLogo_VisiblePart_StaysAboveSubtitle_AndInsideCanvas(Language language, float w, float h)
        {
            Transform title = Find("MenuCanvas/MainMenuPanel/Title");
            Assert.NotNull(title, "Title missing");
            var logo = title.GetComponentInChildren<TitleLogo>(true);
            Assert.NotNull(logo, "Title has no TitleLogo");

            Rect canvas = CanvasRect(w, h);
            Rect titleRect = ResolveRect(title, canvas);
            Rect local = logo.VisibleRect(language);
            var visible = new Rect(titleRect.center + local.position, local.size);
            Rect sub = ResolveRect(Find("MenuCanvas/MainMenuPanel/Sub"), canvas);

            AssertContains(canvas, visible, language + " logo");
            Assert.That(visible.yMin, Is.GreaterThanOrEqualTo(sub.yMax + UITheme.Space2 - 0.01f), language + " logo crowds the subtitle");
        }

        [Test]
        public void MapButtons_HaveThumbnails_ClearOfTheirLabels()
        {
            Rect canvas = CanvasRect(1920f, 1080f);
            foreach (string name in MapButtons)
            {
                Transform btn = Find("MenuCanvas/MapSelectPanel/" + name);
                Assert.NotNull(btn, name + " missing");
                Transform thumb = btn.Find("Thumb");
                Assert.NotNull(thumb, name + "/Thumb missing");
                var img = thumb.GetComponent<Image>();
                Assert.That(img.sprite, Is.Not.Null, name + " thumbnail art");
                Assert.That(img.raycastTarget, Is.False, name + " thumbnail must not eat clicks");

                Rect b = ResolveRect(btn, canvas);
                Rect t = ResolveRect(thumb, canvas);
                Rect label = ResolveRect(btn.Find("Text"), canvas);
                AssertContains(b, t, name + "/Thumb");
                Assert.IsFalse(t.Overlaps(label), name + " thumbnail overlaps its label");
            }
        }

        [Test]
        public void HelpPictures_DoNotOverlapTheBody_AndStayOnScreen()
        {
            foreach (float w in new[] { 1920f, 2560f, 1440f })
            {
                Rect canvas = CanvasRect(w, 1080f);
                Rect body = ResolveRect(Find("MenuCanvas/HelpPanel/HBody"), canvas);
                foreach (string pic in new[] { "PicCarry", "PicFuse" })
                {
                    Transform t = Find("MenuCanvas/HelpPanel/" + pic);
                    Assert.NotNull(t, pic + " missing");
                    Assert.That(t.GetComponent<Image>().sprite, Is.Not.Null, pic + " art");
                    Rect r = ResolveRect(t, canvas);
                    Assert.IsFalse(r.Overlaps(body), pic + " overlaps the help text");
                    AssertContains(canvas, r, pic);
                }
            }
        }
    }
}
