using System.Text;

namespace AlienFarms.Core
{
    public static class AvatarIdRules
    {
        public const int MaxLength = 16;

        public static string Normalize(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return string.Empty;
            }

            int prefix = 0;
            while (prefix < id.Length && prefix < MaxLength && IsAllowed(id[prefix]))
            {
                prefix++;
            }

            if (prefix == id.Length)
            {
                return id;
            }

            if (prefix == MaxLength)
            {
                return id.Substring(0, MaxLength);
            }

            var result = new StringBuilder(MaxLength);
            foreach (char raw in id)
            {
                char c = char.ToLowerInvariant(raw);
                if (IsAllowed(c))
                {
                    result.Append(c);
                    if (result.Length == MaxLength)
                    {
                        break;
                    }
                }
            }

            return result.ToString();
        }

        private static bool IsAllowed(char c) => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
    }
}
