using UnityEngine;
using UnityEngine.UI;

namespace SlopCo.UI
{
    /// <summary>
    /// Puts a small picture just before one line of a multi-line legacy <see cref="Text"/> (the results
    /// card's grade, new-record, crew-rank and MVP lines). The line is found by measuring the text up to it
    /// with the Text's own generator, so rich-text sizes and word wrap count without per-character data.
    /// </summary>
    public static class TextLineBadge
    {
        /// <summary>
        /// Extents of the line that ends at <paramref name="lineEnd"/> (exclusive index into <c>text.text</c>),
        /// in the Text's local space. False when there is no such line or it falls past the Text's rect
        /// (the body truncates, so a badge there would float over nothing).
        /// </summary>
        public static bool LineRect(Text text, int lineEnd, out Rect line)
        {
            line = default;
            string all = text != null ? text.text : null;
            if (string.IsNullOrEmpty(all) || lineEnd <= 0 || lineEnd > all.Length) return false;

            int start = all.LastIndexOf('\n', lineEnd - 1) + 1;
            Rect r = text.rectTransform.rect;
            TextGenerator gen = text.cachedTextGeneratorForLayout;
            TextGenerationSettings wrapped = text.GetGenerationSettings(new Vector2(r.width, 0f));
            float ppu = text.pixelsPerUnit;

            float bottom = gen.GetPreferredHeight(all.Substring(0, lineEnd), wrapped) / ppu;
            float top = start > 0 ? gen.GetPreferredHeight(all.Substring(0, start - 1), wrapped) / ppu : 0f;
            if (bottom > r.height + 0.5f) return false;

            int vertical = (int)text.alignment / 3;   // 0 upper, 1 middle, 2 lower
            if (vertical != 0)
            {
                float total = gen.GetPreferredHeight(all, wrapped) / ppu;
                float shift = vertical == 1 ? (r.height - total) * 0.5f : r.height - total;
                top += shift;
                bottom += shift;
            }

            TextGenerationSettings single = text.GetGenerationSettings(Vector2.zero);
            single.horizontalOverflow = HorizontalWrapMode.Overflow;
            float width = Mathf.Min(gen.GetPreferredWidth(all.Substring(start, lineEnd - start), single) / ppu, r.width);

            float x;
            switch ((int)text.alignment % 3)
            {
                case 0: x = r.xMin; break;
                case 2: x = r.xMax - width; break;
                default: x = r.center.x - width * 0.5f; break;
            }
            line = new Rect(x, r.yMax - bottom, width, bottom - top);
            return true;
        }

        /// <summary>
        /// Shows <paramref name="sprite"/> on <paramref name="badge"/> (a child of <paramref name="text"/>) left
        /// of the line ending at <paramref name="lineEnd"/>, as tall as that line up to <paramref name="maxSize"/>.
        /// Hides the badge when the sprite or the line is missing. Returns whether it is shown.
        /// </summary>
        public static bool Place(Text text, Image badge, Sprite sprite, int lineEnd, float gap = 10f, float maxSize = 64f)
        {
            if (badge == null) return false;
            Rect line = default;
            bool show = sprite != null && LineRect(text, lineEnd, out line);
            badge.enabled = show;
            if (!show) return false;

            float size = Mathf.Min(line.height, maxSize);
            badge.sprite = sprite;
            var rt = badge.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            Rect r = text.rectTransform.rect;
            rt.anchoredPosition = new Vector2(line.xMin - gap - size * 0.5f, line.center.y) - r.center;
            return true;
        }
    }
}
