using UnityEngine;

namespace AlienFarms.UI
{
    /// <summary>
    /// Switches the online panel between two Inspector-set layouts: full size and centered when no side panel
    /// (friends, chat) is visible, smaller and shifted left when one is, so the side panels never cover it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class OnlinePanelLayout : MonoBehaviour
    {
        [Header("References")]
        [SerializeField, Tooltip("Side panels shown next to the online panel (friends, chat).")]
        private GameObject[] _sidePanels;

        [Header("Centered (no side panel)")]
        [SerializeField] private Vector2 _centeredPosition = Vector2.zero;
        [SerializeField, Min(0.1f)] private float _centeredScale = 1f;

        [Header("With side panels")]
        [SerializeField] private Vector2 _sidePosition = new Vector2(-185f, 0f);
        [SerializeField, Min(0.1f), Tooltip("Side panels are children: their scale must be the inverse of this.")]
        private float _sideScale = 0.86f;

        private RectTransform _rect;
        private bool _hasLayout;
        private bool _withSidePanels;

        private void Awake() => _rect = (RectTransform)transform;

        private void OnEnable() => _hasLayout = false;

        private void LateUpdate()
        {
            bool withSidePanels = AnySidePanelVisible();
            if (_hasLayout && withSidePanels == _withSidePanels)
            {
                return;
            }

            _hasLayout = true;
            _withSidePanels = withSidePanels;
            float scale = withSidePanels ? _sideScale : _centeredScale;
            _rect.localScale = new Vector3(scale, scale, 1f);
            _rect.anchoredPosition = withSidePanels ? _sidePosition : _centeredPosition;
        }

        private bool AnySidePanelVisible()
        {
            for (int i = 0; i < _sidePanels.Length; i++)
            {
                if (_sidePanels[i] != null && _sidePanels[i].activeInHierarchy)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnValidate()
        {
            if (_sidePanels == null || _sidePanels.Length == 0)
            {
                Debug.LogWarning($"[{nameof(OnlinePanelLayout)}] Assign the side panels on '{name}'.", this);
            }
        }
    }
}
