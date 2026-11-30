namespace AlienFarms.Core
{
    public enum ChatLineKind : byte
    {
        Text = 0,
        Phrase = 1,
        Joined = 2,
        Left = 3,
        Ready = 4,
        MapChanged = 5,
        ModeChanged = 6,
        Kicked = 7
    }
}
