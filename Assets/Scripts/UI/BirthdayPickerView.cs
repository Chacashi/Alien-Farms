using System;
using System.Globalization;
using AlienFarms.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace AlienFarms.UI
{
    [DisallowMultipleComponent]
    public sealed class BirthdayPickerView : MonoBehaviour
    {
        private const int Columns = 7;

        [Header("Field")]
        [SerializeField, Tooltip("Button that opens the calendar.")] private Button _field;
        [SerializeField, Tooltip("Formatted birthday or an em dash.")] private TMP_Text _fieldLabel;
        [Header("Popup")]
        [SerializeField, Tooltip("Calendar root, initially inactive.")] private GameObject _popup;
        [SerializeField, Tooltip("Full-screen button behind the calendar.")] private Button _closeArea;
        [SerializeField, Tooltip("Visible month and year.")] private TMP_Text _monthYearLabel;
        [SerializeField, Tooltip("Moves one month back.")] private Button _prevMonth;
        [SerializeField, Tooltip("Moves one month forward.")] private Button _nextMonth;
        [SerializeField, Tooltip("Moves one year back.")] private Button _prevYear;
        [SerializeField, Tooltip("Moves one year forward.")] private Button _nextYear;
        [SerializeField, Tooltip("Seven labels in display order.")] private TMP_Text[] _weekdayLabels;
        [SerializeField, Tooltip("42 prebuilt cells in row-major order.")] private BirthdayDayCellView[] _cells;

        private Button[] _header;
        private Button _pageEntry;
        private EventSystem _ownerEventSystem;
        private CultureInfo _culture = CultureInfo.InvariantCulture;
        private BirthdayCalendarPage _page;
        private ProfileBirthday _value;
        private bool _hasValue;
        private DateTime _today;
        private int _minYear;

        public event Action<ProfileBirthday> Picked;
        public bool IsOpen => _popup != null && _popup.activeInHierarchy;

        public GameObject PopupSelection
        {
            get
            {
                if (!IsOpen)
                {
                    return null;
                }

                GameObject current = _ownerEventSystem != null ? _ownerEventSystem.currentSelectedGameObject : null;
                return current != null && current.transform.IsChildOf(_popup.transform)
                    && current.TryGetComponent(out Button button) && button != _closeArea && CanFocus(button)
                    ? current : _pageEntry != null ? _pageEntry.gameObject : null;
            }
        }

        public void SetOwnerEventSystem(EventSystem eventSystem) => _ownerEventSystem = eventSystem;

        private void Awake()
        {
            _header = new[] { _prevYear, _prevMonth, _nextMonth, _nextYear };
            _closeArea.navigation = new Navigation { mode = Navigation.Mode.None };
            Close();
        }

        private void OnEnable()
        {
            _field.onClick.AddListener(Open);
            _closeArea.onClick.AddListener(Dismiss);
            _prevMonth.onClick.AddListener(PrevMonth);
            _nextMonth.onClick.AddListener(NextMonth);
            _prevYear.onClick.AddListener(PrevYear);
            _nextYear.onClick.AddListener(NextYear);
            foreach (BirthdayDayCellView cell in _cells)
            {
                cell.Picked += Pick;
            }

            LocalizationSettings.SelectedLocaleChanged += LocaleChanged;
            LocaleChanged(LocalizationSettings.SelectedLocale);
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
            _field.onClick.RemoveListener(Open);
            _closeArea.onClick.RemoveListener(Dismiss);
            _prevMonth.onClick.RemoveListener(PrevMonth);
            _nextMonth.onClick.RemoveListener(NextMonth);
            _prevYear.onClick.RemoveListener(PrevYear);
            _nextYear.onClick.RemoveListener(NextYear);
            foreach (BirthdayDayCellView cell in _cells)
            {
                cell.Picked -= Pick;
            }

            Close();
        }

        public void Render(ProfileBirthday value, bool hasValue, bool editable, DateTime today, int minYear)
        {
            _value = value;
            _hasValue = hasValue && value.IsSet;
            _today = today.Date;
            _minYear = minYear;
            _field.interactable = editable;
            RenderField();
            if (!editable)
            {
                Close();
            }
            else if (IsOpen)
            {
                RebuildPage();
            }
        }

        public void Close()
        {
            if (_popup != null)
            {
                _popup.SetActive(false);
            }
        }

        public bool ConsumeCancel()
        {
            if (!IsOpen)
            {
                return false;
            }

            Dismiss();
            return true;
        }

        private void Open()
        {
            if (IsOpen || !_field.IsInteractable())
            {
                return;
            }

            _page = CreatePage(_hasValue ? _value.Year : _today.Year, _hasValue ? _value.Month : _today.Month);
            _popup.SetActive(true);
            RenderPage();
            Focus(_pageEntry);
        }

        private void Dismiss()
        {
            Close();
            Focus(_field);
        }

        private void Pick(int day)
        {
            if (IsOpen && _page.TryPick(day, out ProfileBirthday birthday))
            {
                Picked?.Invoke(birthday);
                Dismiss();
            }
        }

        private void PrevMonth() => MovePage(_page.StepMonth(-1), _prevMonth);
        private void NextMonth() => MovePage(_page.StepMonth(1), _nextMonth);
        private void PrevYear() => MovePage(_page.StepYear(-1), _prevYear);
        private void NextYear() => MovePage(_page.StepYear(1), _nextYear);

        private void MovePage(BirthdayCalendarPage page, Button pressed)
        {
            _page = page;
            RenderPage();
            Button fallback = FindHeader(0, 1);
            Focus(CanFocus(pressed) ? pressed : fallback != null ? fallback : _pageEntry);
        }

        private void LocaleChanged(Locale locale)
        {
            _culture = locale?.Identifier.CultureInfo ?? CultureInfo.InvariantCulture;
            RenderField();
            if (IsOpen)
            {
                RebuildPage(preferDate: true);
            }
        }

        private void RebuildPage(bool preferDate = false)
        {
            _page = CreatePage(_page.Year, _page.Month);
            RenderPage();
            GameObject target = preferDate && _pageEntry != null ? _pageEntry.gameObject : PopupSelection;
            if (target != null && _ownerEventSystem != null)
            {
                _ownerEventSystem.SetSelectedGameObject(target);
            }
        }

        private BirthdayCalendarPage CreatePage(int year, int month) =>
            new BirthdayCalendarPage(year, month, _today, _minYear, _culture.DateTimeFormat.FirstDayOfWeek);

        private void RenderField()
        {
            _fieldLabel.text = _hasValue
                ? new DateTime(_value.Year, _value.Month, _value.Day).ToString("dd/MM/yyyy", _culture)
                : "\u2014";
        }

        private void RenderPage()
        {
            DateTimeFormatInfo format = _culture.DateTimeFormat;
            string month = format.GetMonthName(_page.Month);
            _monthYearLabel.text = $"{_culture.TextInfo.ToTitleCase(month)} {_page.Year}";
            for (int column = 0; column < Columns; column++)
            {
                DayOfWeek weekday = (DayOfWeek)(((int)format.FirstDayOfWeek + column) % Columns);
                _weekdayLabels[column].text = format.GetShortestDayName(weekday);
            }

            _prevMonth.interactable = _page.CanGoPrevMonth;
            _nextMonth.interactable = _page.CanGoNextMonth;
            _prevYear.interactable = _page.CanGoPrevYear;
            _nextYear.interactable = _page.CanGoNextYear;

            int leading = _page.LeadingBlanks;
            int days = _page.DaysInMonth;
            Button first = null;
            Button selected = null;
            for (int index = 0; index < _cells.Length; index++)
            {
                int day = index - leading + 1;
                bool hasDay = day >= 1 && day <= days;
                bool selectable = hasDay && _page.IsSelectable(day);
                bool isSelected = _hasValue && MatchesPage(_value.Year, _value.Month) && _value.Day == day;
                bool isToday = MatchesPage(_today.Year, _today.Month) && _today.Day == day;
                BirthdayDayCellView cell = _cells[index];
                cell.Render(hasDay ? day : null, selectable, isSelected, isToday);
                if (selectable)
                {
                    first ??= cell.Button;
                    if (isSelected)
                    {
                        selected = cell.Button;
                    }
                }
            }

            _pageEntry = selected != null ? selected : first;
            RenderNavigation(first);
        }

        private bool MatchesPage(int year, int month) => _page.Year == year && _page.Month == month;

        private void RenderNavigation(Button first)
        {
            for (int index = 0; index < _header.Length; index++)
            {
                SetNavigation(_header[index], FindHeader(index - 1, -1), FindHeader(index + 1, 1), null, first);
            }

            for (int index = 0; index < _cells.Length; index++)
            {
                Button button = _cells[index].Button;
                if (!CanFocus(button))
                {
                    SetNavigation(button, null, null, null, null);
                    continue;
                }

                int column = index % Columns;
                int row = index / Columns;
                Button up = FindRowButton(row - 1, column);
                if (up == null)
                {
                    int headerIndex = column * _header.Length / Columns;
                    up = FindHeader(headerIndex, 1);
                    if (up == null)
                    {
                        up = FindHeader(headerIndex - 1, -1);
                    }
                }

                SetNavigation(button, column > 0 ? GetCellButton(index - 1) : null,
                    column < Columns - 1 ? GetCellButton(index + 1) : null, up, FindRowButton(row + 1, column));
            }
        }

        private Button FindHeader(int index, int step)
        {
            for (; index >= 0 && index < _header.Length; index += step)
            {
                if (CanFocus(_header[index]))
                {
                    return _header[index];
                }
            }

            return null;
        }

        private Button FindRowButton(int row, int column)
        {
            int start = row * Columns;
            if (start < 0 || start >= _cells.Length)
            {
                return null;
            }

            for (int distance = 0; distance < Columns; distance++)
            {
                int left = column - distance;
                if (left >= 0 && GetCellButton(start + left) is Button leftButton)
                {
                    return leftButton;
                }

                int right = column + distance;
                if (distance > 0 && right < Columns && GetCellButton(start + right) is Button rightButton)
                {
                    return rightButton;
                }
            }

            return null;
        }

        private Button GetCellButton(int index) => CanFocus(_cells[index].Button) ? _cells[index].Button : null;

        private static void SetNavigation(Button button, Button left, Button right, Button up, Button down)
        {
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = left,
                selectOnRight = right,
                selectOnUp = up,
                selectOnDown = down
            };
        }

        private static bool CanFocus(Button button) => button != null && button.IsActive() && button.IsInteractable();

        private void Focus(Button button)
        {
            if (_ownerEventSystem != null && CanFocus(button))
            {
                _ownerEventSystem.SetSelectedGameObject(button.gameObject);
            }
        }

        private void OnValidate()
        {
            if (_field == null || _fieldLabel == null || _popup == null || _closeArea == null || _monthYearLabel == null
                || _prevMonth == null || _nextMonth == null || _prevYear == null || _nextYear == null
                || _weekdayLabels == null || _weekdayLabels.Length != Columns || Array.Exists(_weekdayLabels, label => label == null)
                || _cells == null || _cells.Length != BirthdayCalendarPage.CellCount || Array.Exists(_cells, cell => cell == null))
            {
                Debug.LogWarning($"[{nameof(BirthdayPickerView)}] Assign the controls, seven weekday labels and 42 day cells.", this);
            }
        }
    }
}
