using Unity.Netcode;
using UnityEngine;
using SlopCo.Art;
using SlopCo.Core;
using SlopCo.Gameplay;

namespace SlopCo.Cargo
{
    /// <summary>
    /// THE HOOK. Turns a cargo into a LIVE BOMB whose fuse is the replicated <see cref="CargoCondition"/>
    /// (1 = calm, 0 = boom). The fuse burns down slowly on its own AND every bump drops it (the existing
    /// impact→Condition pipeline), so "carry it gently before it goes off in your friend's arms". As the
    /// fuse shortens the mesh glows redder and pulses faster on every client; at zero the server detonates:
    /// explosion force on nearby rigidbodies, screen shake + particle burst on everyone, and the run ends.
    /// Reuses Condition / ScreenShake / RoundManager — no netcode or physics-model changes.
    /// </summary>
    [RequireComponent(typeof(CargoCondition))]
    public sealed class CargoBomb : NetworkBehaviour
    {
        [Tooltip("Mesh renderers that pulse red as the fuse burns.")]
        [SerializeField] private Renderer[] glowRenderers;
        [Tooltip("Fuse burned per second even if untouched (bumps burn it faster via impact damage).")]
        [SerializeField] private float fuseDecayPerSecond = 0.03f;
        [Tooltip("Explosion radius / force at detonation.")]
        [SerializeField] private float blastRadius = 6f;
        [SerializeField] private float blastForce = 900f;

        /// <summary>Raised on every client when a bomb detonates (worldPos) — drives hit-stop / shake juice.</summary>
        public static event System.Action<Vector3> OnDetonated;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit albedo — separate from the fuse glow (_EmissionColor)
        private CargoCondition _condition;
        private CargoItem _cargoItem;
        private Rigidbody _rb;
        private MaterialPropertyBlock _mpb;
        private bool _detonated;
        private float _armTimer; // server-side post-spawn grace: fuse can't burn/detonate while > 0
        private float _blastMult = 1f; // today's modifier scales the blast (Demolition Day = bigger boom)
        private SpriteRenderer _typeIcon;   // cargo-type picture over a loose bomb (GameArt); hidden while carried
        private Renderer _bodyRenderer;
        private Camera _cam;

        // Replicated per-bomb archetype (server-write): drives the client-side tint + scale telegraph only. The
        // physics itself (fuse/friction/mass) is applied server-authoritatively and replicates on its own.
        private readonly NetworkVariable<byte> _archetype =
            new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Spawned bombs on this peer (HUD fuse meter, debug overlay) — no per-frame scene scans.</summary>
        public static readonly LiveSet<CargoBomb> Live = new LiveSet<CargoBomb>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Live.Clear();   // play mode without a domain reload

        /// <summary>Remaining fuse, 1 = calm → 0 = boom (the replicated Condition).</summary>
        public float Fuse => _condition != null ? _condition.Condition.Value : 1f;

        public override void OnNetworkSpawn()
        {
            Live.Add(this);
            _condition = GetComponent<CargoCondition>();
            _cargoItem = GetComponent<CargoItem>();
            _rb = GetComponent<Rigidbody>();
            _mpb = new MaterialPropertyBlock();
            _armTimer = GameConstants.BombArmingSeconds; // never blow the instant it appears

            _archetype.OnValueChanged += OnArchetypeChanged;
            ApplyArchetypeVisual((CargoArchetype)_archetype.Value); // reflect current value (late-join / server-set-before-spawn)
        }

        public override void OnNetworkDespawn()
        {
            Live.Remove(this);
            _archetype.OnValueChanged -= OnArchetypeChanged;
        }

        /// <summary>SERVER. Set this bomb's archetype (CargoSpawner, at spawn). Replicates the visual to clients.</summary>
        public void SetArchetype(CargoArchetype a) { if (!IsServer) return; _archetype.Value = (byte)a; }

        private void OnArchetypeChanged(byte previous, byte current) => ApplyArchetypeVisual((CargoArchetype)current);

