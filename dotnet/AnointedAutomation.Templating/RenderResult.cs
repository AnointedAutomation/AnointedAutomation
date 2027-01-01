// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Templating
{
    /// <summary>
    /// The result of rendering a <see cref="Template"/>: the rendered text and the missing keys in first-seen order.
    /// </summary>
    public sealed class RenderResult
    {
        /// <summary>
        /// Creates a result from its output and missing keys.
        /// </summary>
        /// <param name="output">The rendered text; never null.</param>
        /// <param name="missingKeys">The missing keys in first-seen order; never null.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="output"/> or <paramref name="missingKeys"/> is null, or an entry of
        /// <paramref name="missingKeys"/> is null.
        /// </exception>
        public RenderResult(string output, IReadOnlyList<string> missingKeys)
        {
            if (object.ReferenceEquals(output, null))
            {
                throw new ArgumentNullException(nameof(output));
            }

            if (object.ReferenceEquals(missingKeys, null))
            {
                throw new ArgumentNullException(nameof(missingKeys));
            }

            List<string> copy = new List<string>(missingKeys.Count);
            for (int i = 0; i < missingKeys.Count; i++)
            {
                string key = missingKeys[i];
                if (object.ReferenceEquals(key, null))
                {
                    throw new ArgumentNullException(nameof(missingKeys), "The missing key at index " + i + " is null.");
                }

                copy.Add(key);
            }

            Output = output;
            MissingKeys = copy.AsReadOnly();
        }

        /// <summary>Gets the missing keys in first-seen order; empty when nothing was missing.</summary>
        public IReadOnlyList<string> MissingKeys { get; }

        /// <summary>Gets the rendered text.</summary>
        public string Output { get; }
    }
}
