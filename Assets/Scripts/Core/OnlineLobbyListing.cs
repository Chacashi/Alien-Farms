namespace AlienFarms.Core
{
    public readonly struct OnlineLobbyListing
    {
        public OnlineLobbyListing(string sessionId, string name, string hostName, int mapIndex, int modeIndex, int playerCount, int maxPlayers, bool isKickedHere)
        {
            SessionId = sessionId;
            Name = name;
            HostName = hostName;
            MapIndex = mapIndex;
            ModeIndex = modeIndex;
            PlayerCount = playerCount;
            MaxPlayers = maxPlayers;
            IsKickedHere = isKickedHere;
        }

        public string SessionId { get; }
        public string Name { get; }
        public string HostName { get; }
        public int MapIndex { get; }
        public int ModeIndex { get; }
        public int PlayerCount { get; }
        public int MaxPlayers { get; }
        public bool IsKickedHere { get; }

        public bool IsJoinable => !IsKickedHere && !string.IsNullOrEmpty(SessionId) && PlayerCount < MaxPlayers;
    }
}
