using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SlopCo.Art;
using SlopCo.Cargo;
using SlopCo.Core;
using SlopCo.Gameplay;
using SlopCo.Items;
using SlopCo.Player;

namespace SlopCo.Tests.EditMode
{
    /// <summary>
    /// Pins the generated-art registry (Settings/GameArt.asset): every slot is filled, every id-indexed
    /// array is as long as the catalog it is indexed by, and Bootstrap.unity publishes it.
    /// </summary>
    public class GameArtTests
    {
        private const string RegistryPath = "Assets/SlopCo/Settings/GameArt.asset";
        private GameArt _art;

        [SetUp]
        public void Load()
        {
            _art = AssetDatabase.LoadAssetAtPath<GameArt>(RegistryPath);
            Assert.That(_art, Is.Not.Null, RegistryPath + " is missing");
        }

        [Test]
        public void EverySlot_IsFilled()
        {
            foreach (FieldInfo f in typeof(GameArt).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object value = f.GetValue(_art);
                if (value is UnityEngine.Object[] list)
                {
                    for (int i = 0; i < list.Length; i++)
                        Assert.That(list[i] != null, f.Name + "[" + i + "] is empty");
                }
                else
                {
                    Assert.That(value as UnityEngine.Object != null, f.Name + " is empty");
                }
            }
        }

        [Test]
        public void IdIndexedArrays_MatchTheirCatalogs()
        {
            Assert.That(_art.augments.Length, Is.EqualTo(AugmentSystem.CatalogCount), "augments");
            Assert.That(_art.items.Length, Is.EqualTo(ItemCatalog.Count), "items");
            Assert.That(_art.modifiers.Length, Is.EqualTo(Enum.GetValues(typeof(DayModifier)).Length - 1), "modifiers (None has no icon)");
            Assert.That(_art.upgrades.Length, Is.EqualTo(Enum.GetValues(typeof(MetaUpgrade)).Length), "upgrades");
            Assert.That(_art.cargo.Length, Is.EqualTo(Enum.GetValues(typeof(CargoArchetype)).Length), "cargo");
            Assert.That(_art.ranks.Length, Is.EqualTo(CrewRankMath.Thresholds.Length), "ranks");
            Assert.That(_art.grades.Length, Is.EqualTo(Enum.GetValues(typeof(Grade)).Length), "grades");
            Assert.That(_art.pingEmotes.Length, Is.EqualTo(PingEmoteController.Items.Length), "ping/emote slots");
        }

        [Test]
        public void Lookups_ReturnNull_WhenNoRegistryIsPublished()
        {
            GameArt saved = GameArt.Current;
            try
            {
                GameArt.Current = null;
                Assert.That(GameArt.Augment(0), Is.Null);
                Assert.That(GameArt.Modifier((int)DayModifier.RushHour), Is.Null);
                Assert.That(GameArt.PingEmote(0), Is.Null);
            }
            finally
            {
                GameArt.Current = saved;
            }
        }

        [Test]
        public void Lookups_UseGameIds()
        {
            GameArt saved = GameArt.Current;
            try
            {
                GameArt.Current = _art;
                Assert.That(GameArt.Modifier((int)DayModifier.None), Is.Null, "None has no icon");
                Assert.That(GameArt.Modifier((int)DayModifier.RushHour), Is.SameAs(_art.modifiers[0]));
                Assert.That(GameArt.Item(0), Is.SameAs(_art.items[0]));
                Assert.That(GameArt.Augment(AugmentSystem.CatalogCount), Is.Null, "out of range");
            }
            finally
            {
                GameArt.Current = saved;
            }
        }

        [Test]
        public void BootstrapScene_PublishesTheRegistry()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/SlopCo/Scenes/Bootstrap.unity", OpenSceneMode.Additive);
            try
            {
                GameArtHolder found = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    found = root.GetComponentInChildren<GameArtHolder>(true);
                    if (found != null) break;
                }
                Assert.That(found, Is.Not.Null, "no GameArtHolder in Bootstrap.unity");
                Assert.That(found.Art, Is.SameAs(_art));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
