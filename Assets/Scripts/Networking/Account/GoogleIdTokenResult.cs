namespace AlienFarms.Networking.Account
{
    public readonly struct GoogleIdTokenResult
    {
        public GoogleIdTokenResult(GoogleIdTokenOutcome outcome, string idToken = null, string errorKey = null)
        {
            Outcome = outcome;
            IdToken = idToken;
            ErrorKey = errorKey;
        }

        public GoogleIdTokenOutcome Outcome { get; }
        public string IdToken { get; }
        public string ErrorKey { get; }
    }
}
