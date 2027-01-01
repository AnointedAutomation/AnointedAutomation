// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using AnointedAutomation.Freestanding.Audit;

namespace AnointedAutomation.Freestanding.Linking
{
    /// <summary>
    /// Writes a freestanding link map file.
    /// </summary>
    public static class LinkMapWriter
    {
        /// <summary>
        /// Writes a link map with an allowed-objects header line.
        /// </summary>
        /// <param name="mapPath">The output path.</param>
        /// <param name="objects">The allowed objects.</param>
        /// <param name="entries">The symbol entries.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when mapPath is empty.</exception>
        public static void Write(string mapPath, IReadOnlyList<LinkMapObject> objects, IReadOnlyList<LinkMapEntry> entries)
        {
            if (mapPath == null)
            {
                throw new ArgumentNullException(nameof(mapPath));
            }

            if (string.Equals(mapPath, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The map path must not be empty.", nameof(mapPath));
            }

            if (objects == null)
            {
                throw new ArgumentNullException(nameof(objects));
            }

            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            StringBuilder builder = new StringBuilder();
            builder.Append("# allowed-objects ");
            for (int i = 0; i < objects.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(' ');
                }

                LinkMapObject obj = objects[i];
                builder.Append(obj.File);
                builder.Append('=');
                builder.Append(obj.Sha256);
                builder.Append(':');
                for (int s = 0; s < obj.AllowedSymbols.Count; s++)
                {
                    if (s > 0)
                    {
                        builder.Append(';');
                    }

                    builder.Append(obj.AllowedSymbols[s]);
                }
            }

            builder.AppendLine();
            for (int i = 0; i < entries.Count; i++)
            {
                LinkMapEntry entry = entries[i];
                builder.Append(entry.Name);
                builder.Append('|');
                builder.Append("0x");
                builder.Append(entry.Address.ToString("x", CultureInfo.InvariantCulture));
                builder.Append('|');
                builder.Append("0x");
                builder.Append(entry.Size.ToString("x", CultureInfo.InvariantCulture));
                builder.Append('|');
                builder.Append(entry.Section);
                builder.Append('|');
                builder.Append(entry.Provenance);
                builder.AppendLine();
            }

            File.WriteAllText(mapPath, builder.ToString());
        }
    }
}
