// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// What is wrong with a declaration's XML doc comment.
    /// </summary>
    public enum DocCommentFindingKind
    {
        /// <summary>No finding. The value of an unset kind.</summary>
        None = 0,

        /// <summary>The declaration has no doc comment (AA0008).</summary>
        Missing,

        /// <summary>A <c>summary</c> element has no content (AA0009).</summary>
        BlankSummary,

        /// <summary>A <c>param</c> element has no content (AA0009).</summary>
        BlankParam,

        /// <summary>A <c>typeparam</c> element has no content (AA0009).</summary>
        BlankTypeParam,

        /// <summary>A <c>returns</c> element has no content (AA0009).</summary>
        BlankReturns,

        /// <summary>A parameter has no <c>param</c> element (AA0010).</summary>
        MissingParam,

        /// <summary>A type parameter has no <c>typeparam</c> element (AA0010).</summary>
        MissingTypeParam,

        /// <summary>A member that returns a value has no <c>returns</c> element (AA0010).</summary>
        MissingReturns,

        /// <summary>A <c>param</c> element names no parameter (AA0010).</summary>
        StaleParam,

        /// <summary>A <c>typeparam</c> element names no type parameter (AA0010).</summary>
        StaleTypeParam,

        /// <summary>A member that returns no value has a <c>returns</c> element (AA0010).</summary>
        UnexpectedReturns,

        /// <summary>An <c>inheritdoc</c> element has nothing to inherit from (AA0010).</summary>
        OrphanInheritDoc
    }
}
