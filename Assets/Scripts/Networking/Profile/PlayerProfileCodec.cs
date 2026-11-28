using System;
using System.Collections.Generic;
using AlienFarms.Core;

namespace AlienFarms.Networking.Profile
{
    public static class PlayerProfileCodec
    {
        public const string Key = "profile";
        public const int CurrentVersion = 1;

        public static void Write(in PlayerProfileRecord record, IDictionary<string, object> fields)
        {
            PlayerProfileData profile = record.Profile;
            fields["v"] = record.Version;
            fields["nickname"] = profile.Nickname ?? string.Empty;
            fields["description"] = profile.Description ?? string.Empty;
            fields["status"] = profile.Status ?? string.Empty;
            fields["birthday"] = profile.Birthday.ToIso();
            fields["avatar"] = profile.AvatarId ?? string.Empty;
            fields["updatedAt"] = record.UpdatedAt;
        }

        public static ProfileReadResult Read(IReadOnlyDictionary<string, object> fields, in ProfileLimits limits,
            DateTime today, Func<string, bool> isKnownAvatar, string defaultAvatar, out PlayerProfileRecord record)
        {
            record = default;
            if (fields == null)
            {
                return ProfileReadResult.Missing;
            }

            if (!TryNumber(fields, "v", CurrentVersion, out long version) || version < 1)
            {
                return ProfileReadResult.Corrupt;
            }

            if (version > CurrentVersion)
            {
                return ProfileReadResult.NewerSchema;
            }

            if (!TryText(fields, "nickname", out string nickname)
                || !TryText(fields, "description", out string description)
                || !TryText(fields, "status", out string status)
                || !TryText(fields, "birthday", out string iso)
                || !TryText(fields, "avatar", out string avatar)
                || !TryNumber(fields, "updatedAt", 0, out long updatedAt))
            {
                return ProfileReadResult.Corrupt;
            }

            nickname = PlayerProfileRules.SanitizeNickname(nickname);
            if (nickname.Length == 0)
            {
                return ProfileReadResult.Missing;
            }

            avatar = AvatarIdRules.Normalize(avatar);
            ProfileBirthday.TryParseIso(iso, today, limits.MinBirthYear, out ProfileBirthday birthday);
            var profile = new PlayerProfileData(nickname,
                PlayerProfileRules.SanitizeText(description, limits.DescriptionMax),
                PlayerProfileRules.SanitizeText(status, limits.StatusMax),
                isKnownAvatar(avatar) ? avatar : defaultAvatar, birthday);
            record = new PlayerProfileRecord((int)version, profile, updatedAt);
            return ProfileReadResult.Ok;
        }

        private static bool TryText(IReadOnlyDictionary<string, object> fields, string key, out string text)
        {
            if (!fields.TryGetValue(key, out object value))
            {
                text = string.Empty;
                return true;
            }

            text = value as string;
            return text != null;
        }

        private static bool TryNumber(IReadOnlyDictionary<string, object> fields, string key, long fallback, out long number)
        {
            if (!fields.TryGetValue(key, out object value))
            {
                number = fallback;
                return true;
            }

            switch (value)
            {
                case int integer:
                    number = integer;
                    return true;
                case long integer:
                    number = integer;
                    return true;
                case double real when real >= long.MinValue && real < 9223372036854775808d && real == Math.Truncate(real):
                    number = (long)real;
                    return true;
                default:
                    number = 0;
                    return false;
            }
        }
    }
}
