using System;
using AlienFarms.Data;
using UnityEngine;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class AvatarGridView : MonoBehaviour
    {
        [SerializeField, Tooltip("Prebuilt cells in catalog order. Extra cells are hidden.")]
        private AvatarOptionView[] _options = Array.Empty<AvatarOptionView>();

        private Navigation[] _originalNavigation;
        private int[] _visible;
        private int _visibleCount;
        private int _columns;

        public event Action<string> Chosen;
        internal Selectable LastVisible => _visibleCount > 0 ? VisibleButton(_visibleCount - 1) : null;
        internal Selectable FirstVisible => _visibleCount > 0 ? VisibleButton(0) : null;

        private void Awake()
        {
            _columns = TryGetComponent(out GridLayoutGroup layout) ? Mathf.Max(1, layout.constraintCount) : 4;
            _originalNavigation = new Navigation[_options.Length];
            _visible = new int[_options.Length];
            for (int i = 0; i < _options.Length; i++)
            {
                _originalNavigation[i] = _options[i].Button.navigation;
            }
        }

        private void OnEnable()
        {
            foreach (AvatarOptionView option in _options)
            {
                option.Chosen += Choose;
            }
        }

        private void OnDisable()
        {
            foreach (AvatarOptionView option in _options)
            {
                option.Chosen -= Choose;
            }
        }

        public void Render(AvatarCatalog catalog, string selectedId, bool interactable, Selectable below)
        {
            _visibleCount = 0;
            int count = catalog != null ? catalog.Count : 0;
            for (int i = 0; i < _options.Length; i++)
            {
                string id = i < count ? catalog.GetId(i) : null;
                _options[i].Render(id, i < count ? catalog.GetSprite(i) : null, id != null && id == selectedId, interactable);
                if (_options[i].gameObject.activeSelf)
                {
                    _visible[_visibleCount++] = i;
                }
            }

            for (int i = 0; i < _visibleCount; i++)
            {
                int column = i % _columns;
                int rowStart = i - column;
                int nextRow = rowStart + _columns;
                Navigation navigation = _originalNavigation[_visible[i]];
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnLeft = column > 0 ? VisibleButton(i - 1) : null;
                navigation.selectOnRight = i + 1 < nextRow && i + 1 < _visibleCount ? VisibleButton(i + 1) : null;
                navigation.selectOnDown = nextRow < _visibleCount
                    ? VisibleButton(Mathf.Min(i + _columns, _visibleCount - 1))
                    : below;
                if (rowStart > 0)
                {
                    navigation.selectOnUp = VisibleButton(i - _columns);
                }

                VisibleButton(i).navigation = navigation;
            }
        }

        internal Selectable FirstInLastRow()
        {
            if (_visibleCount == 0)
            {
                return null;
            }

            int rowStart = (_visibleCount - 1) / _columns * _columns;
            return VisibleButton(rowStart);
        }

        private Button VisibleButton(int index) => _options[_visible[index]].Button;

        private void Choose(string id) => Chosen?.Invoke(id);

        private void OnValidate()
        {
            if (_options.Length == 0 || Array.Exists(_options, option => option == null))
            {
                Debug.LogWarning($"[{nameof(AvatarGridView)}] Assign the prebuilt avatar cells.", this);
            }
        }
    }
}
