using System;
using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class BirthdayCalendarPageTests
    {
        private const int MinYear = 1900;
        private static readonly DateTime Today = new DateTime(2026, 11, 28);

        [TestCase(DayOfWeek.Monday, 6)]
        [TestCase(DayOfWeek.Sunday, 0)]
        public void LeadingBlanks_FollowFirstWeekday(DayOfWeek firstDay, int blanks)
        {
            var page = new BirthdayCalendarPage(2026, 11, Today, MinYear, firstDay);

            Assert.That(page.LeadingBlanks, Is.EqualTo(blanks));
        }

        [Test]
        public void UpperBound_ClampsToCurrentMonthAndDisablesFutureDays()
        {
            BirthdayCalendarPage page = CreatePage(2025, 12).StepYear(1);

            Assert.That(page.Year, Is.EqualTo(2026));
            Assert.That(page.Month, Is.EqualTo(11));
            Assert.That(page.CanGoNextMonth, Is.False);
            Assert.That(page.CanGoNextYear, Is.False);
            Assert.That(page.StepMonth(int.MaxValue).Month, Is.EqualTo(page.Month));
            Assert.That(page.IsSelectable(28), Is.True);
            Assert.That(page.IsSelectable(29), Is.False);
            Assert.That(page.IsSelectable(0), Is.False);
        }

        [Test]
        public void LowerBound_ClampsToJanuaryOfMinimumYear()
        {
            BirthdayCalendarPage page = CreatePage(MinYear, 2).StepYear(int.MinValue);

            Assert.That(page.Year, Is.EqualTo(MinYear));
            Assert.That(page.Month, Is.EqualTo(1));
            Assert.That(page.CanGoPrevMonth, Is.False);
            Assert.That(page.CanGoPrevYear, Is.False);
            Assert.That(page.StepMonth(-1).Year, Is.EqualTo(MinYear));
            Assert.That(page.IsSelectable(1), Is.True);
        }

        [Test]
        public void LeapFebruary_CanPickTheTwentyNinth()
        {
            BirthdayCalendarPage page = CreatePage(2000, 2);

            Assert.That(page.DaysInMonth, Is.EqualTo(29));
            Assert.That(page.TryPick(29, out ProfileBirthday date), Is.True);
            Assert.That(date.ToIso(), Is.EqualTo("2000-02-29"));
            Assert.That(page.IsSelectable(30), Is.False);
        }

        [Test]
        public void StepYear_FromLeapFebruaryStillShowsFebruary()
        {
            BirthdayCalendarPage page = CreatePage(2000, 2).StepYear(1);

            Assert.That(page.Year, Is.EqualTo(2001));
            Assert.That(page.Month, Is.EqualTo(2));
            Assert.That(page.DaysInMonth, Is.EqualTo(28));
            Assert.That(page.IsSelectable(29), Is.False);
        }

        private static BirthdayCalendarPage CreatePage(int year, int month) =>
            new BirthdayCalendarPage(year, month, Today, MinYear, DayOfWeek.Monday);
    }
}
