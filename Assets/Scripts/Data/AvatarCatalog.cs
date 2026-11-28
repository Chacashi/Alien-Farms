using System;
using System.Collections.Generic;
using AlienFarms.Core;
using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "AvatarCatalog", menuName = "Alien Farms/Profile/Avatar Catalog")]
    public sealed class AvatarCatalog : ScriptableObject
    {
        [SerializeField] private AvatarEntry[] _entries = Array.Empty<AvatarEntry>();
        [SerializeField] private string _defaultId = "alien";

        public int Count => _entries.Length;
        public string DefaultId => _defaultId;
        public string GetId(int index) => _entries[index].Id;
        public Sprite GetSprite(int index) => _entries[index].Sprite;
        public bool Contains(string id) => IndexOf(id) >= 0;

        public int IndexOf(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < Count; i++)
                {
                    if (GetId(i) == id)
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        public Sprite GetSpriteOrDefault(string id)
        {
            int index = IndexOf(id);
            if (index < 0)
            {
                index = IndexOf(DefaultId);
            }

            return index < 0 ? null : GetSprite(index);
        }

        private void OnValidate()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Count; i++)
            {
                string id = GetId(i);
                if (string.IsNullOrEmpty(id) || AvatarIdRules.Normalize(id) != id || !ids.Add(id) || GetSprite(i) == null)
                {
                    Debug.LogWarning($"[{nameof(AvatarCatalog)}] Invalid avatar entry at index {i}.", this);
                }
            }

            if (!Contains(DefaultId))
            {
                Debug.LogWarning($"[{nameof(AvatarCatalog)}] The default avatar is missing.", this);
            }
        }

        [Serializable]
        private struct AvatarEntry
        {
            [SerializeField] private string _id;
            [SerializeField] private Sprite _sprite;

            public string Id => _id;
            public Sprite Sprite => _sprite;
        }
    }
}
