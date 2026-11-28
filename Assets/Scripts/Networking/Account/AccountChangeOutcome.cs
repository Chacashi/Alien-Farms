namespace AlienFarms.Networking.Account
{
    public enum AccountChangeOutcome
    {
        Linked,
        Switched,
        SignedOutToGuest,
        RestoredAfterFailure,
        Failed
    }
}
