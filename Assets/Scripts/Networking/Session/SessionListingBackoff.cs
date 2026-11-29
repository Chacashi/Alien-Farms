using System;

namespace AlienFarms.Networking.Session
{
    public sealed class SessionListingBackoff
    {
        private const double MinDelay = 1d;
        private const double MaxDelay = 30d;
        private double _delay;

        public bool HasFailed => _delay > 0d;

        public double RecordFailure()
        {
            _delay = Math.Min(MaxDelay, Math.Max(MinDelay, _delay * 2d));
            return _delay;
        }

        public void Reset() => _delay = 0d;
    }
}
