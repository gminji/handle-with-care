using UnityEngine;
using UnityEngine.UI;

namespace SlopCo.UI
{
    /// <summary>
    /// Keeps a pictogram just before the first character of a uGUI <see cref="Text"/>, whatever the text's
    /// alignment and current length, and tints it with the text's colour so state colours (combo ramp,
    /// fuse warning) carry over. Lives on a child of the Text so it follows the text's scale punches and
    /// its active state. Runs in edit mode too, so layout tests and the Scene view see the real position.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public sealed class TextIcon : MonoBehaviour
    {
        [SerializeField] private Text target;
        [Tooltip("Icon edge length as a multiple of the target's font size.")]
        [SerializeField] private float sizeScale = 0.95f;
        [Tooltip("Space between the icon and the first character, in canvas units.")]
        [SerializeField] private float gap = 8f;
        [SerializeField] private bool tintWithText = true;

        private Image _image;
        private RectTransform _rt;

        public Text Target => target;

        private void OnEnable()
        {
            _image = GetComponent<Image>();
            _rt = (RectTransform)transform;
            Layout();
        }

        private void LateUpdate() => Layout();

        /// <summary>Places and tints the icon for the target's current text.</summary>
        public void Layout()
        {
            if (target == null) return;
            if (_rt == null) _rt = (RectTransform)transform;
            if (_image == null) _image = GetComponent<Image>();

            RectTransform textRt = target.rectTransform;
            Rect r = textRt.rect;
            float size = target.fontSize * sizeScale;
            float width = Mathf.Min(target.preferredWidth, r.width);

            float startX;
            switch (target.alignment)
            {
                case TextAnchor.UpperCenter:
                case TextAnchor.MiddleCenter:
                case TextAnchor.LowerCenter:
                    startX = r.center.x - width * 0.5f;
                    break;
                case TextAnchor.UpperRight:
                case TextAnchor.MiddleRight:
                case TextAnchor.LowerRight:
                    startX = r.xMax - width;
                    break;
                default:
                    startX = r.xMin;
                    break;
            }

            float lineHalf = target.fontSize * 0.62f;
            float y;
            switch (target.alignment)
            {
                case TextAnchor.UpperLeft:
                case TextAnchor.UpperCenter:
                case TextAnchor.UpperRight:
                    y = r.yMax - lineHalf;
                    break;
                case TextAnchor.LowerLeft:
                case TextAnchor.LowerCenter:
                case TextAnchor.LowerRight:
                    y = r.yMin + lineHalf;
                    break;
                default:
                    y = r.center.y;
                    break;
            }

            // The icon is a child of the target, so its local space is the target's rect space
            // offset by the target pivot; anchor it at that pivot to read coordinates directly.
            _rt.anchorMin = _rt.anchorMax = textRt.pivot;
            _rt.pivot = new Vector2(0.5f, 0.5f);
            _rt.sizeDelta = new Vector2(size, size);
            _rt.anchoredPosition = new Vector2(startX - gap - size * 0.5f, y);

            if (tintWithText) _image.color = target.color;
        }
    }
}
