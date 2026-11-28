namespace AlienFarms.Networking.Account
{
    public readonly struct AccountChangeResult
    {
        public AccountChangeResult(AccountChangeOutcome outcome, string errorKey = null, string infoKey = null)
        {
            Outcome = outcome;
            ErrorKey = errorKey;
            InfoKey = infoKey;
        }

        public AccountChangeOutcome Outcome { get; }
        public string ErrorKey { get; }
        public string InfoKey { get; }
    }
}
