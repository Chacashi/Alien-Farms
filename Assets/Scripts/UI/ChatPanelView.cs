using System;
using AlienFarms.Core;
using AlienFarms.Data;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class ChatPanelView : MonoBehaviour
    {
        private const float RejectDuration = 3f;

        [Header("Data")]
        [SerializeField] private LobbyChatChannel _channel;
        [SerializeField] private ChatSettings _settings;
        [SerializeField] private LobbyConfigCatalog _catalog;
        [SerializeField] private ChatTextCatalog _texts;

        [Header("History")]
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private ChatLineRowView[] _rows = new ChatLineRowView[LobbyChatChannel.MaxLines];

        [Header("Composer")]
        [SerializeField] private ChatInputField _input;
        [SerializeField] private LocalizedText _inputPlaceholder;
        [SerializeField] private Button _send;
        [SerializeField] private Button[] _phrases = new Button[4];
        [SerializeField] private TMP_Text _reject;

        private UnityAction[] _phraseHandlers;
        private int _endEditFrame = -2;
        private int _resumeEditFrame = -2;
        private int _shownCount = -1;
        private uint _lastSequence;
        private bool _available;
        private string _rejectKey;
        private float _rejectUntil;

        public event Action NavigationChanged;

        public bool IsEditing => isActiveAndEnabled && _input != null
            && (_input.isFocused || Time.frameCount == _resumeEditFrame);
        public Selectable Input => _input;
        public Selectable Send => _send;
        public Selectable Phrase(int index) => (uint)index < (uint)PhraseCount ? _phrases[index] : null;
        private int PhraseCount => _phrases?.Length ?? 0;

        private void Awake()
        {
            if (_input != null)
            {
                _input.richText = false;
                if (_input.textComponent != null)
                {
                    _input.textComponent.richText = false;
                    _input.textComponent.parseCtrlCharacters = false;
                }

                _input.shouldActivateOnSelect = false;
                _input.restoreOriginalTextOnEscape = false;
                _input.lineType = TMP_InputField.LineType.SingleLine;
                _input.characterLimit = ChatTextRules.MaxChars;
            }

            _phraseHandlers = new UnityAction[PhraseCount];
            for (int i = 0; i < _phraseHandlers.Length; i++)
            {
                int phraseId = i;
                _phraseHandlers[i] = () => _channel?.RequestPhrase(phraseId);
            }
        }

        private void OnEnable()
        {
            if (_channel != null) _channel.Changed += RefreshChannel;
            if (_texts != null) _texts.Changed += RefreshTexts;
            if (_input != null)
            {
                _input.onSubmit.AddListener(Submit);
                _input.onEndEdit.AddListener(EndEdit);
            }

            if (_send != null) _send.onClick.AddListener(SendDraft);
            BindPhrases(true);
            RefreshChannel();
        }

        private void OnDisable()
        {
            if (_channel != null) _channel.Changed -= RefreshChannel;
            if (_texts != null) _texts.Changed -= RefreshTexts;
            if (_input != null)
            {
                _input.onSubmit.RemoveListener(Submit);
                _input.onEndEdit.RemoveListener(EndEdit);
            }

            if (_send != null) _send.onClick.RemoveListener(SendDraft);
            BindPhrases(false);
            ClearDraft();
            _shownCount = -1;
            _rejectKey = null;
            _rejectUntil = 0;
        }

        private void Update()
        {
            if (_rejectUntil > 0 && Time.unscaledTime >= _rejectUntil)
            {
                _rejectUntil = 0;
                RefreshReject();
            }
        }

        public bool ConsumeTextCancel()
        {
            if (!isActiveAndEnabled)
            {
                return false;
            }

            if (_input != null && _input.isFocused)
            {
                _input.DeactivateInputField(clearSelection: true);
                _endEditFrame = Time.frameCount;
                return true;
            }

            return Time.frameCount - _endEditFrame <= 1;
        }

        public void ClearDraft()
        {
            if (_input != null)
            {
                _input.DeactivateInputField();
                _input.SetTextWithoutNotify(string.Empty);
            }

            _endEditFrame = -2;
            _resumeEditFrame = -2;
        }

        private void EndEdit(string _) => _endEditFrame = Time.frameCount;

        private void Submit(string text)
        {
            if (_input.isFocused)
            {
                TrySend(text);
            }
        }

        private void SendDraft()
        {
            if (_input != null)
            {
                TrySend(_input.text);
            }
        }

        private void TrySend(string text)
        {
            if (_channel == null || !_channel.IsAvailable || !_channel.RequestSend(text))
            {
                return;
            }

            _input.SetTextWithoutNotify(string.Empty);
            if (_channel.IsAvailable && isActiveAndEnabled)
            {
                // TMP completes deactivation after onSubmit, then handles activation in LateUpdate.
                _resumeEditFrame = Time.frameCount;
                _input.ActivateInputField();
            }
        }

        private void BindPhrases(bool bind)
        {
            for (int i = 0; i < PhraseCount; i++)
            {
                Button button = _phrases[i];
                if (button == null)
                {
                    continue;
                }

                if (bind) button.onClick.AddListener(_phraseHandlers[i]);
                else button.onClick.RemoveListener(_phraseHandlers[i]);
            }
        }

        private void RefreshChannel()
        {
            bool available = _channel != null && _channel.IsAvailable;
            if (_available != available || _shownCount < 0)
            {
                _available = available;
                if (!available) ClearDraft();
                if (_input != null) _input.interactable = available;
                if (_send != null) _send.interactable = available;
                for (int i = 0; i < PhraseCount; i++)
                {
                    if (_phrases[i] != null)
                    {
                        _phrases[i].interactable = available && _settings != null && i < _settings.PhraseCount;
                    }
                }

                NavigationChanged?.Invoke();
            }

            string rejectKey = _channel != null ? _channel.LastRejectKey : null;
            if (_rejectKey != rejectKey)
            {
                _rejectKey = rejectKey;
                _rejectUntil = rejectKey != null ? Time.unscaledTime + RejectDuration : 0;
            }

            int count = _channel != null ? _channel.Count : 0;
            uint lastSequence = count > 0 ? _channel.GetLine(count - 1).Sequence : 0;
            if (_shownCount != count || _lastSequence != lastSequence)
            {
                _shownCount = count;
                _lastSequence = lastSequence;
                RenderRows();
                if (count > 0 && _scroll != null)
                {
                    Canvas.ForceUpdateCanvases();
                    _scroll.verticalNormalizedPosition = 0;
                }
            }

            RefreshReject();
        }

        private void RefreshTexts()
        {
            RenderRows();
            RefreshReject();
        }

        private void RefreshReject()
        {
            if (_reject == null)
            {
                return;
            }

            string text = _rejectUntil > 0 && _texts != null ? _texts.Get(_rejectKey) : null;
            if (text != null) _reject.SetText(text);
            _reject.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        private void RenderRows()
        {
            int rowCount = _rows?.Length ?? 0;
            for (int i = 0; i < rowCount; i++)
            {
                ChatLineRowView row = _rows[i];
                if (row == null)
                {
                    continue;
                }

                bool visible = i < _shownCount;
                row.gameObject.SetActive(visible);
                if (visible)
                {
                    ChatLine line = _channel.GetLine(i);
                    Color color = _settings == null ? Color.white
                        : line.IsSystem ? _settings.SystemColor : _settings.GetSeatColor(line.Seat);
                    row.Render(in line, GetBody(in line), color);
                }
            }
        }

        private string GetBody(in ChatLine line)
        {
            if (line.Kind == ChatLineKind.Text)
            {
                return line.Text;
            }

            if (line.Kind == ChatLineKind.Phrase)
            {
                return _settings != null && (uint)line.Arg < (uint)_settings.PhraseCount
                    ? _texts?.Get(_settings.GetPhraseKey(line.Arg)) : string.Empty;
            }

            string key = line.Kind switch
            {
                ChatLineKind.Joined => LocalizationKeys.ChatSystemJoined,
                ChatLineKind.Left => LocalizationKeys.ChatSystemLeft,
                ChatLineKind.Ready => LocalizationKeys.ChatSystemReady,
                ChatLineKind.MapChanged => LocalizationKeys.ChatSystemMapChanged,
                ChatLineKind.ModeChanged => LocalizationKeys.ChatSystemModeChanged,
                ChatLineKind.Kicked => LocalizationKeys.ChatSystemKicked,
                _ => null
            };

            string format = _texts?.Get(key);
            if (format == null)
            {
                return string.Empty;
            }

            string argument = line.Kind switch
            {
                ChatLineKind.MapChanged => _texts.Get(_catalog?.GetMap(line.Arg)?.NameKey),
                ChatLineKind.ModeChanged => _texts.Get(_catalog?.GetMode(line.Arg)?.NameKey),
                _ => line.SenderName
            };
            if (argument == null)
            {
                return string.Empty;
            }

            try
            {
                return string.Format(format, argument);
            }
            catch (FormatException)
            {
                return format;
            }
        }

        private void OnValidate()
        {
            if (_channel == null || _settings == null || _catalog == null || _texts == null || _scroll == null
                || _input == null || _inputPlaceholder == null || _send == null || _reject == null
                || _rows == null || _rows.Length != LobbyChatChannel.MaxLines || Array.Exists(_rows, row => row == null)
                || _phrases == null || _phrases.Length != 4 || Array.Exists(_phrases, button => button == null))
            {
                Debug.LogWarning($"[{nameof(ChatPanelView)}] Assign data, composer, scroll, 20 rows and four phrase buttons.", this);
            }
        }
    }
}
