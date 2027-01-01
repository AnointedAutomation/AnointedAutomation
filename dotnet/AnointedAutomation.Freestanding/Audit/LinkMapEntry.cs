// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// One symbol entry from a freestanding link map.
    /// </summary>
    public sealed class LinkMapEntry
    {
        /// <summary>
        /// Creates a link map entry.
        /// </summary>
        /// <param name="name">The symbol name.</param>
        /// <param name="address">The symbol address.</param>
        /// <param name="size">The symbol size in bytes.</param>
        /// <param name="section">The section name.</param>
        /// <param name="provenance">The provenance, for example an object path or <c>image-header</c>.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an argument is empty or size is negative.</exception>
        public LinkMapEntry(string name, ulong address, ulong size, string section, string provenance)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (string.Equals(name, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The symbol name must not be empty.", nameof(name));
            }

            if (section == null)
            {
                throw new ArgumentNullException(nameof(section));
            }

            if (string.Equals(section, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The section name must not be empty.", nameof(section));
            }

            if (provenance == null)
            {
                throw new ArgumentNullException(nameof(provenance));
            }

            if (string.Equals(provenance, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The provenance must not be empty.", nameof(provenance));
            }

            Name = name;
            Address = address;
            Size = size;
            Section = section;
            Provenance = provenance;
        }

        /// <summary>The symbol address.</summary>
        public ulong Address { get; }

        /// <summary>The symbol name.</summary>
        public string Name { get; }

        /// <summary>The provenance.</summary>
        public string Provenance { get; }

        /// <summary>The section name.</summary>
        public string Section { get; }

        /// <summary>The symbol size in bytes.</summary>
        public ulong Size { get; }
    }
}
