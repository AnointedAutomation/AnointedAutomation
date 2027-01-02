// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The state flags of an owned resource in the flow analysis.
    /// </summary>
    [Flags]
    public enum OwnerStates
    {
        /// <summary>No state has been determined.</summary>
        None = 0,

        /// <summary>The owner is live and can be used.</summary>
        Live = 1,

        /// <summary>The owner has been moved to a successor.</summary>
        Moved = 2,

        /// <summary>The owner has been released.</summary>
        Released = 4
    }

    /// <summary>
    /// One use of an owner in a method body and the ownership state just before the use.
    /// </summary>
    public sealed class OwnerUseSite
    {
        internal OwnerUseSite(IOperation operation, ISymbol owner, OwnerStates stateBefore)
        {
            Operation = operation;
            Owner = owner;
            StateBefore = stateBefore;
        }

        /// <summary>The use operation whose location is reported.</summary>
        public IOperation Operation { get; }

        /// <summary>The owner symbol that is used.</summary>
        public ISymbol Owner { get; }

        /// <summary>The owner state immediately before the use.</summary>
        public OwnerStates StateBefore { get; }
    }

    /// <summary>
    /// One call to an unannotated metadata method that receives an owner.
    /// </summary>
    public sealed class MetadataCallSite
    {
        internal MetadataCallSite(IOperation operation, IMethodSymbol method, IOperation ownerArgument)
        {
            Operation = operation;
            Method = method;
            OwnerArgument = ownerArgument;
        }

        /// <summary>The called metadata method.</summary>
        public IMethodSymbol Method { get; }

        /// <summary>The invocation operation whose location is reported.</summary>
        public IOperation Operation { get; }

        /// <summary>The owner argument passed to the call.</summary>
        public IOperation OwnerArgument { get; }
    }

    /// <summary>
    /// The result of the ownership flow analysis for one method body.
    /// </summary>
    public sealed class OwnershipFlowResult
    {
        internal OwnershipFlowResult(ImmutableArray<OwnerUseSite> uses, ImmutableArray<MetadataCallSite> metadataCalls, bool isStrict)
        {
            Uses = uses;
            MetadataCalls = metadataCalls;
            IsStrict = isStrict;
        }

        /// <summary>True when strict mode is enabled.</summary>
        public bool IsStrict { get; }

        /// <summary>The strict-mode metadata calls with an owner argument.</summary>
        public ImmutableArray<MetadataCallSite> MetadataCalls { get; }

        /// <summary>The owner uses found in the method body.</summary>
        public ImmutableArray<OwnerUseSite> Uses { get; }
    }
}
