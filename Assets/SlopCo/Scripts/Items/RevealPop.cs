using UnityEngine;
using SlopCo.Core;

namespace SlopCo.Items
{
    /// <summary>
    /// Tiny self-destructing pickup "pop" — a sphere that scales up over a short lifetime, then destroys itself.
    /// Spawned CLIENT-side by <see cref="ItemCapsule"/>'s reveal (no networking, no art asset) so the gacha
    /// pickup reads on every screen. A richer per-item kit model is a later art pass (see ItemDef.modelKey).
    /// </summary>
    public sealed class RevealPop : MonoBehaviour
    {
        [SerializeField] private float lifetime = 0.5f;
        private float _t;
        private Renderer _r;
        private MaterialPropertyBlock _mpb;
        private SpriteRenderer _icon;   // optional capsule picture rising out of the pop
        private Camera _cam;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake() { _r = GetComponent<Renderer>(); _mpb = new MaterialPropertyBlock(); }

        private void Update()
        {
            _t += Time.deltaTime;
            float k = _t / lifetime;
            if (k > 1f) k = 1f;
            transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.4f, k);
            if (_r != null)
            {
                _r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, new Color(1f, 0.9f, 0.4f));
                _r.SetPropertyBlock(_mpb);
            }
            if (_icon != null)
            {
                var t = _icon.transform;
                WorldIcon.Fit(_icon, 0.9f);   // undo the growing sphere's scale on this child
                t.position = transform.position + Vector3.up * (0.4f + 0.8f * k);
                if (_cam == null) _cam = Camera.main;
                if (_cam != null) t.rotation = Quaternion.LookRotation(t.position - _cam.transform.position);
                WorldIcon.SetAlpha(_icon, 1f - k * k);
            }
            if (_t >= lifetime) Destroy(gameObject);
        }

        /// <summary>Spawn a one-shot reveal pop at a world point (client-side, auto-destroys).</summary>
        public static void Spawn(Vector3 pos, Sprite icon = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ItemRevealPop";
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.3f;
            var pop = go.AddComponent<RevealPop>();
            if (icon != null)
            {
                // Child of the pop so it is destroyed with it; Update keeps its size fixed while the sphere grows.
                pop._icon = WorldIcon.Add(go.transform, icon, Color.white, 0.9f, Vector3.up * 0.4f);
                pop._icon.name = "CapsuleIcon";
            }
        }
    }
}
