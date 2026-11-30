using System;
using AlienFarms.Core;
using TMPro;
using UnityEngine;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class ChatLineRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _time;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _body;

        private void Awake()
        {
            if (_time != null) _time.richText = false;
            if (_name != null) _name.richText = false;
            if (_body != null) _body.richText = false;
        }

        public void Render(in ChatLine line, string body, Color nameColor)
        {
            DateTimeOffset localTime = DateTimeOffset.FromUnixTimeSeconds(line.UnixSeconds).ToLocalTime();
            ChatTimeRules.ToLocalHourMinute(line.UnixSeconds, localTime.Offset, out int hour, out int minute);
            _time.SetText("{0:00}:{1:00}", hour, minute);
            _name.SetText(line.IsSystem ? string.Empty : line.SenderName);
            _name.color = nameColor;
            _body.SetText(body);
            _body.color = line.IsSystem ? nameColor : Color.white;
        }

        private void OnValidate()
        {
            if (_time == null || _name == null || _body == null)
            {
                Debug.LogWarning($"[{nameof(ChatLineRowView)}] Assign time, name and body labels.", this);
            }
        }
    }
}
