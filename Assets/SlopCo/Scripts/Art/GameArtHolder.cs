using UnityEngine;

namespace SlopCo.Art
{
    /// <summary>
    /// Publishes the scene's <see cref="GameArt"/> as <see cref="GameArt.Current"/> before other scripts
    /// wake up — the same serialized-reference pattern as CargoSpawner.registry / MapManager.maps.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameArtHolder : MonoBehaviour
    {
        [SerializeField] private GameArt art;

        public GameArt Art => art;

        private void Awake() => GameArt.Current = art;

        private void OnEnable()
        {
            if (art != null) GameArt.Current = art;
        }

        // Leaving play mode keeps static state (no domain reload on exit), so clear what this holder published.
        private void OnDisable()
        {
            if (GameArt.Current == art) GameArt.Current = null;
        }
    }
}
