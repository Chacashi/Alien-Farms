using System;
using System.Reflection;
using AlienFarms.Data;
using UnityEngine;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class AvatarCatalogTests
    {
        [Test]
        public void UnknownIdFallsBackToDefaultSprite()
        {
            var catalog = ScriptableObject.CreateInstance<AvatarCatalog>();
            var texture = new Texture2D(2, 2);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            try
            {
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                FieldInfo entries = typeof(AvatarCatalog).GetField("_entries", fields);
                Type entryType = entries.FieldType.GetElementType();
                object entry = Activator.CreateInstance(entryType);
                entryType.GetField("_id", fields).SetValue(entry, "alien");
                entryType.GetField("_sprite", fields).SetValue(entry, sprite);
                Array values = Array.CreateInstance(entryType, 1);
                values.SetValue(entry, 0);
                entries.SetValue(catalog, values);

                Assert.That(catalog.Count, Is.EqualTo(1));
                Assert.That(catalog.GetId(0), Is.EqualTo("alien"));
                Assert.That(catalog.Contains("alien"), Is.True);
                Assert.That(catalog.IndexOf("unknown"), Is.EqualTo(-1));
                Assert.That(catalog.GetSpriteOrDefault("unknown"), Is.SameAs(sprite));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
                UnityEngine.Object.DestroyImmediate(sprite);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
