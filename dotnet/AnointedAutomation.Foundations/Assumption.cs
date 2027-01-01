// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// One assumption: a claim that can be grounded against the theory catalog.
    /// </summary>
    /// <remarks>
    /// An assumption is data, never an exception: a missing link or a domain outside every linked
    /// theory is reported as a verdict, not thrown.
    /// </remarks>
    public sealed record Assumption
    {
        /// <summary>
        /// Creates the assumption and checks the id, statement and theory links.
        /// </summary>
        /// <param name="id">The stable id, for example <c>two-body-gravity</c>.</param>
        /// <param name="statement">What the assumption claims, in plain words.</param>
        /// <param name="theoryIds">The ids of the theories the assumption links to.</param>
        /// <param name="domain">The domain the assumption claims, when it says one.</param>
        /// <exception cref="ArgumentException">The id or statement is null or white space, a theory id is null or white space, or the domain is white space.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="theoryIds"/> is null.</exception>
        public Assumption(string id, string statement, IReadOnlyList<string> theoryIds, string? domain = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An assumption requires an id.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(statement))
            {
                throw new ArgumentException("An assumption requires a statement.", nameof(statement));
            }

            if (theoryIds == null)
            {
                throw new ArgumentNullException(nameof(theoryIds));
            }

            for (int i = 0; i < theoryIds.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(theoryIds[i]))
                {
                    throw new ArgumentException("Every theory id must not be null or white space.", nameof(theoryIds));
                }
            }

            if (domain != null && string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("The domain must not be null or white space.", nameof(domain));
            }

            Id = id;
            Statement = statement;
            TheoryIds = theoryIds;
            Domain = domain;
        }

        /// <summary>Gets the domain the assumption claims, or null when it does not say one.</summary>
        public string? Domain { get; }

        /// <summary>Gets the stable id.</summary>
        public string Id { get; }

        /// <summary>Gets what the assumption claims.</summary>
        public string Statement { get; }

        /// <summary>Gets the ids of the theories the assumption links to.</summary>
        public IReadOnlyList<string> TheoryIds { get; }
    }
}
