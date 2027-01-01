// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Linq;
using AnointedAutomation.Analyzers;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The syntax and symbol of one scanned member, as the scanner's compilation saw them.
    /// </summary>
    public sealed class DocDeclaration
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocDeclaration"/> class.
        /// </summary>
        /// <param name="node">The declaration.</param>
        /// <param name="symbol">The symbol it declares.</param>
        public DocDeclaration(SyntaxNode node, ISymbol symbol)
        {
            Node = node;
            Symbol = symbol;
        }

        /// <summary>
        /// Gets the declaration.
        /// </summary>
        public SyntaxNode Node { get; }

        /// <summary>
        /// Gets the symbol the declaration declares.
        /// </summary>
        public ISymbol Symbol { get; }

        /// <summary>
        /// Decides whether the doc comment has tags that only a removal would fix. <c>fill</c> only adds, so it leaves
        /// such a comment to the AA0010 code fix.
        /// </summary>
        /// <returns>True for a stale, unexpected or orphan tag.</returns>
        internal bool HasRemovableTags()
        {
            return DocCommentInspector.Inspect(Node, Symbol).Any(finding =>
                finding.kind == DocCommentFindingKind.StaleParam
                || finding.kind == DocCommentFindingKind.StaleTypeParam
                || finding.kind == DocCommentFindingKind.UnexpectedReturns
                || finding.kind == DocCommentFindingKind.OrphanInheritDoc);
        }
    }
}
