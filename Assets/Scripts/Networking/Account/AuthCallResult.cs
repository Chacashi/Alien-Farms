namespace AlienFarms.Networking.Account
{
    public readonly struct AuthCallResult
    {
        public AuthCallResult(bool ok, int errorCode = 0, string errorKey = null)
        {
            Ok = ok;
            ErrorCode = errorCode;
            ErrorKey = errorKey;
        }

        public bool Ok { get; }
        public int ErrorCode { get; }
        public string ErrorKey { get; }
    }
}
