using System.Collections.Generic;
using System.Reflection;
using AlienFarms.Data;
using AlienFarms.Match;
using NUnit.Framework;
using UnityEngine;

namespace AlienFarms.Tests
{
    public sealed class MapDressingSwitcherTests
    {
        private readonly List<Object> _objects = new List<Object>();
        private MapDressingSwitcher _switcher;
        private MatchMapDefinition _mapA;
        private GameObject _rootA;
        private GameObject _secondRootA;
        private GameObject _rootB;

        [SetUp]
        public void SetUp()
        {
            _mapA = Track(ScriptableObject.CreateInstance<MatchMapDefinition>());
            MatchMapDefinition mapB = Track(ScriptableObject.CreateInstance<MatchMapDefinition>());
            _rootA = Track(new GameObject("Map A root"));
            _secondRootA = Track(new GameObject("Map A second root"));
            _rootB = Track(new GameObject("Map B root"));
            _rootA.SetActive(false);
            _secondRootA.SetActive(false);

            _switcher = Track(new GameObject("Map dressing switcher")).AddComponent<MapDressingSwitcher>();
            SetField(_switcher, "_dressings", new[]
            {
                CreateDressing(_mapA, _rootA, null, _secondRootA),
                CreateDressing(mapB, _rootB)
            });
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _objects.Count - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(_objects[i]);
            }

            _objects.Clear();
        }

        [Test]
        public void Apply_ActivatesSelectedRootsAndDeactivatesOtherRoots()
        {
            _switcher.Apply(_mapA);

            Assert.That(_rootA.activeSelf, Is.True);
            Assert.That(_secondRootA.activeSelf, Is.True);
            Assert.That(_rootB.activeSelf, Is.False);
        }

        [Test]
        public void Apply_NullMapPreservesRootStates()
        {
            _switcher.Apply(null);

            Assert.That(_rootA.activeSelf, Is.False);
            Assert.That(_secondRootA.activeSelf, Is.False);
            Assert.That(_rootB.activeSelf, Is.True);
        }

        private T Track<T>(T instance) where T : Object
        {
            _objects.Add(instance);
            return instance;
        }

        private static MapDressing CreateDressing(MatchMapDefinition map, params GameObject[] roots)
        {
            var dressing = new MapDressing();
            SetField(dressing, "_map", map);
            SetField(dressing, "_roots", roots);
            return dressing;
        }

        private static void SetField(object instance, string field, object value)
        {
            instance.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
        }
    }
}
