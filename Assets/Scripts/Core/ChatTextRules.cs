using System;

namespace AlienFarms.Core
{
    public static class ChatTextRules
    {
        public const int MaxChars = 120;
        public const int MaxBytes = 125;

        public static string Clean(string raw)
        {
            string clean = PlayerProfileRules.SanitizeText(raw, MaxChars);
            int firstRepeat = clean.IndexOf("  ", StringComparison.Ordinal);
            if (firstRepeat >= 0)
            {
                Span<char> collapsed = stackalloc char[MaxChars];
                clean.AsSpan(0, firstRepeat + 1).CopyTo(collapsed);
                int length = firstRepeat + 1;
                for (int i = length; i < clean.Length; i++)
                {
                    char current = clean[i];
                    if (current != ' ' || collapsed[length - 1] != ' ')
                    {
                        collapsed[length++] = current;
                    }
                }

                clean = new string(collapsed.Slice(0, length));
            }

            return DisplayNameSanitizer.CutToUtf8(clean, MaxBytes).TrimEnd();
        }

        public static bool IsSendable(string raw) => Clean(raw).Length != 0;
    }
}
