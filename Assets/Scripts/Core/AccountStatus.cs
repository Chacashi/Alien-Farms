namespace AlienFarms.Core
{
    public enum AccountStatus
    {
        Unavailable = 0,
        Idle,
        Checking,
        AwaitingBrowser,
        Linking,
        Switching,
        SigningOut
    }
}
