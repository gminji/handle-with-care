using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SlopCo.Art;
using SlopCo.Core;
using SlopCo.UI;

namespace SlopCo.Tests.EditMode
{
    /// <summary>
    /// Results card art against the live Bootstrap.unity: the FIRED / DELIVERED stamp clears every
    /// translated title and the body, and the line badges sit left of their lines inside the card.
    /// Text is measured with the scene's own Text components; the scene is closed unsaved.
    /// </summary>
    public class ResultsArtLayoutTests
    {
        private const string CardPath = "ResultsRoot/ResultsPanel/Card";
        // Visible share of the stamp pictures (the FIRED one is the taller of the two).
        private static readonly Vector2 StampVisible = new Vector2(0.92f, 0.875f);

        private Scene _scene;
        private RectTransform _card;
        private Text _title, _body;

        [OneTimeSetUp]
        public void OpenScene()
        {
            _scene = EditorSceneManager.OpenScene("Assets/SlopCo/Scenes/Bootstrap.unity", OpenSceneMode.Additive);
            foreach (var go in _scene.GetRootGameObjects())
                if (go.name == "MenuCanvas") _card = (RectTransform)go.transform.Find(CardPath);
            Assert.NotNull(_card, "results card missing");
            _title = _card.Find("Title").GetComponent<Text>();
            _body = _card.Find("Body").GetComponent<Text>();
        }

        [OneTimeTearDown]
        public void CloseScene()
        {
            EditorSceneManager.CloseScene(_scene, true);
        }

        // Rect of a child RectTransform in its parent's centre-relative space (parent pivot at its centre).
        private static Rect LocalRect(RectTransform rt, Rect parent)
        {
            Vector2 aMin = parent.min + Vector2.Scale(rt.anchorMin, parent.size);
            Vector2 aMax = parent.min + Vector2.Scale(rt.anchorMax, parent.size);
            Vector2 size = (aMax - aMin) + rt.sizeDelta;
            Vector2 pivotPt = aMin + Vector2.Scale(aMax - aMin, rt.pivot) + rt.anchoredPosition;
            return new Rect(pivotPt - Vector2.Scale(size, rt.pivot), size);
        }

        private Rect CardSpace => new Rect(-_card.sizeDelta / 2f, _card.sizeDelta);

        [TestCase("phase.gameover")]
        [TestCase("res.day.survived")]
        [TestCase("res.day.short")]
        public void Stamp_ClearsTheTitleText_AndTheBody_InEveryLanguage(string key)
        {
            var stamp = _card.Find("Stamp") as RectTransform;
            Assert.NotNull(stamp, "Card/Stamp missing");
            Rect titleRect = LocalRect(_title.rectTransform, CardSpace);
            Rect bodyRect = LocalRect(_body.rectTransform, CardSpace);
            float angle = stamp.localEulerAngles.z * Mathf.Deg2Rad;
            Vector2 visible = Vector2.Scale(stamp.sizeDelta, StampVisible);
            float halfW = (visible.x * Mathf.Abs(Mathf.Cos(angle)) + visible.y * Mathf.Abs(Mathf.Sin(angle))) / 2f;
            float halfH = (visible.x * Mathf.Abs(Mathf.Sin(angle)) + visible.y * Mathf.Abs(Mathf.Cos(angle))) / 2f;

            string original = _title.text;
            try
            {
                for (int lang = 0; lang < 4; lang++)
                {
                    _title.text = Localization.Variant(key, lang).Replace("{day}", "99");
                    float width = _title.preferredWidth;
                    Vector2 centre = titleRect.center + ResultsUI.StampOffset(width, stamp.sizeDelta);
                    string what = key + "[" + lang + "]";
                    Assert.That(centre.x - halfW, Is.GreaterThan(titleRect.center.x + width / 2f), what + ": stamp covers the title");
                    Assert.That(centre.y - halfH, Is.GreaterThanOrEqualTo(bodyRect.yMax), what + ": stamp reaches into the body");
                    Assert.That(centre.x + halfW, Is.LessThanOrEqualTo(960f), what + ": stamp leaves the screen");
                }
            }
            finally { _title.text = original; }
        }

        [Test]
        public void LineBadges_SitLeftOfTheirLine_InsideTheCard_AndHideWhenTruncated()
        {
            var art = AssetDatabase.LoadAssetAtPath<GameArt>("Assets/SlopCo/Settings/GameArt.asset");
            Assert.NotNull(art, "GameArt.asset missing");
            var badge = _body.transform.Find("GradeBadge").GetComponent<Image>();
            Rect r = _body.rectTransform.rect;
            Rect cardInBody = new Rect(-_card.sizeDelta.x / 2f, r.yMin, _card.sizeDelta.x, r.height);

            string original = _body.text;
            try
            {
                string head = "CASH $99999   QUOTA $99999\n\nDeliveries: 99 (+$99999)\n\n— CHAOS RATING —";
                foreach (string line in new[]
                {
                    "\n" + UITheme.Size(UITheme.FontH2, "<b>S</b>") + "   x99 delivery chain — certified menace.",
                    "\n<b>RANK 5 — Legend</b>",
                })
                {
                    _body.text = head + line;
                    int end = _body.text.Length;
                    Assert.IsTrue(TextLineBadge.Place(_body, badge, art.grades[0], end), "badge not placed for " + line);
                    Assert.IsTrue(badge.enabled);
                    Assert.IsTrue(TextLineBadge.LineRect(_body, end, out Rect lineRect));

                    var rt = badge.rectTransform;
                    var b = new Rect(rt.anchoredPosition + r.center - rt.sizeDelta / 2f, rt.sizeDelta);
                    Assert.That(b.xMax, Is.LessThanOrEqualTo(lineRect.xMin + 0.01f), "badge covers its line");
                    Assert.That(b.xMin, Is.GreaterThanOrEqualTo(cardInBody.xMin), "badge leaves the card");
                    Assert.That(b.center.y, Is.InRange(lineRect.yMin, lineRect.yMax), "badge is not beside its line");
                }

                _body.text = head + new string('\n', 60) + "last";
                Assert.IsFalse(TextLineBadge.Place(_body, badge, art.grades[0], _body.text.Length), "truncated line still badged");
                Assert.IsFalse(badge.enabled);
            }
            finally
            {
                _body.text = original;
                badge.enabled = false;
            }
        }
    }
}
