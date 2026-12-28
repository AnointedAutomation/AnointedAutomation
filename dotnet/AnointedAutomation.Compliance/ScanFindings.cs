// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    internal abstract class ProjectScan
    {
        public Finding FindingAt(string ruleId, FindingSeverity severity, string message, string remediation, string? token)
        {
            return ScanFindings.FindingAt(FirstFileContaining, ruleId, severity, message, remediation, token);
        }

        public abstract ScannedFile? FirstFileContaining(string token);
    }

    internal static class ScanFindings
    {
        internal static Finding FindingAt(Func<string, ScannedFile?> firstFile, string ruleId, FindingSeverity severity, string message, string remediation, string? token)
        {
            Finding finding = new Finding
            {
                RuleId = ruleId,
                severity = severity,
                Message = message,
                Remediation = remediation,
                FilePath = string.Empty,
                line = 0
            };

            if (token != null)
            {
                ScannedFile? file = firstFile(token);
                if (file != null)
                {
                    finding.FilePath = file.Path;
                    finding.line = file.LineOf(token);
                }
            }

            return finding;
        }

        internal static List<ScannedFile> LoadFiles(CollectorContext context, string[] extensions)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            List<ScannedFile> files = new List<ScannedFile>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string path in context.FindFilesWithExtensions(extensions))
            {
                if (!seen.Add(path))
                {
                    continue;
                }

                if (seen.Count > context.Options.MaxScannedFiles)
                {
                    throw ScanLimit.Exceeded(context);
                }

                if (context.IsScannable(path))
                {
                    files.Add(new ScannedFile(path, context));
                }
            }
            return files;
        }

    }
}
