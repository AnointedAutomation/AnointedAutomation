// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// One theory, law or first principle: what it claims, where it holds, which sources support it,
    /// and what observation would refute it.
    /// </summary>
    /// <remarks>
    /// A theory is data, never an exception: a theory with a missing source or an empty boundary or
    /// falsifier is refused by this constructor.
    /// </remarks>
    public sealed record Theory
    {
        /// <summary>
        /// Creates a simple theory with no known counterexample.
        /// </summary>
        /// <param name="id">The stable id, for example <c>keplers-laws-newtonian-gravity</c>.</param>
        /// <param name="name">The short name, for example <c>Kepler's laws and Newtonian gravity</c>.</param>
        /// <param name="statement">What the theory claims, in plain words.</param>
        /// <param name="domain">The domain the theory holds in, for example <c>physics</c>.</param>
        /// <param name="sources">At least one source: a DOI or a URL.</param>
        /// <param name="boundaryConditions">Where the theory stops holding.</param>
        /// <param name="evidence">How the theory is supported.</param>
        public Theory(
            string id,
            string name,
            string statement,
            string domain,
            IReadOnlyList<string> sources,
            string boundaryConditions,
            Evidence evidence)
            : this(id, name, statement, domain, sources, boundaryConditions, "No known counterexample.", evidence)
        {
        }

        /// <summary>
        /// Creates the theory and checks every text it carries.
        /// </summary>
        /// <param name="id">The stable id, for example <c>keplers-laws-newtonian-gravity</c>.</param>
        /// <param name="name">The short name, for example <c>Kepler's laws and Newtonian gravity</c>.</param>
        /// <param name="statement">What the theory claims, in plain words.</param>
        /// <param name="domain">The domain the theory holds in, for example <c>physics</c>.</param>
        /// <param name="sources">At least one source: a DOI or a URL.</param>
        /// <param name="boundaryConditions">Where the theory stops holding.</param>
        /// <param name="falsifier">What observation would refute the theory.</param>
        /// <param name="evidence">How the theory is supported.</param>
        /// <param name="obligation">What a test suite must do for this theory, when it is a testing method.</param>
        /// <param name="notApplicableWhen">When the obligation is legitimately N/A.</param>
        /// <exception cref="ArgumentException">A required text is null or white space, a source is missing, or the evidence is not defined.</exception>
        public Theory(
            string id,
            string name,
            string statement,
            string domain,
            IReadOnlyList<string> sources,
            string boundaryConditions,
            string falsifier,
            Evidence evidence,
            string? obligation = null,
            string? notApplicableWhen = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A theory requires an id.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A theory requires a name.", nameof(name));
            }

            if (string.IsNullOrWhiteSpace(statement))
            {
                throw new ArgumentException("A theory requires a statement.", nameof(statement));
            }

            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("A theory requires a domain.", nameof(domain));
            }

            if (sources == null || sources.Count == 0)
            {
                throw new ArgumentException("A theory requires at least one source.", nameof(sources));
            }

            if (string.IsNullOrWhiteSpace(boundaryConditions))
            {
                throw new ArgumentException("A theory requires boundary conditions.", nameof(boundaryConditions));
            }

            if (string.IsNullOrWhiteSpace(falsifier))
            {
                throw new ArgumentException("A theory requires a falsifier.", nameof(falsifier));
            }

            if (!Enum.IsDefined(typeof(Evidence), evidence))
            {
                throw new ArgumentException(
                    "The evidence must be one of Proven, Empirical, Approximation, Folklore, DesignTool.",
                    nameof(evidence));
            }

            Id = id;
            Name = name;
            Statement = statement;
            Domain = domain;
            Sources = sources;
            BoundaryConditions = boundaryConditions;
            Falsifier = falsifier;
            Evidence = evidence;
            Obligation = obligation;
            NotApplicableWhen = notApplicableWhen;
        }

        /// <summary>Gets where the theory stops holding.</summary>
        public string BoundaryConditions { get; }

        /// <summary>Gets the domain the theory holds in.</summary>
        public string Domain { get; }

        /// <summary>Gets how the theory is supported.</summary>
        public Evidence Evidence { get; }

        /// <summary>Gets what observation would refute the theory.</summary>
        public string Falsifier { get; }

        /// <summary>Gets the stable id, for example <c>keplers-laws-newtonian-gravity</c>.</summary>
        public string Id { get; }

        /// <summary>Gets the short name.</summary>
        public string Name { get; }

        /// <summary>
        /// Gets when the obligation is legitimately N/A.
        /// </summary>
        public string? NotApplicableWhen { get; }

        /// <summary>
        /// Gets the obligation a test suite must meet for this theory, when it is a testing method.
        /// Null for non-testing theories.
        /// </summary>
        public string? Obligation { get; }

        /// <summary>Gets the sources: DOIs or URLs.</summary>
        public IReadOnlyList<string> Sources { get; }

        /// <summary>Gets what the theory claims.</summary>
        public string Statement { get; }
    }
}
