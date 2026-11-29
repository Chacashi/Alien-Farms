namespace AlienFarms.Core
{
    public readonly struct OnlineLobbyConfig : System.IEquatable<OnlineLobbyConfig>
    {
        public OnlineLobbyConfig(int mapIndex, int modeIndex, ushort revision = 0)
        {
            MapIndex = mapIndex;
            ModeIndex = modeIndex;
            Revision = revision;
        }

        public int MapIndex { get; }
        public int ModeIndex { get; }
        public ushort Revision { get; }

        public bool Equals(OnlineLobbyConfig other) =>
            MapIndex == other.MapIndex && ModeIndex == other.ModeIndex && Revision == other.Revision;

        public override bool Equals(object obj) => obj is OnlineLobbyConfig other && Equals(other);

        public override int GetHashCode() => System.HashCode.Combine(MapIndex, ModeIndex, Revision);
    }
}
