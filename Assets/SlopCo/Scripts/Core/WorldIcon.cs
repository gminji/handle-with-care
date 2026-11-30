using UnityEngine;

namespace SlopCo.Core
{
    /// <summary>
    /// Picture for the camera-facing world billboards (ping marker, emote bubble, voice indicator, cargo type,
    /// pickup pop): a child <see cref="SpriteRenderer"/> sized in world units. Whoever owns it keeps the parent
    /// facing the camera, so the child only carries size and offset.
    /// </summary>
    public static class WorldIcon
    {
        /// <summary>World height of one <see cref="TextMesh"/> line at this font size and character size.</summary>
        public static float LineHeight(int fontSize, float characterSize) => fontSize * characterSize * 0.1f;

        /// <summary>Adds a child "Icon" showing <paramref name="sprite"/> <paramref name="worldHeight"/> units tall.</summary>
        public static SpriteRenderer Add(Transform parent, Sprite sprite, Color color, float worldHeight, Vector3 localPosition)
        {
            var go = new GameObject("Icon");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            Fit(sr, worldHeight);
            return sr;
        }

        /// <summary>Scales the renderer so its sprite is <paramref name="worldHeight"/> units tall, ignoring parent scale.</summary>
        public static void Fit(SpriteRenderer sr, float worldHeight)
        {
            if (sr == null) return;
            float h = sr.sprite != null ? sr.sprite.bounds.size.y : 0f;
            Transform parent = sr.transform.parent;
            float parentScale = parent != null ? Mathf.Max(parent.lossyScale.y, 0.0001f) : 1f;
            sr.transform.localScale = h > 0f ? Vector3.one * (worldHeight / h / parentScale) : Vector3.one;
        }

        /// <summary>Sets only the alpha of the renderer's tint.</summary>
        public static void SetAlpha(SpriteRenderer sr, float alpha)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }
}
