namespace AlienFarms.Networking.Account.Desktop
{
    public readonly struct LoopbackCallback
    {
        public LoopbackCallback(string code, string state, string error)
        {
            Code = code;
            State = state;
            Error = error;
        }

        public string Code { get; }
        public string State { get; }
        public string Error { get; }
    }
}
