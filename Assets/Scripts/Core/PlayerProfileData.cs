using System;

namespace AlienFarms.Core
{
    public readonly struct PlayerProfileData : IEquatable<PlayerProfileData>
    {
        public PlayerProfileData(string nickname, string description, string status, string avatarId, ProfileBirthday birthday)
        {
            Nickname = nickname ?? string.Empty;
            Description = description ?? string.Empty;
            Status = status ?? string.Empty;
            AvatarId = avatarId ?? string.Empty;
            Birthday = birthday;
        }

        public string Nickname { get; }
        public string Description { get; }
        public string Status { get; }
        public string AvatarId { get; }
        public ProfileBirthday Birthday { get; }

        public PlayerProfileData WithNickname(string value) => new PlayerProfileData(value, Description, Status, AvatarId, Birthday);
        public PlayerProfileData WithDescription(string value) => new PlayerProfileData(Nickname, value, Status, AvatarId, Birthday);
        public PlayerProfileData WithStatus(string value) => new PlayerProfileData(Nickname, Description, value, AvatarId, Birthday);
        public PlayerProfileData WithAvatarId(string value) => new PlayerProfileData(Nickname, Description, Status, value, Birthday);
        public PlayerProfileData WithBirthday(ProfileBirthday value) => new PlayerProfileData(Nickname, Description, Status, AvatarId, value);

        public bool Equals(PlayerProfileData other) => Nickname == other.Nickname && Description == other.Description
            && Status == other.Status && AvatarId == other.AvatarId && Birthday.Equals(other.Birthday);
        public override bool Equals(object obj) => obj is PlayerProfileData other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Nickname, Description, Status, AvatarId, Birthday);
    }
}
