using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class KickConfirmButton : MonoBehaviour, IDeselectHandler, ICancelHandler
    {
        [Header("Confirmation Control")]
        [SerializeField, Tooltip("Button on this GameObject that arms or confirms the kick.")] private Button _button;
        [SerializeField, Tooltip("Label that displays the kick or confirm prompt.")] private TMP_Text _label;

        private readonly KickConfirmation _confirmation = new KickConfirmation();
        private OnlineTextBinding _text;
        private int _cancelFrame = -1;

        public event Action Confirmed;
        public Button Selectable => _button;

        private void Awake() => _text = new OnlineTextBinding(LocalizationKeys.OnlineRoomKick, _label);

        private void OnEnable()
        {
            _text.Enable();
            _button.onClick.AddListener(Submit);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(Submit);
            Cancel();
            _text.Disable();
        }

        private void Update()
        {
            if (_confirmation.Tick(Time.realtimeSinceStartupAsDouble))
            {
                Refresh();
            }
        }

        private void Submit()
        {
            bool confirmed = _confirmation.Submit(Time.realtimeSinceStartupAsDouble);
            Refresh();
            if (confirmed)
            {
                Confirmed?.Invoke();
            }
        }

        public bool ConsumeMenuCancel()
        {
            if (_cancelFrame != Time.frameCount)
            {
                return Cancel();
            }

            _cancelFrame = -1;
            return true;
        }

        public bool Cancel()
        {
            if (!_confirmation.Reset())
            {
                return false;
            }

            if (_text != null)
            {
                Refresh();
            }

            return true;
        }

        public void OnDeselect(BaseEventData eventData) => Cancel();

        public void OnCancel(BaseEventData eventData)
        {
            if (Cancel())
            {
                // The owner also receives the input action in Update.
                _cancelFrame = Time.frameCount;
                eventData.Use();
            }
        }

        private void Refresh() => _text.SetKey(_confirmation.IsPending
            ? LocalizationKeys.OnlineRoomKickConfirm : LocalizationKeys.OnlineRoomKick);

        private void OnValidate()
        {
            if (_button == null || _label == null || _button.gameObject != gameObject)
            {
                Debug.LogWarning($"[{nameof(KickConfirmButton)}] Assign the Button on this object and its label.", this);
            }
        }
    }
}
