namespace AlienFarms.UI
{
    public sealed class KickConfirmation
    {
        private const double Duration = 3d;
        private double? _deadline;

        public bool IsPending => _deadline.HasValue;

        public bool Submit(double now)
        {
            if (_deadline.HasValue && now < _deadline.Value)
            {
                Reset();
                return true;
            }

            _deadline = now + Duration;
            return false;
        }

        public bool Tick(double now) => _deadline.HasValue && now >= _deadline.Value && Reset();

        public bool Reset()
        {
            bool wasPending = IsPending;
            _deadline = null;
            return wasPending;
        }
    }
}
