using System;

namespace AlienFarms.Core
{
    public static class ChatTextRules
    {
        public const int MaxChars = 120;
        public const int MaxBytes = 125;

        public static string Clean(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            Span<char> clean = stackalloc char[MaxChars];
            int length = 0;
            int bytes = 0;
            foreach (char character in raw)
            {
                bool lineBreak = character == '\r' || character == '\n' || character == '\u2028' || character == '\u2029';
                if (!lineBreak && (char.IsSurrogate(character) || !DisplayNameSanitizer.IsAllowedChar(character)))
                {
                    continue;
                }

                char current = lineBreak ? ' ' : character;
                if ((length == 0 && char.IsWhiteSpace(current))
                    || (length > 0 && current == ' ' && clean[length - 1] == ' '))
                {
                    continue;
                }

                int width = current < 0x80 ? 1 : current < 0x800 ? 2 : 3;
                if (length == MaxChars || bytes + width > MaxBytes)
                {
                    break;
                }

                clean[length++] = current;
                bytes += width;
            }

            ReadOnlySpan<char> result = clean.Slice(0, length);
            result = result.TrimEnd();
            return raw.AsSpan().SequenceEqual(result) ? raw : new string(result);
        }

        public static bool IsSendable(string raw) => Clean(raw).Length != 0;
    }
}
