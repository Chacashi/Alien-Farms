namespace AlienFarms.Core
{
    public enum ChatRejectReason : byte
    {
        None,
        Empty,
        TooFast,
        NotSeated,
        Closed,
        Banned,
        InvalidPhrase
    }
}
