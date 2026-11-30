using TMPro;
using UnityEngine.EventSystems;

namespace AlienFarms.UI
{
    public sealed class ChatInputField : TMP_InputField
    {
        public override void OnSubmit(BaseEventData eventData)
        {
            if (!IsActive() || !IsInteractable())
            {
                return;
            }

            // UI Submit (including Space) only enters editing. TMP handles Enter as text submission.
            if (!isFocused)
            {
                ActivateInputField();
            }

            eventData?.Use();
        }

        public override void OnCancel(BaseEventData eventData)
        {
            // TMP can schedule activation on Cancel if the menu already ended the edit this frame.
            if (isFocused)
            {
                DeactivateInputField(clearSelection: true);
                eventData?.Use();
            }
        }
    }
}
