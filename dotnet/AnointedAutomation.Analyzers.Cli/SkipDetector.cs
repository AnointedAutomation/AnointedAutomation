// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Detects the source that makes a suite fail the determinism and no-skip checks: skipped tests and retry
    /// loops.
    /// </summary>
    internal static class SkipDetector
    {
        /// <summary>
        /// Proves a source holds a skip: a skipped fact or theory, an ignore, or a skip with a reason.
        /// </summary>
        /// <param name="source">The source text.</param>
        /// <returns>True when the source skips a test.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        public static bool IsSkip(string source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return source.Contains("[Fact(Skip", StringComparison.Ordinal)
                || source.Contains("[Theory(Skip", StringComparison.Ordinal)
                || source.Contains("[Ignore", StringComparison.Ordinal)
                || source.Contains("Skip =", StringComparison.Ordinal)
                || source.Contains("Skip=\"", StringComparison.Ordinal)
                || source.Contains("Skip.If", StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a source holds a retry loop: a retry attribute or a rerun of the whole body.
        /// </summary>
        /// <param name="source">The source text.</param>
        /// <returns>True when the source retries a test.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        public static bool IsRetryLoop(string source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return source.Contains("[Retry]", StringComparison.Ordinal)
                || source.Contains("[RetryFact]", StringComparison.Ordinal)
                || source.Contains("[Repeat", StringComparison.Ordinal)
                || source.Contains("while (true)", StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a source fails the no-skip and determinism checks at all.
        /// </summary>
        /// <param name="source">The source text.</param>
        /// <returns>True when the source skips a test or retries a loop.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        public static bool IsForbidden(string source)
        {
            return IsSkip(source) || IsRetryLoop(source);
        }
    }
}
