// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// Builds a <see cref="ReportField"/> for the template loader, validating the source path and the transform without
    /// throwing first, so a bad template fails at load with a format error that names the field and the file position.
    /// </summary>
    internal static class TemplateBuilder
    {
        internal static ReportField BuildField(
            string sectionId,
            string id,
            string label,
            string? source,
            string? bankTag,
            string? transform,
            bool required,
            Limit? limit,
            int line,
            int column)
        {
            if (source != null)
            {
                DataPath? path;
                string? error;
                if (!DataPath.TryParse(source, out path, out error))
                {
                    throw new GrantKitFormatException(
                        "The source path of the field '" + id + "' is not valid: " + error,
                        id,
                        line,
                        column);
                }
            }
            if (transform != null)
            {
                TransformSpec? spec;
                string? error;
                if (!TransformRegistry.TryParse(transform, out spec, out error))
                {
                    throw new GrantKitFormatException(
                        "The transform of the field '" + id + "' is not valid: " + error,
                        id,
                        line,
                        column);
                }
            }
            return new ReportField(sectionId, id, label, source, bankTag, transform, required, limit);
        }

        internal static GrantKitFormatException Format(string message, string path, int line, int column)
        {
            return new GrantKitFormatException(
                message + " (line " + line.ToString(CultureInfo.InvariantCulture)
                + ", column " + column.ToString(CultureInfo.InvariantCulture) + ")",
                path,
                line,
                column);
        }
    }
}
