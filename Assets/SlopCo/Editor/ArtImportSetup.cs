using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SlopCo.EditorTools
{
    /// <summary>
    /// One-time import settings for the generated 2D art (docs/IMAGE_ASSET_SPEC.md section 3.3).
    /// Run it again after adding or regenerating files under Art/Generated; the resulting .meta files are committed.
    /// </summary>
    public static class ArtImportSetup
    {
        public const string Root = "Assets/SlopCo/Art/Generated";

        [MenuItem("SlopCo/Art/Apply Generated Import Settings")]
        public static void ApplyMenu()
        {
            Debug.Log("[ArtImportSetup] " + Apply());
        }

        /// <summary>Applies the folder rules to every PNG under Root and returns a one-line summary.</summary>
        public static string Apply()
        {
            var counts = new Dictionary<string, int>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                string kind = Configure(importer, path);
                importer.SaveAndReimport();
                counts.TryGetValue(kind, out int n);
                counts[kind] = n + 1;
            }
            var parts = new List<string>();
            foreach (var kv in counts) parts.Add(kv.Key + "=" + kv.Value);
            return string.Join(", ", parts);
        }

        static string Configure(TextureImporter ti, string path)
        {
            string rel = path.Substring(Root.Length + 1);
            string file = System.IO.Path.GetFileName(path);
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;

            if (rel.StartsWith("Brand/app_icon"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = 1024;
                return "icon";
            }
            if (rel.StartsWith("UI/") || rel.StartsWith("Brand/"))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                bool large = rel.StartsWith("UI/Maps/") || rel.StartsWith("UI/Tutorial/") || rel.StartsWith("Brand/");
                ti.maxTextureSize = large ? 2048 : 512;
                return "sprite";
            }
            if (rel.StartsWith("Textures/"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.alphaIsTransparency = false;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 1024;
                return "tile";
            }
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = rel.StartsWith("Decals/");
            ti.maxTextureSize = file.Contains("van_livery") ? 2048 : 1024;
            return rel.StartsWith("VFX/") ? "vfx" : "decal";
        }

        public const string RegistryPath = "Assets/SlopCo/Settings/GameArt.asset";

        [MenuItem("SlopCo/Art/Rebuild GameArt Registry")]
        public static void BuildRegistryMenu()
        {
            Debug.Log("[ArtImportSetup] " + BuildRegistry());
        }

        /// <summary>Creates or refills Settings/GameArt.asset from the generated files and returns the number of empty slots.</summary>
        public static string BuildRegistry()
        {
            var art = AssetDatabase.LoadAssetAtPath<SlopCo.Art.GameArt>(RegistryPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<SlopCo.Art.GameArt>();
                AssetDatabase.CreateAsset(art, RegistryPath);
            }
            int missing = 0;
            Sprite S(string rel) { var s = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/" + rel); if (s == null) missing++; return s; }
            Texture2D T(string rel) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/" + rel); if (t == null) missing++; return t; }
            Sprite[] Many(string folder, params string[] names)
            {
                var list = new Sprite[names.Length];
                for (int i = 0; i < names.Length; i++) list[i] = S(folder + "/" + names[i] + ".png");
                return list;
            }

            art.logoEn = S("Brand/logo_handle_with_care_en.png");
            art.logoKo = S("Brand/logo_handle_with_care_ko.png");
            art.logoSlopCo = S("Brand/logo_slopco.png");
            art.appIcon = T("Brand/app_icon_1024.png");

            art.maps = Many("UI/Maps", "map_0_depot", "map_1_yard", "map_2_harbor", "map_3_rooftop");
            art.mapRandom = S("UI/Maps/map_random.png");
            art.stampFired = S("UI/Stamps/stamp_fired.png");
            art.stampDelivered = S("UI/Stamps/stamp_delivered.png");
            art.tutorial = Many("UI/Tutorial", "tut_01_grab", "tut_02_carry_together", "tut_03_fuse_warning", "tut_04_deliver");

            // DayModifier 1..8 (None has no icon).
            art.modifiers = Many("UI/Modifiers", "mod_rushhour", "mod_doubleload", "mod_hazardpay", "mod_demolition",
                "mod_scenicroute", "mod_payday", "mod_greasy", "mod_rubber");
            art.augments = Many("UI/Augments", "aug_00_lighter_load", "aug_01_adrenaline", "aug_02_big_hands", "aug_03_sprinter",
                "aug_04_steady_hands", "aug_05_insured_cargo", "aug_06_caffeine_rush", "aug_07_forklift", "aug_08_hazard_bonus",
                "aug_09_marathoner", "aug_10_greased_palms", "aug_11_pack_mule");
            // ItemCatalog ids 0..5 map to the files numbered 01..06.
            art.items = Many("UI/Items", "item_01_fancy_shoes", "item_02_cheer_flag", "item_03_hype_horn", "item_04_energy_drink",
                "item_05_comfy_insole", "item_06_thermos");
            art.itemCapsule = S("UI/Items/item_capsule.png");
            art.upgrades = Many("UI/Upgrades", "upg_cash", "upg_speed", "upg_debuff", "upg_buff", "upg_dash");
            art.cargo = Many("UI/Cargo", "cargo_standard", "cargo_volatile", "cargo_slippery", "cargo_heavy");
            art.ranks = Many("UI/Ranks", "rank_0_intern", "rank_1_driver", "rank_2_hauler", "rank_3_veteran", "rank_4_legend");
            art.grades = Many("UI/Grades", "grade_s", "grade_a", "grade_b", "grade_c", "grade_d");
            art.mvpHauler = S("UI/Mvp/mvp_hauler.png");
            art.mvpButterfingers = S("UI/Mvp/mvp_butterfingers.png");
            art.pingEmotes = Many("UI/PingEmote", "ping_here", "ping_danger", "ping_cargo", "emote_thanks", "emote_yes", "emote_no");

            art.hudFuse = S("UI/HUD/hud_fuse.png");
            art.hudStamina = S("UI/HUD/hud_stamina.png");
            art.hudCash = S("UI/HUD/hud_cash.png");
            art.hudQuota = S("UI/HUD/hud_quota.png");
            art.hudTimer = S("UI/HUD/hud_timer.png");
            art.hudDay = S("UI/HUD/hud_day.png");
            art.hudChain = S("UI/HUD/hud_chain.png");
            art.hudVoice = S("UI/HUD/hud_voice.png");
            art.hudRecord = S("UI/HUD/hud_record.png");
            art.hudCrew = S("UI/HUD/hud_crew.png");

            art.decalFragile = T("Decals/decal_fragile.png");
            art.decalThisSideUp = T("Decals/decal_this_side_up.png");
            art.decalVanLivery = T("Decals/decal_van_livery.png");
            art.decalLaneChevrons = T("Decals/decal_lane_chevrons.png");
            art.decalDeliveryZone = T("Decals/decal_delivery_zone.png");
            art.posterZeroDays = T("Decals/poster_zero_days.png");
            art.posterEmployeeOfMonth = T("Decals/poster_employee_of_month.png");
            art.hazardStripes = T("Textures/tile_hazard_stripes.png");

            art.vfxSmoke = T("VFX/vfx_smoke_puff.png");
            art.vfxSpark = T("VFX/vfx_spark.png");
            art.vfxFlash = T("VFX/vfx_explosion_flash.png");
            art.vfxShockwave = T("VFX/vfx_shockwave_ring.png");
            art.vfxDust = T("VFX/vfx_dust.png");
            art.vfxDebris = T("VFX/vfx_cardboard_debris.png");
            art.vfxCoin = T("VFX/vfx_coin.png");
            art.vfxAlphaMaterial = ParticleTemplate("VfxAlpha.mat", additive: false);
            art.vfxAdditiveMaterial = ParticleTemplate("VfxAdditive.mat", additive: true);
            if (art.vfxAlphaMaterial == null || art.vfxAdditiveMaterial == null) missing++;

            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            return "registry saved, missing=" + missing;
        }

        // Transparent URP particle material saved next to the registry, so a build keeps its shader variant.
        private static Material ParticleTemplate(string file, bool additive)
        {
            string path = System.IO.Path.GetDirectoryName(RegistryPath).Replace('\\', '/') + "/" + file;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) return null;
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            SlopCo.Gameplay.Juice.ConfigureParticleMaterial(m, additive);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
