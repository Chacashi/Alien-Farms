namespace AlienFarms.Core
{
    public readonly struct OnlineRoomOptions
    {
        public OnlineRoomOptions(string roomName, bool isPublic, int maxPlayers, int mapIndex, int modeIndex)
        {
            RoomName = roomName;
            IsPublic = isPublic;
            MaxPlayers = maxPlayers;
            MapIndex = mapIndex;
            ModeIndex = modeIndex;
        }

        public string RoomName { get; }
        public bool IsPublic { get; }
        public int MaxPlayers { get; }
        public int MapIndex { get; }
        public int ModeIndex { get; }

        public const int DefaultMaxPlayers = 2;

        public static OnlineRoomOptions Default(string name) =>
            new OnlineRoomOptions(name, true, DefaultMaxPlayers, 0, 0);
    }
}
