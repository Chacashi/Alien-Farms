using System;

namespace AlienFarms.Core
{
    public static class ProfileNameSuggestion
    {
        public static string Suggest(string legacyName, string ugsName, string playerId, string prefix, in ProfileLimits limits)
        {
            string legacy = PlayerProfileRules.SanitizeNickname(legacyName);
            if (legacy.Length >= limits.MinNickname)
            {
                return legacy;
            }

            ugsName = ugsName ?? string.Empty;
            int separator = ugsName.IndexOf('#');
            string baseName = DisplayNameSanitizer.Sanitize(separator < 0 ? ugsName : ugsName.Substring(0, separator));
            if (baseName.Length >= limits.MinNickname && baseName.Length <= DisplayNameSanitizer.MaxTypedLength
                && DisplayNameSanitizer.FitToPayload(baseName) == baseName)
            {
                return baseName;
            }

            string suffix = separator < 0 ? string.Empty : ugsName.Substring(separator + 1);
            if (!IsNumeric(suffix))
            {
                playerId = playerId ?? string.Empty;
                suffix = playerId.Substring(Math.Max(0, playerId.Length - 4));
            }

            suffix = DisplayNameSanitizer.Fit(DisplayNameSanitizer.Sanitize(suffix), 5, false);
            string stem = DisplayNameSanitizer.Fit(PlayerProfileRules.SanitizeNickname(prefix),
                DisplayNameSanitizer.MaxTypedLength - suffix.Length, false);
            string suggestion = PlayerProfileRules.SanitizeNickname(stem + suffix);
            return suggestion.PadRight(limits.MinNickname, '0');
        }

        private static bool IsNumeric(string value)
        {
            foreach (char digit in value)
            {
                if (digit < '0' || digit > '9')
                {
                    return false;
                }
            }

            return value.Length > 0;
        }
    }
}
