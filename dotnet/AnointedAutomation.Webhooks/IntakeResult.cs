// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Webhooks
{

    /// <summary>
    /// The immutable answer of <see cref="WebhookIntake.Validate"/>: the outcome and, when it is
    /// <see cref="IntakeOutcome.Rejected"/>, one problem per finding.
    /// </summary>
    public sealed class IntakeResult
    {
        /// <summary>
        /// Creates a result and checks that it is consistent: an accepted delivery has no problems, a rejected one
        /// has at least one.
        /// </summary>
        /// <param name="outcome">The decision.</param>
        /// <param name="problems">The findings; empty when <paramref name="outcome"/> is
        /// <see cref="IntakeOutcome.Accepted"/>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="problems"/> is null.</exception>
        /// <exception cref="ArgumentException">The outcome and the problems disagree.</exception>
        public IntakeResult(IntakeOutcome outcome, IReadOnlyList<string> problems)
        {
            ArgumentNullException.ThrowIfNull(problems);
            if (outcome == IntakeOutcome.Accepted && problems.Count > 0)
            {
                throw new ArgumentException(
                    "An accepted delivery has no problems, but " + problems.Count + " were given.",
                    nameof(problems));
            }

            if (outcome == IntakeOutcome.Rejected && problems.Count == 0)
            {
                throw new ArgumentException("A rejected delivery needs at least one problem.", nameof(problems));
            }

            Outcome = outcome;
            Problems = new ReadOnlyCollection<string>(new List<string>(problems));
        }

        /// <summary>Gets the decision.</summary>
        public IntakeOutcome Outcome { get; }

        /// <summary>Gets the findings, in the order they were found; empty when accepted.</summary>
        public IReadOnlyList<string> Problems { get; }
    }
}
