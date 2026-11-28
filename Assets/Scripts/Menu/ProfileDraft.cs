using System;
using AlienFarms.Core;

namespace AlienFarms.Menu
{
    public sealed class ProfileDraft
    {
        private ProfileBirthday _birthday;

        public ProfileDraft(in PlayerProfileData profile, string suggestedNickname, string defaultAvatarId)
        {
            Nickname = string.IsNullOrEmpty(profile.Nickname) ? suggestedNickname : profile.Nickname;
            Description = profile.Description;
            Status = profile.Status;
            AvatarId = string.IsNullOrEmpty(profile.AvatarId) ? defaultAvatarId : profile.AvatarId;
            _birthday = profile.Birthday;
            HasBirthday = _birthday.IsSet;
        }

        public string Nickname { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string AvatarId { get; set; }
        public bool HasBirthday { get; set; }

        public ProfileBirthday GetBirthday(DateTime today, int minYear) =>
            _birthday.IsSet ? _birthday : ProfileBirthday.None.StepDay(0, today, minYear);

        public void StepDay(int delta, DateTime today, int minYear) => _birthday = _birthday.StepDay(delta, today, minYear);
        public void StepMonth(int delta, DateTime today, int minYear) => _birthday = _birthday.StepMonth(delta, today, minYear);
        public void StepYear(int delta, DateTime today, int minYear) => _birthday = _birthday.StepYear(delta, today, minYear);

        public PlayerProfileData ToData(DateTime today, int minYear) =>
            new PlayerProfileData(Nickname, Description, Status, AvatarId,
                HasBirthday ? GetBirthday(today, minYear) : ProfileBirthday.None);
    }
}
