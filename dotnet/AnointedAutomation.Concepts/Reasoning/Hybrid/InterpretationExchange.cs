// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts.Reasoning.Hybrid
{
    /// <summary>A language query and answer together with their cache key.</summary>
    public readonly record struct InterpretationExchange
    {
        /// <summary>Gets the language-derived answer.</summary>
        public required Answer Answer { get; init; }

        /// <summary>Gets the original query.</summary>
        public required Query Query { get; init; }

        /// <summary>Gets the query hash.</summary>
        public required string QueryKey { get; init; }
    }
}
