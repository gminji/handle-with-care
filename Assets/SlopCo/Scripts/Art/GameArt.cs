using UnityEngine;

namespace SlopCo.Art
{
    /// <summary>
    /// Every generated 2D image the game uses (docs/IMAGE_ASSET_SPEC.md), in one asset so UI screens,
    /// world billboards and particle code read them from the same place. <see cref="GameArtHolder"/> in
    /// Bootstrap.unity publishes it as <see cref="Current"/>.
    ///
    /// Every lookup returns null when the asset is missing (EditMode tests, a spawn before the holder's
    /// Awake), and every caller keeps its old text glyph or untextured look in that case.
    /// Arrays are indexed by the game's own ids: augment id, item id, (int)DayModifier - 1, (int)MetaUpgrade,
    /// (int)CargoArchetype, crew rank tier, (int)Grade, ping/emote wheel slot.
    /// </summary>
    [CreateAssetMenu(menuName = "SlopCo/Game Art", fileName = "GameArt")]
    public sealed class GameArt : ScriptableObject
    {
        public static GameArt Current { get; set; }

        [Header("Brand")]
        public Sprite logoEn;
        public Sprite logoKo;
        public Sprite logoSlopCo;
        public Texture2D appIcon;

        [Header("Screens")]
        public Sprite[] maps = new Sprite[4];
        public Sprite mapRandom;
        public Sprite stampFired;
        public Sprite stampDelivered;
        public Sprite[] tutorial = new Sprite[4];

        [Header("Icons by game id")]
        public Sprite[] modifiers = new Sprite[8];
        public Sprite[] augments = new Sprite[12];
        public Sprite[] items = new Sprite[6];
        public Sprite itemCapsule;
        public Sprite[] upgrades = new Sprite[5];
        public Sprite[] cargo = new Sprite[4];
        public Sprite[] ranks = new Sprite[5];
        public Sprite[] grades = new Sprite[5];
        public Sprite mvpHauler;
        public Sprite mvpButterfingers;
        public Sprite[] pingEmotes = new Sprite[6];

        [Header("HUD pictograms (white, tinted by Image.color)")]
        public Sprite hudFuse;
        public Sprite hudStamina;
        public Sprite hudCash;
        public Sprite hudQuota;
        public Sprite hudTimer;
        public Sprite hudDay;
        public Sprite hudChain;
        public Sprite hudVoice;
        public Sprite hudRecord;
        public Sprite hudCrew;

        [Header("World textures")]
        public Texture2D decalFragile;
        public Texture2D decalThisSideUp;
        public Texture2D decalVanLivery;
        public Texture2D decalLaneChevrons;
        public Texture2D decalDeliveryZone;
        public Texture2D posterZeroDays;
        public Texture2D posterEmployeeOfMonth;
        public Texture2D hazardStripes;

        [Header("Particles")]
        public Texture2D vfxSmoke;
        public Texture2D vfxSpark;
        public Texture2D vfxFlash;
        public Texture2D vfxShockwave;
        public Texture2D vfxDust;
        public Texture2D vfxDebris;
        public Texture2D vfxCoin;
        [Tooltip("Particle material templates (URP Particles/Unlit, transparent). Juice clones one per picture; kept as assets so builds keep the transparent shader variants.")]
        public Material vfxAlphaMaterial;
        public Material vfxAdditiveMaterial;

        /// <summary>Element <paramref name="i"/> of <paramref name="list"/>, or null when either is out of range.</summary>
        public static Sprite At(Sprite[] list, int i) =>
            list != null && i >= 0 && i < list.Length ? list[i] : null;

        public static Sprite Augment(int id) => Current != null ? At(Current.augments, id) : null;
        public static Sprite Item(int id) => Current != null ? At(Current.items, id) : null;
        public static Sprite Modifier(int modifier) => Current != null ? At(Current.modifiers, modifier - 1) : null;
        public static Sprite Upgrade(int upgrade) => Current != null ? At(Current.upgrades, upgrade) : null;
        public static Sprite Cargo(int archetype) => Current != null ? At(Current.cargo, archetype) : null;
        public static Sprite Rank(int tier) => Current != null ? At(Current.ranks, tier) : null;
        public static Sprite Grade(int grade) => Current != null ? At(Current.grades, grade) : null;
        public static Sprite PingEmote(int slot) => Current != null ? At(Current.pingEmotes, slot) : null;
        public static Sprite Map(int index) => Current != null ? At(Current.maps, index) : null;
        public static Sprite Tutorial(int index) => Current != null ? At(Current.tutorial, index) : null;
    }
}
