using System;
using AlienFarms.Core;
using AlienFarms.Menu;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class ProfileDraftTests
    {
        private const int MinYear = 1900;
        private static readonly DateTime Today = new DateTime(2026, 11, 28);

        [Test]
        public void EmptyProfile_UsesSuggestionsAndLeavesBirthdayUnset()
        {
            var draft = new ProfileDraft(default, "Alien1234", "alien");

            Assert.That(draft.ToData(Today, MinYear),
                Is.EqualTo(new PlayerProfileData("Alien1234", null, null, "alien", ProfileBirthday.None)));
            Assert.That(draft.GetBirthday(Today, MinYear).ToIso(), Is.EqualTo("2026-11-28"));
        }

        [Test]
        public void ExistingProfile_RoundTripsAndEditsRemainInDraft()
        {
            Assert.That(ProfileBirthday.TryCreate(2000, 2, 29, Today, MinYear, out ProfileBirthday birthday), Is.True);
            var original = new PlayerProfileData("Zorg", "Description", "Status", "cow", birthday);
            var draft = new ProfileDraft(original, "Alien1234", "alien");

            Assert.That(draft.ToData(Today, MinYear), Is.EqualTo(original));
            draft.Nickname = "New Zorg";
            draft.Description = "New description";
            draft.Status = "New status";
            draft.AvatarId = "sheep";
            draft.StepYear(1, Today, MinYear);

            Assert.That(draft.ToData(Today, MinYear), Is.EqualTo(
                new PlayerProfileData("New Zorg", "New description", "New status", "sheep", draft.GetBirthday(Today, MinYear))));
            Assert.That(draft.ToData(Today, MinYear).Birthday.ToIso(), Is.EqualTo("2001-02-28"));
            Assert.That(original.Birthday.ToIso(), Is.EqualTo("2000-02-29"));
        }

        [Test]
        public void NoBirthday_ExcludesDateFromSaveAndRestoresItWhenReenabled()
        {
            var draft = new ProfileDraft(default, "Zorg", "alien") { HasBirthday = true };
            draft.StepMonth(-1, Today, MinYear);
            draft.StepDay(-1, Today, MinYear);
            draft.HasBirthday = false;

            Assert.That(draft.ToData(Today, MinYear).Birthday.IsSet, Is.False);
            draft.HasBirthday = true;
            Assert.That(draft.ToData(Today, MinYear).Birthday.ToIso(), Is.EqualTo("2026-10-27"));
        }

        [Test]
        public void SteppingAnUnsetDate_DoesNotGoPastToday()
        {
            var draft = new ProfileDraft(default, "Zorg", "alien") { HasBirthday = true };
            draft.StepDay(1, Today, MinYear);
            draft.StepMonth(1, Today, MinYear);
            draft.StepYear(1, Today, MinYear);

            Assert.That(draft.ToData(Today, MinYear).Birthday.ToIso(), Is.EqualTo("2026-11-01"));
        }
    }
}