        /// <summary>Server + every client apply the SAME local base-color tint + scale telegraph, so a
        /// Heavy/Slippery/Volatile bomb reads at a glance and scale stays consistent everywhere. Standard = clear
        /// tint + scale 1 = the prefab untouched (backward compatible).</summary>
        private void ApplyArchetypeVisual(CargoArchetype a)
        {
            transform.localScale = Vector3.one * CargoArchetypeTable.ScaleMult(a);
            SetTypeIcon(GameArt.Cargo((int)a));
            Color tint = CargoArchetypeTable.TintColor(a);
            if (tint.a < 0.01f || glowRenderers == null) return; // Standard — keep the prefab material
            foreach (var r in glowRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);          // preserve _EmissionColor written every frame by the fuse pulse
                _mpb.SetColor(BaseColorId, tint);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void SetTypeIcon(Sprite sprite)
        {
            if (sprite == null)
            {
                if (_typeIcon != null) { _typeIcon.sprite = null; _typeIcon.enabled = false; }
                return;
            }
            if (_typeIcon == null)
            {
                _typeIcon = WorldIcon.Add(transform, sprite, Color.white, GameConstants.CargoTypeIconSize, Vector3.zero);
                _typeIcon.name = "TypeIcon";
                if (glowRenderers != null && glowRenderers.Length > 0) _bodyRenderer = glowRenderers[0];
                if (_bodyRenderer == null) _bodyRenderer = GetComponentInChildren<MeshRenderer>();
            }
            _typeIcon.sprite = sprite;
            WorldIcon.Fit(_typeIcon, GameConstants.CargoTypeIconSize);   // the bomb's own scale just changed
        }

        // Keeps the type picture upright over the bomb (the bomb itself tumbles) and only while it lies loose.
        private void LateUpdate()
        {
            if (_typeIcon == null || _typeIcon.sprite == null) return;
            bool loose = _cargoItem == null || _cargoItem.State.Value == CarryState.Loose;
            if (_typeIcon.enabled != loose) _typeIcon.enabled = loose;
            if (!loose) return;

            float top = _bodyRenderer != null ? _bodyRenderer.bounds.max.y : transform.position.y;
            var t = _typeIcon.transform;
            t.position = new Vector3(transform.position.x, top + GameConstants.CargoTypeIconGap + GameConstants.CargoTypeIconSize * 0.5f, transform.position.z);
            if (_cam == null) _cam = Camera.main;
            if (_cam != null) t.rotation = Quaternion.LookRotation(t.position - _cam.transform.position);
        }

        /// <summary>SERVER. Arm the fuse with a per-second burn rate (escalates each day) and an optional
        /// blast multiplier from today's modifier. Clamped so a runaway value can't break chain-reaction physics.
        /// The single-arg shape stays valid for callers that don't scale the blast (backward compatible).</summary>
        public void Arm(float fuseDecay, float blastMult = 1f)
        {
            fuseDecayPerSecond = Mathf.Max(0f, fuseDecay);
            _blastMult = Mathf.Clamp(blastMult, 0.1f, 3f);
        }

        /// <summary>SERVER. Apply today's physics-surface twist to the cargo's colliders via a runtime
        /// <see cref="PhysicsMaterial"/> — Greasy Day makes it near-frictionless (skids out of grip / across the
        /// floor), Rubber Day makes it bouncy. Defaults (1, 0) are a no-op so normal days keep the prefab's own
        /// material (backward compatible). The server simulates the cargo body (server-authoritative
        /// NetworkRigidbody), so applying it here is enough — the resulting motion replicates like any other
        /// physics, no extra netcode. Friction uses Minimum-combine so it stays slippery against any floor without
        /// touching the floor asset; bounce uses Maximum-combine so it springs off whatever it hits.</summary>
        public void SetSurface(float frictionMult, float bounciness)
        {
            frictionMult = Mathf.Clamp(frictionMult, 0f, 4f);
            bounciness   = Mathf.Clamp01(bounciness);
            bool slippery = frictionMult < 0.999f;
            bool bouncy   = bounciness > 0.001f;
            if (!slippery && !bouncy) return; // normal day — leave the prefab material untouched

            const float baseFriction = 0.6f; // Unity's default PhysicsMaterial friction
            var pm = new PhysicsMaterial("DaySurface")
            {
                dynamicFriction = baseFriction * frictionMult,
                staticFriction  = baseFriction * frictionMult,
                frictionCombine = slippery ? PhysicsMaterialCombine.Minimum : PhysicsMaterialCombine.Average,
                bounciness      = bounciness,
                bounceCombine   = bouncy ? PhysicsMaterialCombine.Maximum : PhysicsMaterialCombine.Average,
            };
            foreach (var col in GetComponentsInChildren<Collider>())
                if (col != null && !col.isTrigger) col.sharedMaterial = pm;
        }

        private void Update()
        {
            if (_condition == null) return;
            float fuse = Mathf.Clamp01(_condition.Condition.Value); // 1 calm → 0 boom
            float danger = 1f - fuse;

            // Visual fuse — pulse faster + redder as it burns (all clients, off the replicated value).
            float hz = Mathf.Lerp(1.5f, 22f, danger);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * hz);
            float intensity = (0.25f + 2.75f * danger) * (0.4f + 0.6f * pulse);
            Color glow = new Color(1f, 0.12f, 0.06f) * intensity;
            if (glowRenderers != null)
                foreach (var r in glowRenderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(EmissionId, glow);
                    r.SetPropertyBlock(_mpb);
                }

            if (!IsServer) return;
            // A dropped player froze the run — the fuse waits too, or the vote itself would kill the crew.
            if (SlopCo.Gameplay.DisconnectVote.GameFrozen) return;
            // Delivered to the van = defused: never blows once it is safely dropped off.
            if (_cargoItem != null && _cargoItem.State.Value == CarryState.Delivered) return;

            // Arming grace: a fair window right after spawn — fuse paused, can't detonate. A fresh bomb
            // (or one thrown/dropped this instant) never explodes before the player can react.
            if (_armTimer > 0f) { _armTimer -= Time.deltaTime; return; }

            // Server burns the fuse over time; impacts already drop Condition via CargoCondition.ApplyImpact.
            if (!_detonated && fuse > 0f)
                _condition.Condition.Value = Mathf.Max(0f, _condition.Condition.Value - fuseDecayPerSecond * Time.deltaTime);
            if (!_detonated && _condition.Condition.Value <= 0.001f)
                Detonate();
        }

