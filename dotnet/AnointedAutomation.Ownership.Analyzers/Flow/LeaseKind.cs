// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The kind of a live lease. Unknown is the value zero and is never produced by the analyzer.
    /// </summary>
    public enum LeaseKind
    {
        /// <summary>
        /// No kind has been determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// A shared read lease.
        /// </summary>
        Read = 1,

        /// <summary>
        /// An exclusive write lease.
        /// </summary>
        Write = 2,
    }

    /// <summary>
    /// A lease creation invocation and its kind.
    /// </summary>
    internal sealed class LeaseCreation
    {
        internal LeaseCreation(IInvocationOperation invocation, LeaseKind kind)
        {
            Invocation = invocation;
            Kind = kind;
        }

        internal IInvocationOperation Invocation { get; }

        internal LeaseKind Kind { get; }
    }
}
