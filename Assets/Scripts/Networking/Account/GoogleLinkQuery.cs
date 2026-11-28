namespace AlienFarms.Networking.Account
{
    public readonly struct GoogleLinkQuery
    {
        public GoogleLinkQuery(bool ok, bool isLinked)
        {
            Ok = ok;
            IsLinked = isLinked;
        }

        public bool Ok { get; }
        public bool IsLinked { get; }
    }
}
