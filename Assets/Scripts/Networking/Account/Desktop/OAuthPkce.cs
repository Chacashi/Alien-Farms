using System;
using System.Security.Cryptography;
using System.Text;

namespace AlienFarms.Networking.Account.Desktop
{
    public static class OAuthPkce
    {
        public static string CreateVerifier() => CreateRandomValue(32);
        public static string CreateState() => CreateRandomValue(16);

        public static string ChallengeS256(string verifier)
        {
            using var sha = SHA256.Create();
            return Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
        }

        public static string Base64Url(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static string CreateRandomValue(int byteCount)
        {
            var bytes = new byte[byteCount];
            using var random = RandomNumberGenerator.Create();
            random.GetBytes(bytes);
            return Base64Url(bytes);
        }
    }
}
