// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/core/src/java/org/apache/lucene/analysis/TokenFilter.java and tantivy
// tokenizer-api/src/lib.rs (TokenFilter trait). Translated from Java and Rust to C#: a filter maps a whole
// token list instead of pulling one token at a time.

using System.Collections.Generic;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>Transforms a token list (sorted by position, then by start offset).</summary>
    public interface ITokenFilter
    {
        /// <summary>
        /// Transforms a token stream.
        /// </summary>
        /// <param name="tokens">The tokens to transform.</param>
        /// <returns>The transformed token list.</returns>
        List<Token> Apply(List<Token> tokens);
    }
}
