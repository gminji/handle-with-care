using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using SlopCo.Art;
using SlopCo.Core;
using SlopCo.Cargo;
using SlopCo.UI;    // UITheme — world FX shares the HUD's payout/damage colours (see HandleDamage/HandleDeliver)

namespace SlopCo.Gameplay
{
    /// <summary>
    /// Converts the already-broadcast FX events into on-screen WEIGHT: camera shake, a debris/confetti
    /// particle burst, and a world-space floating number — all scaled by severity so a $200 catastrophe
    /// reads bigger than a $3 scuff. This is the "OH MY GOD" / clip primitive the whole virality loop
    /// depends on. Runs on every client (events are replicated), no netcode added.
    /// </summary>
    public sealed class Juice : MonoBehaviour
    {
        private static Material _particleMat;
        private static readonly Dictionary<(Texture, bool), Material> _pictureMats = new Dictionary<(Texture, bool), Material>();

        private float _hitStop;

        private void OnEnable()
        {
            CargoCondition.OnDamageFx += HandleDamage;
            DeliveryZone.OnDelivered += HandleDeliver;
            CargoBomb.OnDetonated += HandleDetonation;
        }

        private void OnDisable()
        {
            CargoCondition.OnDamageFx -= HandleDamage;
            DeliveryZone.OnDelivered -= HandleDeliver;
            CargoBomb.OnDetonated -= HandleDetonation;
            if (_hitStop > 0f) { _hitStop = 0f; Time.timeScale = 1f; } // restore on teardown
        }

        // The boom is the money shot: brief slow-mo + a heavy shake punch on any detonation.
        private void HandleDetonation(Vector3 pos)
        {
            ScreenShake.Add(1.2f);
            _hitStop = 0.35f;
            Time.timeScale = 0.18f;
        }

        private void Update()
        {
            if (_hitStop > 0f)
            {
                _hitStop -= Time.unscaledDeltaTime;
                if (_hitStop <= 0f) Time.timeScale = 1f;
            }
        }

        private void HandleDamage(Vector3 pos, int valueLost, bool bigSmash)
        {
            float sev = Mathf.Clamp01(valueLost / 60f);
            ScreenShake.Add(bigSmash ? 0.7f : 0.12f + 0.4f * sev);
            Vector3 at = pos + Vector3.up * 0.5f;
            int chips = bigSmash ? 30 : 8 + Mathf.RoundToInt(sev * 14f);
            float speed = bigSmash ? 6.5f : 3f;
            GameArt art = GameArt.Current;
            if (art == null)
                Burst(at, bigSmash ? new Color(1f, 0.5f, 0.2f) : new Color(0.85f, 0.85f, 0.9f), chips, speed);
            else
            {
                // Cardboard chips fly, a dust puff hangs where it hit.
                Burst(at, Color.white, chips, speed, art.vfxDebris, size: bigSmash ? 0.32f : 0.24f);
                Burst(at, new Color(0.82f, 0.78f, 0.72f, 0.8f), bigSmash ? 8 : 3, 0.8f, art.vfxDust,
                      size: bigSmash ? 1.4f : 0.8f, lifetime: 0.9f, gravity: -0.05f, grow: 1.8f);
            }
            // Same tokens HudController:105 uses for the canvas-side popup — the two fire on one event and
            // must read as the same colour in world space and on the HUD.
            FloatingNumber.Spawn(pos + Vector3.up * 1.3f, "-$" + valueLost,
                  bigSmash ? UITheme.DangerFill : UITheme.Warning, bigSmash ? 1.7f : 1f);
        }

        private void HandleDeliver(Vector3 pos, int payout)
        {
            ScreenShake.Add(0.22f);
            Vector3 at = pos + Vector3.up * 1f;
            GameArt art = GameArt.Current;
            if (art == null)
                Burst(at, UITheme.SuccessFill, 32, 5.5f);
            else
            {
                // Same 32 particles as before: coins arc out, sparks flash in the payout colour.
                Burst(at, Color.white, 14, 5.5f, art.vfxCoin, size: 0.38f, lifetime: 0.9f);
                Burst(at, UITheme.SuccessFill, 18, 4f, art.vfxSpark, size: 0.3f, lifetime: 0.45f, gravity: 0.3f, additive: true);
            }
            FloatingNumber.Spawn(pos + Vector3.up * 1.7f, "+$" + payout, UITheme.PayoutGreen, 1.5f);
        }

        private static Material ParticleMat()
        {
            if (_particleMat != null) return _particleMat;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _particleMat = new Material(sh);
            return _particleMat;
        }

        /// <summary>
        /// Clone of the registry's template (or a fresh URP particle material) showing <paramref name="texture"/>,
        /// cached per picture and blend so every burst of one kind shares a material.
        /// </summary>
        private static Material ParticleMat(Texture2D texture, bool additive)
        {
            if (_pictureMats.TryGetValue((texture, additive), out var cached) && cached != null) return cached;
            GameArt art = GameArt.Current;
            Material template = art == null ? null : additive ? art.vfxAdditiveMaterial : art.vfxAlphaMaterial;
            Material m;
            if (template != null) m = new Material(template);
            else
            {
                m = new Material(ParticleMat());
                ConfigureParticleMaterial(m, additive);
            }
            m.name = "FX_" + texture.name + (additive ? "_Add" : "");
            m.mainTexture = texture;
            if (m.HasProperty(BaseMapId)) m.SetTexture(BaseMapId, texture);
            _pictureMats[(texture, additive)] = m;
            return m;
        }

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        /// <summary>
        /// Makes a URP Particles/Unlit material transparent — alpha-blended, or additive for flashes and sparks.
        /// The editor's registry builder uses this for the template assets too, so both paths match.
        /// </summary>
        public static void ConfigureParticleMaterial(Material m, bool additive)
        {
            m.SetFloat("_Surface", 1f);                 // transparent
            m.SetFloat("_Blend", additive ? 2f : 0f);   // URP blend mode: 0 alpha, 2 additive
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        /// <summary>
        /// One-shot particle burst. Without <paramref name="texture"/> it is the original plain-square burst;
        /// with one, particles show that picture, spin, and fade out. <paramref name="grow"/> is the size at
        /// the end of life relative to the start; <paramref name="ground"/> lays the particles flat (shockwave).
        /// </summary>
        public static void Burst(Vector3 pos, Color color, int count, float speed,
                                 Texture2D texture = null, float size = 0.14f, float lifetime = 0.7f, float gravity = 1.3f,
                                 bool additive = false, float grow = 1f, bool ground = false)
        {
            var go = new GameObject("FX_Burst");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.gravityModifier = gravity;
            main.startColor = color;
            main.maxParticles = count;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.12f;
            if (texture != null)
            {
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var fade = ps.colorOverLifetime;
                fade.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
                fade.color = g;
            }
            if (grow > 0f && !Mathf.Approximately(grow, 1f))
            {
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(grow, AnimationCurve.Linear(0f, 1f / grow, 1f, 1f));
            }
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.material = texture != null ? ParticleMat(texture, additive) : ParticleMat();
            r.renderMode = ground ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            ps.Emit(count);
            Object.Destroy(go, lifetime + 0.6f);
        }
    }
}
