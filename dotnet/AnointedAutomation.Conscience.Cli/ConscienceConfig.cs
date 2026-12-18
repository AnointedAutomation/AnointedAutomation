// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;

namespace AnointedAutomation.Conscience.Cli
{
    /// <summary>
    /// The conscience configuration, bound from the <c>Conscience</c> section of the tool's JSON config file.
    /// Every value is required; a missing or empty value fails fast instead of hiding behind a default.
    /// </summary>
    public sealed record ConscienceConfig(string Owner, string Provider, string StorePath, IReadOnlyList<string> HookTools)
    {
        /// <summary>
        /// Binds the <c>Conscience</c> section and validates every required value.
        /// </summary>
        /// <param name="section">The <c>Conscience</c> configuration section. Not null.</param>
        /// <returns>The bound and validated configuration.</returns>
        /// <exception cref="ArgumentNullException">The section is null.</exception>
        /// <exception cref="InvalidOperationException">A required value is missing or empty, or Provider is not one of Anthropic, OpenAI or Gemini.</exception>
        public static ConscienceConfig Bind(IConfigurationSection section)
        {
            if (section == null)
            {
                throw new ArgumentNullException(nameof(section));
            }

            string owner = Required(section, "Owner");
            string provider = Required(section, "Provider");
            string storePath = Required(section, "StorePath");
            IReadOnlyList<string> hookTools = HookToolsOf(section);

            if (!string.Equals(provider, "Anthropic", StringComparison.Ordinal)
                && !string.Equals(provider, "OpenAI", StringComparison.Ordinal)
                && !string.Equals(provider, "Gemini", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Conscience:Provider must be Anthropic, OpenAI or Gemini (got '" + provider + "').");
            }

            return new ConscienceConfig(owner, provider, storePath, hookTools);
        }

        private static IReadOnlyList<string> HookToolsOf(IConfigurationSection section)
        {
            List<string>? fromArray = section.GetSection("HookTools").Get<List<string>>();
            if (fromArray is { Count: > 0 })
            {
                return fromArray;
            }

            string? scalar = section["HookTools"];
            if (string.IsNullOrWhiteSpace(scalar))
            {
                throw new InvalidOperationException("Conscience:HookTools is required");
            }

            return scalar.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
        private static string Required(IConfigurationSection section, string key)
        {
            string? value = section[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException("Conscience:" + key + " is required");
            }

            return value;
        }

    }
}
