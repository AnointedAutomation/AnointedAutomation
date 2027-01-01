// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Statistics.Tests
{
    /// <summary>
    /// Shared assertion helpers for the Statistics tests.
    /// </summary>
    internal static class AssertHelpers
    {
        /// <summary>
        /// Asserts that two doubles are relatively close within the given tolerance.
        /// </summary>
        public static void AssertRelative(double expected, double actual, double tolerance)
        {
            double difference = Math.Abs(actual - expected);
            double scale = Math.Max(Math.Abs(expected), Math.Abs(actual));
            Assert.True(difference <= tolerance * scale, "Expected " + expected + " but got " + actual + ".");
        }
    }
}
