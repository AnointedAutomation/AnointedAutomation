// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.Payments.Credentials
{
    /// <summary>
    /// The opened secret settings for a provider credential set. Values are readable only by name; the type does not
    /// enumerate them and never reveals them through <see cref="ToString()"/>.
    /// </summary>
    public sealed class ProviderSecrets
    {
        private readonly ReadOnlyDictionary<string, string> values;

        /// <summary>
        /// Creates a secret set from the given values.
        /// </summary>
        /// <param name="values">The secret values keyed by name.</param>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> is null.</exception>
        public ProviderSecrets(IReadOnlyDictionary<string, string> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            this.values = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(values, StringComparer.Ordinal));
        }

        /// <summary>
        /// Gets the secret value for the given name.
        /// </summary>
        /// <param name="name">The secret name.</param>
        /// <returns>The secret value.</returns>
        /// <exception cref="KeyNotFoundException">No secret exists with <paramref name="name"/>.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        public string Get(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            string? value;
            if (!values.TryGetValue(name, out value))
            {
                throw new KeyNotFoundException("No secret named '" + name + "' exists.");
            }

            return value;
        }

        /// <summary>
        /// Tells whether a secret with the given name exists.
        /// </summary>
        /// <param name="name">The secret name.</param>
        /// <returns>True when a secret with that name exists.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        public bool Has(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            return values.ContainsKey(name);
        }

        /// <summary>
        /// Returns a redacted marker. Secret values are never included.
        /// </summary>
        /// <returns>The redacted marker.</returns>
        public override string ToString()
        {
            return "ProviderSecrets(redacted)";
        }
    }
}
