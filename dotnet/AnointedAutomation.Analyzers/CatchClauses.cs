// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// The single decider for an empty catch block, shared by AA0005 and AA0006 so an empty catch receives exactly
    /// one diagnostic.
    /// </summary>
    public static class CatchClauses
    {
        /// <summary>
        /// Decides whether a catch block is empty: it holds no statement other than empty statements (<c>;</c>).
        /// Comments are trivia and do not make a block non-empty.
        /// </summary>
        /// <param name="clause">The catch clause to check.</param>
        /// <returns>True when the block holds no real statement.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="clause"/> is null.</exception>
        public static bool IsEmpty(CatchClauseSyntax clause)
        {
            if (clause == null)
            {
                throw new ArgumentNullException(nameof(clause));
            }

            if (clause.Block == null)
            {
                return false;
            }

            foreach (StatementSyntax statement in clause.Block.Statements)
            {
                if (!(statement is EmptyStatementSyntax))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
