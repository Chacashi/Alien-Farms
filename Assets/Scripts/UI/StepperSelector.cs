using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class StepperSelector : MonoBehaviour, IMoveHandler
    {
        [SerializeField] private Selectable _selectable;
        [SerializeField] private TMP_Text _valueLabel;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;

        public event Action<int> Stepped;

        public Selectable Selectable => _selectable;

        public void RenderText(string text) => _valueLabel.SetText(text ?? string.Empty);

        public void SetInteractable(bool interactable)
        {
            _selectable.interactable = interactable;
            _previous.interactable = interactable;
            _next.interactable = interactable;
        }

        private void OnEnable()
        {
            _previous.onClick.AddListener(Previous);
            _next.onClick.AddListener(Next);
        }

        private void OnDisable()
        {
            _previous.onClick.RemoveListener(Previous);
            _next.onClick.RemoveListener(Next);
        }

        public void Render(int? value, bool interactable)
        {
            if (value.HasValue)
            {
                _valueLabel.SetText("{0}", value.Value);
            }
            else
            {
                _valueLabel.SetText("—");
            }

            SetInteractable(interactable);
        }

        public void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left)
            {
                Previous();
                eventData.Use();
            }
            else if (eventData.moveDir == MoveDirection.Right)
            {
                Next();
                eventData.Use();
            }
        }

        private void Previous() => Step(-1);
        private void Next() => Step(1);

        private void Step(int direction)
        {
            if (_selectable.IsInteractable())
            {
                Stepped?.Invoke(direction);
            }
        }

        private void OnValidate()
        {
            if (_selectable == null || _valueLabel == null || _previous == null || _next == null)
            {
                Debug.LogWarning($"[{nameof(StepperSelector)}] Missing row, value label or arrow buttons.", this);
            }
        }
    }
}
