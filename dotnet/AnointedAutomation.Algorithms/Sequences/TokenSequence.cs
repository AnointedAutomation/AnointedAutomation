// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.Algorithms.Sequences
{
    /// <summary>
    /// Normalizes token sequences so two sequences can be compared up to a consistent renaming of names.
    /// </summary>
    public static class TokenSequence
    {
        /// <summary>
        /// Replaces each renamable token with a positional placeholder in first-use order, so two sequences match when
        /// they differ only by a consistent renaming.
        /// </summary>
        /// <param name="tokens">The tokens to normalize.</param>
        /// <param name="isRenamable">Tells whether a token is a name that may be renamed.</param>
        /// <returns>The normalized tokens: renamable tokens become <c>$0</c>, <c>$1</c> and so on in first-use order, and all other tokens stay as they are.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="tokens"/> or <paramref name="isRenamable"/> is null.</exception>
        /// <exception cref="ArgumentException">A token in <paramref name="tokens"/> is null.</exception>
        /// <example>AlphaNormalize([x, +, y], renamable) returns [$0, +, $1]; the same name always gets the same placeholder.</example>
        [Algorithm(
            "alpha-normalize",
            "Compare sequences up to a consistent renaming: duplicate code detection where variables were renamed.",
            "tokens (IReadOnlyList<string>), isRenamable (callback)",
            "token sequence with each renamable token replaced by $0, $1, ... in first-use order",
            "alpha-normalize [x,+,y] renamable => [$0,+,$1]",
            inProcessOnly = true)]
        public static IReadOnlyList<string> AlphaNormalize(IReadOnlyList<string> tokens, Func<string, bool> isRenamable)
        {
            if (tokens == null)
            {
                throw new ArgumentNullException(nameof(tokens));
            }

            if (isRenamable == null)
            {
                throw new ArgumentNullException(nameof(isRenamable));
            }

            List<string> result = new List<string>(tokens.Count);
            Dictionary<string, string> placeholders = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < tokens.Count; i++)
            {
                string token = tokens[i];
                if (token == null)
                {
                    throw new ArgumentException("The token at index " + i.ToString(CultureInfo.InvariantCulture) + " is null.", nameof(tokens));
                }

                if (!isRenamable(token))
                {
                    result.Add(token);
                    continue;
                }

                if (!placeholders.TryGetValue(token, out string? placeholder))
                {
                    placeholder = "$" + placeholders.Count.ToString(CultureInfo.InvariantCulture);
                    placeholders.Add(token, placeholder);
                }

                result.Add(placeholder);
            }

            return result.AsReadOnly();
        }
    }
}
