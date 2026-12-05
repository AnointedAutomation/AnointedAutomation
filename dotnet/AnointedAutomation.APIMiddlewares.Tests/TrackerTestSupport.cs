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

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }

        public void Advance(TimeSpan by)
        {
            _now = _now + by;
        }
    }

    /// <summary>Complete tracker options for tests (the library has no defaults).</summary>
    internal static class TrackerTestOptions
    {
        public const string CookieName = "auth-cookie";

        public static InvalidEndpointTrackerOptions Create()
        {
            return new InvalidEndpointTrackerOptions
            {
                AttemptWindow = TimeSpan.FromMinutes(10),
                MaxAttemptsPerWindow = 10,
                AuthCookieName = CookieName,
                BanDuration = TimeSpan.FromMinutes(15),
                RepeatBanMultiplier = 2,
                MaxBanDuration = TimeSpan.FromHours(2)
            };
        }
    }
}
