// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// The verdict for one assumption, with the ordered derivation steps that produced it.
    /// </summary>
    /// <remarks>
    /// Contradiction and undecidability are output data, never exceptions.
    /// </remarks>
    public sealed record Grounding
    {
        /// <summary>
        /// Creates the grounding with its verdict and derivation.
        /// </summary>
        /// <param name="verdict">The verdict reached.</param>
        /// <param name="derivation">The ordered steps that produced the verdict.</param>
        /// <exception cref="ArgumentException">The verdict is not defined.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="derivation"/> is null.</exception>
        public Grounding(GroundingVerdict verdict, IReadOnlyList<string> derivation)
        {
            if (!Enum.IsDefined(typeof(GroundingVerdict), verdict))
            {
                throw new ArgumentException("The verdict must be one of Grounded, Contradicted, Ungrounded.", nameof(verdict));
            }

            if (derivation == null)
            {
                throw new ArgumentNullException(nameof(derivation));
            }

            Verdict = verdict;
            Derivation = derivation;
        }

        /// <summary>Gets the ordered steps that produced the verdict.</summary>
        public IReadOnlyList<string> Derivation { get; }

        /// <summary>Gets the verdict reached.</summary>
        public GroundingVerdict Verdict { get; }
    }
}
