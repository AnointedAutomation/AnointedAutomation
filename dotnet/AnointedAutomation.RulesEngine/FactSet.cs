// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// The named values a rule is evaluated against: a read-only copy of the caller's facts under ordinal keys, so a
    /// lookup never depends on culture or casing and later changes to the caller's dictionary do not change the set.
    /// </summary>
    public sealed class FactSet
    {
        private readonly Dictionary<string, object?> values;

        /// <summary>
        /// Copies every fact into an ordinal-keyed dictionary.
        /// </summary>
        /// <param name="facts">The facts to copy. A null argument throws.</param>
        /// <exception cref="ArgumentNullException"><paramref name="facts"/> is null.</exception>
        public FactSet(IReadOnlyDictionary<string, object?> facts)
        {
            if (facts == null)
            {
                throw new ArgumentNullException(nameof(facts));
            }

            values = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, object?> fact in facts)
            {
                values.Add(fact.Key, fact.Value);
            }
        }

        /// <summary>
        /// Looks one fact up by name. A fact that is present with an explicit null value returns true with a null
        /// value; use the <see cref="NullCheck"/> expression to tell that apart from a fact that is absent.
        /// </summary>
        /// <param name="name">The fact name to find.</param>
        /// <param name="value">The fact's value, or null when the fact is absent or its value is null.</param>
        /// <returns>True when the fact is present; otherwise false.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        public bool TryGet(string name, out object? value)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            return values.TryGetValue(name, out value);
        }
    }
}
