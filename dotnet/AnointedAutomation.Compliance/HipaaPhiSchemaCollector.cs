// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails when a schema or model declares a PHI field without a protection marker, and passes when it protects them.
    /// </summary>
    internal sealed class HipaaPhiSchemaCollector : SharedCollector
    {

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaPhiSchemaCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports every unprotected PHI field, passes when the declared fields are protected and is not applicable
        /// when no PHI field is declared.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? protectedFile = null;
            int protectedLine = 0;
            string? protectionToken = null;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                CheckFields(file, result, ref protectedFile, ref protectedLine, ref protectionToken);
            }

            if (result.Findings.Count > 0)
            {
                return;
            }

            if (protectedFile == null || protectedLine == 0 || protectionToken == null)
            {
                NotApplicable(result, "The checkout declares no PHI field in a schema or model, so PHI schema protection does not apply to its code.");
                return;
            }

            Pass(
                result,
                "A schema or model declares its PHI fields with a protection marker ('" + protectionToken + "').",
                protectedFile.Path,
                protectedLine);
        }

        private void CheckFields(ScannedFile file, ControlResult result, ref ScannedFile? protectedFile, ref int protectedLine, ref string? protectionToken)
        {
            string? fileToken = FirstTokenIn(file, HipaaPracticeMarkers.FieldProtectionTokens);
            string[] lines = file.Text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (HipaaPracticeMarkers.IsComment(lines[i]) || !DeclaresPhi(lines[i]))
                {
                    continue;
                }

                if (fileToken != null)
                {
                    if (protectedFile == null)
                    {
                        protectedFile = file;
                        protectedLine = i + 1;
                        protectionToken = fileToken;
                    }

                    continue;
                }

                if (result.Findings.Count < MaxFindings)
                {
                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.High,
                        "A schema or model declares a PHI field with no protection marker, so nothing shows the field is encrypted, masked or excluded from logs."));
                }
            }
        }

        /// <summary>
        /// Tells whether a line declares a PHI field, so a comment or a method name is not a declaration.
        /// </summary>
        /// <param name="line">The line to inspect.</param>
        /// <returns>True when the line is a declaration shape.</returns>
        private static bool DeclaresPhi(string line)
        {
            if (!HipaaPracticeMarkers.PhiField.CheckedIsMatch(line))
            {
                return false;
            }

            return line.Contains("{ get", StringComparison.OrdinalIgnoreCase)
                || line.Contains("{get", StringComparison.OrdinalIgnoreCase)
                || line.Contains("varchar", StringComparison.OrdinalIgnoreCase)
                || line.Contains("column", StringComparison.OrdinalIgnoreCase)
                || HipaaPracticeMarkers.PhiJsonProperty.CheckedIsMatch(line);
        }

    }
}
