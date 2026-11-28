using System;

namespace AlienFarms.Networking.Account.Desktop
{
    public static class LoopbackRequestParser
    {
        public static bool TryParse(string requestLine, out LoopbackCallback callback)
        {
            callback = default;
            if (string.IsNullOrEmpty(requestLine) || !requestLine.StartsWith("GET /?", StringComparison.Ordinal))
            {
                return false;
            }

            const int queryStart = 6;
            int queryEnd = requestLine.IndexOf(' ', queryStart);
            if (queryEnd <= queryStart ||
                (requestLine.Substring(queryEnd + 1) != "HTTP/1.1" &&
                 requestLine.Substring(queryEnd + 1) != "HTTP/1.0"))
            {
                return false;
            }

            string code = null;
            string state = null;
            string error = null;
            foreach (string entry in requestLine.Substring(queryStart, queryEnd - queryStart).Split('&'))
            {
                int equals = entry.IndexOf('=');
                if (equals < 0)
                {
                    continue;
                }

                string name = Decode(entry.Substring(0, equals));
                string value = Decode(entry.Substring(equals + 1));
                switch (name)
                {
                    case "code":
                        if (code != null)
                        {
                            return false;
                        }

                        code = value;
                        break;
                    case "state":
                        if (state != null)
                        {
                            return false;
                        }

                        state = value;
                        break;
                    case "error":
                        if (error != null)
                        {
                            return false;
                        }

                        error = value;
                        break;
                }
            }

            callback = new LoopbackCallback(code, state, error);
            return true;
        }

        private static string Decode(string value) => Uri.UnescapeDataString(value.Replace('+', ' '));
    }
}
