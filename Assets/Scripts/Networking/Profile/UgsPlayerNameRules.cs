using System.Text;
using AlienFarms.Core;

namespace AlienFarms.Networking.Profile
{
    public static class UgsPlayerNameRules
    {
        private const int MaxLength = 50;

        public static string BaseOf(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            int separator = name.IndexOf('#');
            return separator < 0 ? name : name.Substring(0, separator);
        }

        public static string FromNickname(string nickname)
        {
            if (string.IsNullOrEmpty(nickname))
            {
                return string.Empty;
            }

            var result = new StringBuilder(nickname.Length);
            foreach (char c in nickname)
            {
                if (char.IsWhiteSpace(c) || (c != '#' && DisplayNameSanitizer.IsAllowedChar(c)))
                {
                    result.Append(c);
                }
            }

            string clean = result.ToString().Trim();
            result.Clear();
            foreach (char c in clean)
            {
                result.Append(char.IsWhiteSpace(c) ? '_' : c);
            }

            return DisplayNameSanitizer.Fit(result.ToString(), MaxLength, false);
        }
    }
}