        private void Detonate()
        {
            _detonated = true;
            DetonateFxRpc(transform.position);

            float radius = blastRadius * _blastMult;   // today's modifier can supersize the boom
            float force = blastForce * _blastMult;
            foreach (var col in Physics.OverlapSphere(transform.position, radius))
            {
                var rb = col.attachedRigidbody;
                if (rb != null && rb != _rb)
                    rb.AddExplosionForce(force, transform.position, radius, 1.5f, ForceMode.Impulse);

                // CHAIN REACTION: a blast lights any nearby bomb's fuse → cascading detonations.
                var other = col.GetComponentInParent<CargoBomb>();
                if (other != null && other != this && !other._detonated && other._condition != null)
                    other._condition.Condition.Value = 0f; // detonates on its next server tick
            }

            var rm = ServiceLocator.Get<RoundManager>();
            if (rm != null) rm.EndRunNow();

            var netObj = GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsSpawned) netObj.Despawn(true);
        }

        [Rpc(SendTo.Everyone)]
        private void DetonateFxRpc(Vector3 pos)
        {
            ScreenShake.Add(1f);
            Boom(pos);
            OnDetonated?.Invoke(pos); // hit-stop / extra juice listeners
        }

        // Same burst helper as the rest of the game's juice. With the art registry: flash + smoke + ground
        // shockwave + sparks (54 particles, under the old 60); without it, the original 60 orange squares.
        private static void Boom(Vector3 pos)
        {
            GameArt art = GameArt.Current;
            if (art == null)
            {
                Juice.Burst(pos, new Color(1f, 0.55f, 0.15f), 60, 11f, size: 0.35f, lifetime: 0.9f, gravity: 1.1f);
                return;
            }
            Juice.Burst(pos, Color.white, 1, 0f, art.vfxFlash, size: 5f, lifetime: 0.2f, gravity: 0f, additive: true, grow: 1.4f);
            Juice.Burst(pos, new Color(0.32f, 0.3f, 0.3f, 0.9f), 12, 1.6f, art.vfxSmoke, size: 1.8f, lifetime: 1.6f, gravity: -0.08f, grow: 2f);
            Juice.Burst(pos + Vector3.up * 0.15f, new Color(1f, 0.8f, 0.5f), 1, 0f, art.vfxShockwave, size: 1f, lifetime: 0.4f,
                        gravity: 0f, additive: true, grow: 10f, ground: true);
            Juice.Burst(pos, new Color(1f, 0.7f, 0.3f), 40, 11f, art.vfxSpark, size: 0.3f, lifetime: 0.9f, gravity: 1.1f, additive: true);
        }
    }
}
