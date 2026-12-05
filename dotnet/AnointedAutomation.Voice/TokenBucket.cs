// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Diagnostics;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// Token bucket rate limiter for one connection's read loop (single threaded, no locks, no allocation).
    /// Time is passed in as <see cref="Stopwatch"/> ticks so tests can drive it.
    /// </summary>
    public sealed class TokenBucket
    {
        private readonly double _ratePerTick;
        private readonly double _burst;
        private double _tokens;
        private long _lastTicks;

        /// <summary>Creates a full bucket refilling at ratePerSecond up to burst.</summary>
        public TokenBucket(double ratePerSecond, double burst, long nowTicks)
        {
            if (ratePerSecond <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ratePerSecond), "Rate must be positive.");
            }
            if (burst < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(burst), "Burst must be at least 1.");
            }
            _ratePerTick = ratePerSecond / Stopwatch.Frequency;
            _burst = burst;
            _tokens = burst;
            _lastTicks = nowTicks;
        }

        /// <summary>Takes cost tokens if available. Returns false (and takes nothing) when the bucket is short.</summary>
        public bool TryTake(double cost, long nowTicks)
        {
            long elapsed = nowTicks - _lastTicks;
            if (elapsed > 0)
            {
                _tokens = Math.Min(_burst, _tokens + (elapsed * _ratePerTick));
                _lastTicks = nowTicks;
            }
            if (_tokens < cost)
            {
                return false;
            }
            _tokens -= cost;
            return true;
        }
    }
}
