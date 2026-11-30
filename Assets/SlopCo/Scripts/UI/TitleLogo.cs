using UnityEngine;
using UnityEngine.UI;
using SlopCo.Art;
using SlopCo.Core;

namespace SlopCo.UI
{
    /// <summary>
    /// Shows the game logo in place of the title text for languages that have one (English, Korean) and
    /// leaves the localized text title for the others. The logo pictures carry wide transparent margins,
    /// so the Image is sized from each picture's visible box (<see cref="enVisible"/>, <see cref="koVisible"/>,
    /// in texture pixels, origin top-left) to make the visible part fill <see cref="visibleArea"/>.
    /// Lives on a child of the title Text, so the title keeps its place in the menu's sibling order.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public sealed class TitleLogo : MonoBehaviour
    {
        [SerializeField] private Text title;
        [Tooltip("Visible box of the English logo in texture pixels: x, y (from the top), width, height.")]
        [SerializeField] private RectInt enVisible = new RectInt(61, 119, 1413, 787);
        [SerializeField] private RectInt koVisible = new RectInt(61, 308, 1413, 409);
        [Tooltip("Where the visible logo goes, in the title's local space (centre-relative).")]
        [SerializeField] private Rect visibleArea = new Rect(-450f, -60f, 900f, 165f);

        private Image _image;

        private void OnEnable()
        {
            Localization.OnLanguageChanged += Apply;
            Apply();
        }

        private void OnDisable() => Localization.OnLanguageChanged -= Apply;

        // GameArt.Current is published in the holder's Awake; Start runs after every Awake, so a logo
        // that woke first still picks up the art.
        private void Start() => Apply();

        /// <summary>Picks the current language's logo, sizes it and hides or shows the title text.</summary>
        public void Apply() => Apply(Localization.Current);

        public void Apply(Language language)
        {
            // Only switch at play time: in the editor the scene keeps the text title on and the logo off, so
            // saving the scene never depends on whatever art registry happened to be loaded.
            if (!Application.isPlaying) return;
            if (_image == null) _image = GetComponent<Image>();
            GameArt art = GameArt.Current;
            Sprite sprite = null;
            RectInt visible = default;
            if (art != null && language == Language.English) { sprite = art.logoEn; visible = enVisible; }
            else if (art != null && language == Language.Korean) { sprite = art.logoKo; visible = koVisible; }

            _image.sprite = sprite;
            _image.enabled = sprite != null;
            if (title != null) title.enabled = sprite == null;
            if (sprite == null || visible.width <= 0 || visible.height <= 0) return;

            float texW = sprite.rect.width, texH = sprite.rect.height;
            float s = Mathf.Min(visibleArea.width / visible.width, visibleArea.height / visible.height);
            var rt = (RectTransform)transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(texW * s, texH * s);
            // Offset of the visible box's centre from the texture centre, in canvas units (y up).
            float dx = (visible.x + visible.width * 0.5f - texW * 0.5f) * s;
            float dy = -(visible.y + visible.height * 0.5f - texH * 0.5f) * s;
            rt.anchoredPosition = visibleArea.center - new Vector2(dx, dy);
        }

        /// <summary>The visible part of the logo in the title's local space, for layout tests.</summary>
        public Rect VisibleRect(Language language)
        {
            RectInt visible = language == Language.Korean ? koVisible : enVisible;
            float s = Mathf.Min(visibleArea.width / visible.width, visibleArea.height / visible.height);
            var size = new Vector2(visible.width * s, visible.height * s);
            return new Rect(visibleArea.center - size * 0.5f, size);
        }
    }
}
