using System.Collections.Generic;
using System.Reflection;
using AlienFarms.Data;
using AlienFarms.Match;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AlienFarms.Tests
{
    public sealed class LobbyConfigCatalogTests
    {
        private readonly List<ScriptableObject> _objects = new List<ScriptableObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (ScriptableObject instance in _objects)
            {
                Object.DestroyImmediate(instance);
            }

            _objects.Clear();
        }

        [Test]
        public void LookupAndClamp_UseStableIdsAndConfiguredDefaults()
        {
            LobbyConfigCatalog catalog = Create<LobbyConfigCatalog>();
            Assert.That(catalog.GetMap(0), Is.Null);
            Assert.That(catalog.MapCount, Is.Zero);

            MatchMapDefinition farm = CreateMap("farm", Create<ObstacleLayoutSettings>());
            MatchMapDefinition junkyard = CreateMap("junkyard", Create<ObstacleLayoutSettings>());
            MatchModeDefinition classic = CreateMode("classic");
            MatchModeDefinition blitz = CreateMode("blitz");
            SetField(catalog, "_maps", new[] { farm, junkyard });
            SetField(catalog, "_modes", new[] { classic, blitz });
            SetField(catalog, "_defaultMap", 1);
            SetField(catalog, "_defaultMode", 1);
            SetField(catalog, "_minPlayers", 3);

            Assert.That(catalog.MapCount, Is.EqualTo(2));
            Assert.That(catalog.ModeCount, Is.EqualTo(2));
            Assert.That(catalog.GetMap(0), Is.SameAs(farm));
            Assert.That(catalog.GetMode(1), Is.SameAs(blitz));
            Assert.That(catalog.IndexOfMap("junkyard"), Is.EqualTo(1));
            Assert.That(catalog.IndexOfMode("blitz"), Is.EqualTo(1));
            Assert.That(catalog.IndexOfMap("Junkyard"), Is.EqualTo(-1));
            Assert.That(catalog.IndexOfMode(null), Is.EqualTo(-1));
            Assert.That(catalog.ClampMap(0), Is.Zero);
            Assert.That(catalog.ClampMap(-1), Is.EqualTo(1));
            Assert.That(catalog.ClampMode(2), Is.EqualTo(1));
            Assert.That(catalog.MaxPlayersRange(2), Is.EqualTo((2, 2)));
            Assert.That(catalog.MaxPlayersRange(4), Is.EqualTo((3, 4)));
        }

        [Test]
        public void MatchRules_ResolveExactEntriesAndRequireBothSettings()
        {
            LobbyConfigCatalog catalog = Create<LobbyConfigCatalog>();
            MatchMapDefinition farm = CreateMap("farm", Create<ObstacleLayoutSettings>());
            MatchMapDefinition junkyard = CreateMap("junkyard", Create<ObstacleLayoutSettings>());
            MatchModeDefinition blitz = CreateMode("blitz");
            SetField(catalog, "_maps", new[] { farm, junkyard });
            SetField(catalog, "_modes", new[] { CreateMode("classic"), blitz });

            Assert.That(MatchRulesBootstrap.TryResolve(catalog, 1, 1, out var map, out var mode), Is.True);
            Assert.That(map, Is.SameAs(junkyard));
            Assert.That(mode, Is.SameAs(blitz));
            Assert.That(MatchRulesBootstrap.TryResolve(catalog, 2, 1, out _, out _), Is.False);
            Assert.That(MatchRulesBootstrap.TryResolve(null, 1, 1, out _, out _), Is.False);

            SetField(blitz, "_settings", null);
            Assert.That(MatchRulesBootstrap.TryResolve(catalog, 1, 1, out _, out _), Is.False);
        }

        [Test]
        public void Validate_ReportsDuplicateIdsInvalidIdsAndReorderedVariants()
        {
            LobbyConfigCatalog catalog = Create<LobbyConfigCatalog>();
            ObstacleVariantData first = Create<ObstacleVariantData>();
            ObstacleVariantData second = Create<ObstacleVariantData>();
            ObstacleLayoutSettings farm = CreateLayout(first, second);
            ObstacleLayoutSettings junkyard = CreateLayout(second, first);
            SetField(catalog, "_maps", new[] { CreateMap("farm", farm), CreateMap("farm", junkyard) });
            SetField(catalog, "_modes", new[] { CreateMode("Bad-Id"), CreateMode("abcdefghijklmnopq") });

            LogAssert.Expect(LogType.Warning, "[LobbyConfigCatalog] Duplicate map ID 'farm'.");
            LogAssert.Expect(LogType.Warning, "[LobbyConfigCatalog] Map 'farm' must use the same obstacle variants in the same order.");
            LogAssert.Expect(LogType.Warning, "[LobbyConfigCatalog] Mode 0 needs an ID matching [a-z0-9_] (1–16 characters).");
            LogAssert.Expect(LogType.Warning, "[LobbyConfigCatalog] Mode 1 needs an ID matching [a-z0-9_] (1–16 characters).");
            typeof(LobbyConfigCatalog).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(catalog, null);
        }

        private T Create<T>() where T : ScriptableObject
        {
            T instance = ScriptableObject.CreateInstance<T>();
            _objects.Add(instance);
            return instance;
        }

        private MatchMapDefinition CreateMap(string id, ObstacleLayoutSettings settings)
        {
            MatchMapDefinition map = Create<MatchMapDefinition>();
            SetField(map, "_id", id);
            SetField(map, "_obstacles", settings);
            return map;
        }

        private MatchModeDefinition CreateMode(string id)
        {
            MatchModeDefinition mode = Create<MatchModeDefinition>();
            SetField(mode, "_id", id);
            SetField(mode, "_settings", Create<MatchSettings>());
            return mode;
        }

        private ObstacleLayoutSettings CreateLayout(params ObstacleVariantData[] variants)
        {
            ObstacleLayoutSettings settings = Create<ObstacleLayoutSettings>();
            var entries = new ObstacleWeightEntry[variants.Length];
            for (int i = 0; i < variants.Length; i++)
            {
                object entry = new ObstacleWeightEntry();
                SetField(entry, "_variant", variants[i]);
                entries[i] = (ObstacleWeightEntry)entry;
            }

            SetField(settings, "_variants", entries);
            return settings;
        }

        private static void SetField(object instance, string field, object value)
        {
            instance.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
        }
    }
}
