using System;

namespace AlienFarms.Networking.Session
{
    public sealed class LobbyQueryThrottle
    {
        private const double ManualInterval = 2d;
        private const double AutoInterval = 6d;
        private const double MaxBackoff = 30d;

        private double _nextAutomaticAt;
        private double _backoff;
        private double _backoffUntil;

        public bool IsInFlight { get; private set; }
        public double NextManualAt { get; private set; }

        public bool TryBegin(double now, bool refreshPending)
        {
            double next = refreshPending ? NextManualAt : _nextAutomaticAt;
            if (IsInFlight || now < next || now < _backoffUntil)
            {
                return false;
            }

            IsInFlight = true;
            NextManualAt = now + ManualInterval;
            _nextAutomaticAt = now + AutoInterval;
            return true;
        }

        public void Complete(double now, bool rateLimited)
        {
            IsInFlight = false;
            if (!rateLimited)
            {
                _backoff = 0d;
                _backoffUntil = 0d;
                return;
            }

            _backoff = Math.Min(MaxBackoff, Math.Max(AutoInterval, _backoff) * 2d);
            _backoffUntil = now + _backoff;
            NextManualAt = _backoffUntil;
        }
    }
}
