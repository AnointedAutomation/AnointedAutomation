// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.DonationReceipts.Templates
{
    /// <summary>
    /// Substitutes <c>{name}</c> tokens in a caller's template text in one pass. A value is copied into the output as
    /// it is, so the caller decides the encoding; the template decides the encoding by handing over HTML-encoded
    /// values. A token the value table does not name is an argument error rather than a silent blank, because a
    /// document that quietly loses a field is worse than a failure.
    /// </summary>
    internal static class TokenReplacer
    {
        /// <summary>Substitutes every token in one template text.</summary>
        /// <param name="template">The text to scan. Not null.</param>
        /// <param name="values">The replacement for each token name, without the braces. Not null.</param>
        /// <returns>The substituted text.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The template holds a token the value table does not name.</exception>
        internal static string Replace(string template, IReadOnlyDictionary<string, string> values)
        {
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            StringBuilder output = new StringBuilder(template.Length);
            int index = 0;
            while (index < template.Length)
            {
                int open = template.IndexOf('{', index);
                if (open < 0)
                {
                    output.Append(template, index, template.Length - index);
                    break;
                }

                output.Append(template, index, open - index);
                int close = template.IndexOf('}', open + 1);
                if (close < 0)
                {
                    // An unmatched brace is literal text: only a complete token can name a value.
                    output.Append(template, open, template.Length - open);
                    break;
                }

                string name = template.Substring(open + 1, close - open - 1);
                string? value;
                if (!values.TryGetValue(name, out value))
                {
                    throw new ArgumentException("Unknown template token {" + name + "}.", nameof(template));
                }

                output.Append(value);
                index = close + 1;
            }

            return output.ToString();
        }
    }
}
