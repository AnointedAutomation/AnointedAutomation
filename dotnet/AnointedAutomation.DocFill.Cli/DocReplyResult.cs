// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// A checked answer of the model, or why it was refused.
    /// </summary>
    public sealed class DocReplyResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocReplyResult"/> class.
        /// </summary>
        /// <param name="proposals">The accepted proposals.</param>
        /// <param name="error">Why the answer was refused, or null.</param>
        private DocReplyResult(IReadOnlyList<DocProposal> proposals, string? error)
        {
            Proposals = proposals;
            Error = error;
        }

        /// <summary>
        /// Gets why the answer was refused, or null when it was accepted.
        /// </summary>
        public string? Error { get; }

        /// <summary>
        /// Gets the proposals, empty when the answer was refused.
        /// </summary>
        public IReadOnlyList<DocProposal> Proposals { get; }

        /// <summary>
        /// Creates an accepted answer.
        /// </summary>
        /// <param name="proposals">The proposals.</param>
        /// <returns>The result.</returns>
        internal static DocReplyResult Accepted(IReadOnlyList<DocProposal> proposals)
        {
            return new DocReplyResult(proposals, null);
        }

        /// <summary>
        /// Creates a refused answer.
        /// </summary>
        /// <param name="error">Why.</param>
        /// <returns>The result.</returns>
        internal static DocReplyResult Refused(string error)
        {
            return new DocReplyResult(new List<DocProposal>(), error);
        }
    }
}
