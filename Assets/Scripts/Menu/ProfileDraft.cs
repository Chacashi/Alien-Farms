using AlienFarms.Core;

namespace AlienFarms.Menu
{
    public sealed class ProfileDraft
    {
        public ProfileDraft(in PlayerProfileData profile, string suggestedNickname, string defaultAvatarId)
        {
            Nickname = string.IsNullOrEmpty(profile.Nickname) ? suggestedNickname : profile.Nickname;
            Description = profile.Description;
            Status = profile.Status;
            AvatarId = string.IsNullOrEmpty(profile.AvatarId) ? defaultAvatarId : profile.AvatarId;
            SetBirthday(profile.Birthday);
        }

        public string Nickname { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string AvatarId { get; set; }
        public bool HasBirthday { get; set; }

        public ProfileBirthday Birthday { get; private set; }

        public void SetBirthday(ProfileBirthday birthday)
        {
            Birthday = birthday;
            HasBirthday = birthday.IsSet;
        }

        public PlayerProfileData ToData() =>
            new PlayerProfileData(Nickname, Description, Status, AvatarId,
                HasBirthday ? Birthday : ProfileBirthday.None);
    }
}
