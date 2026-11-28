using System;
using System.Globalization;

namespace AlienFarms.Core
{
    public readonly struct ProfileBirthday : IEquatable<ProfileBirthday>
    {
        private const string IsoFormat = "yyyy-MM-dd";

        private ProfileBirthday(DateTime date)
        {
            Year = date.Year;
            Month = date.Month;
            Day = date.Day;
        }

        public int Year { get; }
        public int Month { get; }
        public int Day { get; }
        public bool IsSet => Year != 0;
        public static ProfileBirthday None => default;

        public static bool TryCreate(int year, int month, int day, DateTime today, int minYear, out ProfileBirthday birthday)
        {
            birthday = None;
            if (year < Math.Max(1, minYear) || year > today.Year || month < 1 || month > 12
                || day < 1 || day > DateTime.DaysInMonth(year, month))
            {
                return false;
            }

            DateTime date = new DateTime(year, month, day);
            if (date > today.Date)
            {
                return false;
            }

            birthday = new ProfileBirthday(date);
            return true;
        }

        public string ToIso() => IsSet ? ToDate().ToString(IsoFormat, CultureInfo.InvariantCulture) : string.Empty;

        public static bool TryParseIso(string iso, DateTime today, int minYear, out ProfileBirthday birthday)
        {
            birthday = None;
            return string.IsNullOrEmpty(iso)
                || (DateTime.TryParseExact(iso, IsoFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date)
                    && TryCreate(date.Year, date.Month, date.Day, today, minYear, out birthday));
        }

        public ProfileBirthday StepDay(int delta, DateTime today, int minYear)
        {
            DateTime min = new DateTime(Math.Clamp(minYear, 1, today.Year), 1, 1);
            DateTime date = IsSet ? ToDate() : today.Date;
            date = date < min ? min : date > today.Date ? today.Date : date;
            int days = date.Year == today.Year && date.Month == today.Month
                ? today.Day
                : DateTime.DaysInMonth(date.Year, date.Month);
            int day = ((date.Day - 1 + delta % days + days) % days) + 1;
            return new ProfileBirthday(new DateTime(date.Year, date.Month, day));
        }
        public ProfileBirthday StepMonth(int delta, DateTime today, int minYear) => Step(delta, today, minYear, byMonth: true);
        public ProfileBirthday StepYear(int delta, DateTime today, int minYear) => Step(delta, today, minYear, byMonth: false);

        private ProfileBirthday Step(int delta, DateTime today, int minYear, bool byMonth)
        {
            DateTime min = new DateTime(Math.Clamp(minYear, 1, today.Year), 1, 1);
            DateTime date = IsSet ? ToDate() : today.Date;
            if (byMonth)
            {
                int month = (date.Year - 1) * 12 + date.Month - 1;
                int lastMonth = (today.Year - 1) * 12 + today.Month - 1;
                date = date.AddMonths((int)Math.Clamp((long)month + delta, (min.Year - 1) * 12, lastMonth) - month);
            }
            else
            {
                date = date.AddYears((int)Math.Clamp((long)date.Year + delta, min.Year, today.Year) - date.Year);
            }

            return new ProfileBirthday(date > today.Date ? today.Date : date);
        }

        private DateTime ToDate() => new DateTime(Year, Month, Day);
        public bool Equals(ProfileBirthday other) => Year == other.Year && Month == other.Month && Day == other.Day;
        public override bool Equals(object obj) => obj is ProfileBirthday other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Year, Month, Day);
    }
}
