using System;

namespace AlienFarms.Core
{
    public readonly struct BirthdayCalendarPage
    {
        public const int CellCount = 42;
        private const int MonthsPerYear = 12;
        private const int DaysPerWeek = 7;

        private readonly int _monthIndex;
        private readonly DateTime _today;
        private readonly int _minYear;
        private readonly DayOfWeek _firstDayOfWeek;

        public BirthdayCalendarPage(int year, int month, DateTime today, int minYear, DayOfWeek firstDayOfWeek)
            : this(GetMonthIndex(year, month), today, minYear, firstDayOfWeek)
        {
        }

        private BirthdayCalendarPage(long monthIndex, DateTime today, int minYear, DayOfWeek firstDayOfWeek)
        {
            _today = today.Date;
            _minYear = Math.Clamp(minYear, 1, today.Year);
            _firstDayOfWeek = firstDayOfWeek;
            _monthIndex = (int)Math.Clamp(monthIndex, GetMonthIndex(_minYear, 1), GetMonthIndex(today.Year, today.Month));
        }

        public int Year => _monthIndex / MonthsPerYear + 1;
        public int Month => _monthIndex % MonthsPerYear + 1;
        public int LeadingBlanks =>
            ((int)new DateTime(Year, Month, 1).DayOfWeek - (int)_firstDayOfWeek + DaysPerWeek) % DaysPerWeek;
        public int DaysInMonth => DateTime.DaysInMonth(Year, Month);
        public bool CanGoPrevMonth => _monthIndex > GetMonthIndex(_minYear, 1);
        public bool CanGoNextMonth => _monthIndex < GetMonthIndex(_today.Year, _today.Month);
        public bool CanGoPrevYear => CanGoPrevMonth;
        public bool CanGoNextYear => CanGoNextMonth;

        public bool IsSelectable(int day) => TryPick(day, out _);

        public bool TryPick(int day, out ProfileBirthday birthday) =>
            ProfileBirthday.TryCreate(Year, Month, day, _today, _minYear, out birthday);

        public BirthdayCalendarPage StepMonth(int delta) => Step(delta);
        public BirthdayCalendarPage StepYear(int delta) => Step((long)delta * MonthsPerYear);

        private BirthdayCalendarPage Step(long months) =>
            new BirthdayCalendarPage(_monthIndex + months, _today, _minYear, _firstDayOfWeek);

        private static long GetMonthIndex(int year, int month) => ((long)year - 1) * MonthsPerYear + month - 1;
    }
}
