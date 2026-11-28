using System;
using System.Text;

namespace AlienFarms.Core
{
    public static class PlayerProfileRules
    {
        public static string Validate(in PlayerProfileData data, in ProfileLimits limits, DateTime today, Func<string, bool> isKnownAvatar)
        {
            string clean = SanitizeNickname(data.Nickname);
            if (clean.Length == 0 && !string.IsNullOrWhiteSpace(data.Nickname))
            {
                return ProfileErrorKeys.NicknameInvalid;
            }

            if (clean.Length < limits.MinNickname)
            {
                return ProfileErrorKeys.NicknameShort;
            }

            ProfileBirthday birthday = data.Birthday;
            if (birthday.IsSet)
            {
                if (!ProfileBirthday.TryCreate(birthday.Year, birthday.Month, birthday.Day, DateTime.MaxValue,
                    limits.MinBirthYear, out _))
                {
                    return ProfileErrorKeys.BirthdayInvalid;
                }

                if (new DateTime(birthday.Year, birthday.Month, birthday.Day) > today.Date)
                {
                    return ProfileErrorKeys.BirthdayFuture;
                }
            }

            string avatar = AvatarIdRules.Normalize(data.AvatarId);
            return isKnownAvatar(avatar) ? null : ProfileErrorKeys.AvatarUnknown;
        }

        public static string SanitizeNickname(string name) => DisplayNameSanitizer.FitToPayload(
            DisplayNameSanitizer.Fit(DisplayNameSanitizer.Sanitize(name), DisplayNameSanitizer.MaxTypedLength, false));

        public static string SanitizeText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text) || maxLength <= 0)
            {
                return string.Empty;
            }

            var clean = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c == '\r' || c == '\n' || c == '\u2028' || c == '\u2029')
                {
                    if (clean.Length > 0 && clean[clean.Length - 1] != ' ')
                    {
                        clean.Append(' ');
                    }
                }
                else if (DisplayNameSanitizer.IsAllowedChar(c))
                {
                    clean.Append(c);
                }
            }

            string result = clean.ToString().Trim();
            int length = Math.Min(result.Length, maxLength);
            if (length < result.Length && char.IsHighSurrogate(result[length - 1]))
            {
                length--;
            }

            return result.Substring(0, length).TrimEnd();
        }
    }
}
