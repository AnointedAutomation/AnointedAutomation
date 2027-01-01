// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// A parsed freestanding link map.
    /// </summary>
    public sealed class LinkMap
    {
        /// <summary>
        /// Creates a link map.
        /// </summary>
        /// <param name="objects">The allowed objects.</param>
        /// <param name="entries">The symbol entries.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public LinkMap(IReadOnlyList<LinkMapObject> objects, IReadOnlyList<LinkMapEntry> entries)
        {
            if (objects == null)
            {
                throw new ArgumentNullException(nameof(objects));
            }

            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            Objects = objects;
            Entries = entries;
        }

        /// <summary>The symbol entries.</summary>
        public IReadOnlyList<LinkMapEntry> Entries { get; }

        /// <summary>The allowed objects.</summary>
        public IReadOnlyList<LinkMapObject> Objects { get; }
    }
}
