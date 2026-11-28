using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class AvatarOptionView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _image;
        [SerializeField] private GameObject _selected;

        private string _id;

        public event Action<string> Chosen;
        internal Button Button => _button;

        private void OnEnable() => _button.onClick.AddListener(Choose);
        private void OnDisable() => _button.onClick.RemoveListener(Choose);

        public void Render(string id, Sprite sprite, bool selected, bool interactable)
        {
            _id = id;
            _image.sprite = sprite;
            _selected.SetActive(selected);
            _button.interactable = interactable;
            gameObject.SetActive(id != null);
        }

        private void Choose() => Chosen?.Invoke(_id);

        private void OnValidate()
        {
            if (_button == null || _image == null || _selected == null)
            {
                Debug.LogWarning($"[{nameof(AvatarOptionView)}] Missing button, image or selection indicator.", this);
            }
        }
    }
}
