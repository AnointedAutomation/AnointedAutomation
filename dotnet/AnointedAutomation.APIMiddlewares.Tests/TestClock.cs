// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using AnointedAutomation.APIMiddleware;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    /// <summary>A clock tests move by hand.</summary>
    internal sealed class TestClock : TimeProvider
    {
        private DateTimeOffset _now = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

        public void Advance(TimeSpan by)
        {
            _now = _now + by;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }
}
