using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SlopCo.UI;

namespace SlopCo.Tests.EditMode
{
    /// <summary>
    /// HUD and lobby pictograms (<see cref="TextIcon"/>) against the live Bootstrap.unity, with the
    /// <see cref="ShopLayoutTests"/> analytic canvas math: each icon has art, sits inside the canvas at three
    /// aspect ratios with long sample values, and the corner readouts' icons stay clear of their neighbours.
    /// </summary>
    public class HudIconLayoutTests
    {
        private Scene _scene;

        private static readonly Dictionary<string, string> Samples = new Dictionary<string, string>
        {
            { "HudCanvas/Cash", "$99,999" },
            { "HudCanvas/Quota", "QUOTA  $99,999" },
            { "HudCanvas/Timer", "10:00" },
            { "HudCanvas/Round", "DAY 99" },
            { "HudCanvas/ComboText", "x99  CHAIN!" },
            { "HudCanvas/FuseGaugeRoot/Label", "FUSE!" },
            { "HudCanvas/DashGaugeRoot/Label", "EXHAUSTED" },
            { "LobbyCanvas/LobbyPanel/PlayerCount", "PLAYERS 4/4" },
        };

        private static readonly string[] Corners = { "HudCanvas/Cash", "HudCanvas/Quota", "HudCanvas/Timer", "HudCanvas/Round" };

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

        private TextIcon IconOf(string path)
        {
            Transform text = Find(path);
            Assert.NotNull(text, path + " missing");
            Transform icon = text.Find("Icon");
            Assert.NotNull(icon, path + "/Icon missing");
            var ti = icon.GetComponent<TextIcon>();
            Assert.NotNull(ti, path + "/Icon has no TextIcon");
            return ti;
        }

        private Rect LaidOutIcon(string path, Rect canvas)
        {
            TextIcon ti = IconOf(path);
            ti.Target.text = Samples[path];
            ti.Layout();
            return ResolveRect(ti.transform, canvas);
        }

        [Test]
        public void EveryIcon_HasArtAndATarget()
        {
            foreach (string path in Samples.Keys)
            {
                TextIcon ti = IconOf(path);
                Assert.That(ti.Target, Is.SameAs(Find(path).GetComponent<Text>()), path + " target");
                Assert.That(ti.GetComponent<Image>().sprite, Is.Not.Null, path + " sprite");
                Assert.That(ti.GetComponent<Image>().raycastTarget, Is.False, path + " must not block clicks");
            }
        }

        [TestCase(1920f, 1080f)]
        [TestCase(2560f, 1080f)]
        [TestCase(1440f, 1080f)]
        public void Icons_StayInsideTheCanvas(float w, float h)
        {
            Rect canvas = CanvasRect(w, h);
            foreach (string path in Samples.Keys)
            {
                Rect icon = LaidOutIcon(path, canvas);
                Assert.That(icon.xMin, Is.GreaterThanOrEqualTo(canvas.xMin), path + " left");
                Assert.That(icon.xMax, Is.LessThanOrEqualTo(canvas.xMax), path + " right");
                Assert.That(icon.yMin, Is.GreaterThanOrEqualTo(canvas.yMin), path + " bottom");
                Assert.That(icon.yMax, Is.LessThanOrEqualTo(canvas.yMax), path + " top");
            }
        }

        [TestCase(1920f, 1080f)]
        [TestCase(2560f, 1080f)]
        [TestCase(1440f, 1080f)]
        public void CornerIcons_DoNotOverlapOtherReadouts(float w, float h)
        {
            Rect canvas = CanvasRect(w, h);
            foreach (string a in Corners)
            {
                Rect icon = LaidOutIcon(a, canvas);
                foreach (string b in Corners)
                {
                    if (a == b) continue;
                    Assert.IsFalse(icon.Overlaps(ResolveRect(Find(b), canvas)), a + " icon overlaps " + b);
                    Assert.IsFalse(icon.Overlaps(LaidOutIcon(b, canvas)), a + " icon overlaps " + b + " icon");
                }
            }
        }

        [Test]
        public void GaugeIcons_StayInsideTheirGauge()
        {
            Rect canvas = CanvasRect(1920f, 1080f);
            foreach (string path in new[] { "HudCanvas/FuseGaugeRoot/Label", "HudCanvas/DashGaugeRoot/Label" })
            {
                Rect icon = LaidOutIcon(path, canvas);
                Rect gauge = ResolveRect(Find(path).parent, canvas);
                Assert.That(icon.xMin, Is.GreaterThanOrEqualTo(gauge.xMin), path + " left");
                Assert.That(icon.yMin, Is.GreaterThanOrEqualTo(gauge.yMin - 0.5f), path + " bottom");
                Assert.That(icon.yMax, Is.LessThanOrEqualTo(gauge.yMax + 0.5f), path + " top");
            }
        }
    }
}
