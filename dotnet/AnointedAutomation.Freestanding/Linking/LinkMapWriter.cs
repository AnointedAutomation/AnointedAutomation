// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.Freestanding.Linking
{
    /// <summary>
    /// Writes the link map and symbol JSON outputs.
    /// </summary>
    internal static class LinkMapWriter
    {
        public static void WriteMap(string path, List<LinkSymbol> symbols)
        {
            if (path == null)
            {
                throw new ArgumentNullException("path");
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < symbols.Count; i++)
            {
                LinkSymbol symbol = symbols[i];
                builder.Append("0x");
                builder.Append(symbol.Address.ToString("x16", CultureInfo.InvariantCulture));
                builder.Append(' ');
                builder.Append("0x");
                builder.Append(symbol.Size.ToString("x8", CultureInfo.InvariantCulture));
                builder.Append(' ');
                builder.Append(symbol.Section);
                builder.Append(' ');
                builder.Append(symbol.Name);
                builder.Append(' ');
                builder.Append(symbol.Provenance);
                builder.Append('\n');
            }

            File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
        }

        public static void WriteJson(string path, List<LinkSymbol> symbols)
        {
            if (path == null)
            {
                throw new ArgumentNullException("path");
            }

            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    writer.WriteStartArray();
                    for (int i = 0; i < symbols.Count; i++)
                    {
                        LinkSymbol symbol = symbols[i];
                        writer.WriteStartObject();
                        writer.WriteString("name", symbol.Name);
                        writer.WriteString("address", "0x" + symbol.Address.ToString("x16", CultureInfo.InvariantCulture));
                        writer.WriteString("size", "0x" + symbol.Size.ToString("x8", CultureInfo.InvariantCulture));
                        writer.WriteString("section", symbol.Section);
                        writer.WriteString("provenance", symbol.Provenance);
                        writer.WriteEndObject();
                    }

                    writer.WriteEndArray();
                }

                File.WriteAllBytes(path, stream.ToArray());
            }
        }
    }
}
