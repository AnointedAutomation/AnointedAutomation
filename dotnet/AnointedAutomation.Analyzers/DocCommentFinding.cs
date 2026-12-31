// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// One thing that is wrong with a declaration's XML doc comment.
    /// </summary>
    public sealed class DocCommentFinding
    {
        /// <summary>
        /// Creates a finding.
        /// </summary>
        /// <param name="ruleId">The diagnostic id that reports the finding.</param>
        /// <param name="kind">What is wrong.</param>
        /// <param name="tagName">The parameter or type parameter name, or null when the finding is not about one.</param>
        /// <param name="location">Where to report the finding.</param>
        public DocCommentFinding(string ruleId, DocCommentFindingKind kind, string? tagName, Location location)
        {
            RuleId = ruleId;
            this.kind = kind;
            TagName = tagName;
            Location = location;
        }

        /// <summary>Gets what is wrong.</summary>
        public DocCommentFindingKind kind { get; }

        /// <summary>Gets where to report the finding.</summary>
        public Location Location { get; }

        /// <summary>Gets the diagnostic id that reports the finding.</summary>
        public string RuleId { get; }

        /// <summary>Gets the parameter or type parameter name, or null when the finding is not about one.</summary>
        public string? TagName { get; }
    }
}
