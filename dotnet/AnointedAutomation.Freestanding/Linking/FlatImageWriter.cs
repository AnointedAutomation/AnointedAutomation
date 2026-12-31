// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;

namespace AnointedAutomation.Freestanding.Linking
{
    /// <summary>
    /// Writes the flat load image from ImageBase to the end of .data.
    /// </summary>
    internal static class FlatImageWriter
    {
        public static void Write(string path, ulong imageBase, List<SectionLayout> sections)
        {
            if (path == null)
            {
                throw new ArgumentNullException("path");
            }

            SectionLayout boot = FindSection(sections, ".boot");
            SectionLayout text = FindSection(sections, ".text");
            SectionLayout rodata = FindSection(sections, ".rodata");
            SectionLayout data = FindSection(sections, ".data");

            ulong start = imageBase;
            ulong end = data.VirtualAddress + (ulong)data.Size;
            if (end < start)
            {
                throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.UnsupportedObject, "Flat image end is before image base."));
            }

            int length = checked((int)(end - start));
            byte[] image = new byte[length];
            CopySection(image, start, boot);
            CopySection(image, start, text);
            CopySection(image, start, rodata);
            CopySection(image, start, data);
            File.WriteAllBytes(path, image);
        }

        private static void CopySection(byte[] image, ulong imageBase, SectionLayout section)
        {
            if (section.Size == 0)
            {
                return;
            }

            int offset = checked((int)(section.VirtualAddress - imageBase));
            for (int i = 0; i < section.Bytes.Count; i++)
            {
                image[offset + i] = section.Bytes[i];
            }
        }

        private static SectionLayout FindSection(List<SectionLayout> sections, string name)
        {
            for (int i = 0; i < sections.Count; i++)
            {
                if (string.Equals(sections[i].Name, name, StringComparison.Ordinal))
                {
                    return sections[i];
                }
            }

            throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.UnsupportedObject, "Missing section '" + name + "'."));
        }
    }
}
