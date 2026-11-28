namespace AlienFarms.Core
{
    public readonly struct ProfileLimits
    {
        public ProfileLimits(int minNickname, int descriptionMax, int statusMax, int minBirthYear)
        {
            MinNickname = minNickname;
            DescriptionMax = descriptionMax;
            StatusMax = statusMax;
            MinBirthYear = minBirthYear;
        }

        public int MinNickname { get; }
        public int DescriptionMax { get; }
        public int StatusMax { get; }
        public int MinBirthYear { get; }
    }
}
