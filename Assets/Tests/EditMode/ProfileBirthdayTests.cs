using System;
using AlienFarms.Core;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class ProfileBirthdayTests
    {
        private static readonly DateTime Today = new DateTime(2026, 11, 28);

        [TestCase("2000-02-29", true)]
        [TestCase("1900-02-29", false)]
        [TestCase("1899-12-31", false)]
        [TestCase("2026-11-29", false)]
        [TestCase("", true)]
        public void ParsesOnlyValidIsoDates(string iso, bool expected)
        {
            Assert.That(ProfileBirthday.TryParseIso(iso, Today, 1900, out ProfileBirthday date), Is.EqualTo(expected));
            Assert.That(date.ToIso(), Is.EqualTo(expected ? iso : ""));
        }

        [Test]
        public void StepDayWrapsWithinTheSelectableDaysOfTheCurrentMonth()
        {
            Assert.That(ProfileBirthday.TryCreate(2026, 11, 1, Today, 1900, out ProfileBirthday first), Is.True);
            Assert.That(first.StepDay(-1, Today, 1900).ToIso(), Is.EqualTo("2026-11-28"));
            Assert.That(ProfileBirthday.None.StepDay(1, Today, 1900).ToIso(), Is.EqualTo("2026-11-01"));
        }

        [Test]
        public void StepsClampMonthYearAndBounds()
        {
            ProfileBirthday.TryParseIso("2000-02-29", Today, 1900, out ProfileBirthday leap);
            ProfileBirthday.TryParseIso("2000-01-31", Today, 1900, out ProfileBirthday january);
            Assert.That(leap.StepYear(1, Today, 1900).ToIso(), Is.EqualTo("2001-02-28"));
            Assert.That(january.StepMonth(1, Today, 1900).ToIso(), Is.EqualTo("2000-02-29"));
            Assert.That(january.StepDay(1, Today, 1900).ToIso(), Is.EqualTo("2000-01-01"));
            Assert.That(leap.StepDay(1, Today, 1900).ToIso(), Is.EqualTo("2000-02-01"));
            Assert.That(leap.StepDay(-29, Today, 1900).ToIso(), Is.EqualTo("2000-02-29"));
            Assert.That(leap.StepMonth(int.MinValue, Today, 1900).Year, Is.EqualTo(1900));
        }
    }
}
