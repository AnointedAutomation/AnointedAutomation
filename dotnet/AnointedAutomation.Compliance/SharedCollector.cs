// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The base of every shared evidence collector: it owns the scan, stamps the catalog title on the result and offers
    /// the little helpers each control repeats.
    /// </summary>
    internal abstract class SharedCollector : EvidenceCollector
    {
        /// <summary>
        /// Creates a collector over one shared scan.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition of the control.</param>
        protected SharedCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
        {
            Scan = scan;
            Definition = definition;
        }

        /// <summary>
        /// The stable id of the control, which is also its rule id.
        /// </summary>
        public override string ControlId => Definition.Id;

        /// <summary>
        /// The catalog definition of the control.
        /// </summary>
        protected override FrameworkControlDefinition Definition { get; }

        /// <summary>
        /// The checkout scan.
        /// </summary>
        protected SharedEvidenceScan Scan { get; }

        /// <summary>
        /// Builds a finding at the first source or configuration file that carries a token, or with no location when no
        /// file does.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <param name="token">The token to locate, or null.</param>
        /// <returns>The finding.</returns>
        protected Finding At(FindingSeverity severity, string message, string? token = null)
        {
            return Scan.FindingAt(ControlId, severity, message, Definition.Remediation, token);
        }

        /// <summary>
        /// Builds a finding at the first source file, or with no location when the checkout holds no source file.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <returns>The finding.</returns>
        protected Finding AtFirstSource(FindingSeverity severity, string message)
        {
            ScannedFile? file = FirstSourceFile();
            if (file == null)
            {
                return At(severity, message);
            }

            return InFile(file.Path, 1, severity, message);
        }

        /// <summary>
        /// Marks a control as failing with one finding.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="finding">The finding that explains the failure.</param>
        protected static void Fail(ControlResult result, Finding finding)
        {
            result.status = ControlStatus.Fail;
            result.Findings.Add(finding);
        }

        /// <summary>
        /// Finds the first source or configuration file that contains one of the tokens.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <param name="token">The token found in the file, or null.</param>
        /// <returns>The file, or null when no source or configuration file contains a token.</returns>
        protected ScannedFile? FirstCodeOrConfigWith(string[] tokens, out string? token)
        {
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                token = FirstTokenIn(file, tokens);
                if (token != null)
                {
                    return file;
                }
            }

            token = null;
            return null;
        }

        /// <summary>
        /// Finds the first file of any kind that contains one of the tokens.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <param name="token">The token found in the file, or null.</param>
        /// <returns>The file, or null when no file contains a token.</returns>
        protected ScannedFile? FirstFileWith(string[] tokens, out string? token)
        {
            foreach (ScannedFile file in Scan.Files)
            {
                token = FirstTokenIn(file, tokens);
                if (token != null)
                {
                    return file;
                }
            }

            token = null;
            return null;
        }

        /// <summary>
        /// Finds the first source or configuration file that is not a test harness and contains one of the tokens, so a
        /// fixture or a test helper never stands in for product behaviour.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <param name="token">The token found in the file, or null.</param>
        /// <returns>The file, or null when no such file contains a token.</returns>
        protected ScannedFile? FirstNonTestCodeOrConfigWith(string[] tokens, out string? token)
        {
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                token = FirstTokenIn(file, tokens);
                if (token != null)
                {
                    return file;
                }
            }

            token = null;
            return null;
        }

        /// <summary>
        /// Finds the first source file, so a missing control still points at the code that should provide it.
        /// </summary>
        /// <returns>The file, or null when the checkout holds no source file.</returns>
        protected ScannedFile? FirstSourceFile()
        {
            return Scan.CodeFiles().FirstOrDefault();
        }

        /// <summary>
        /// Finds the first token a file contains, ignoring case.
        /// </summary>
        /// <param name="file">The file to search.</param>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>The token, or null when none occurs.</returns>
        protected static string? FirstTokenIn(ScannedFile file, string[] tokens)
        {
            return tokens.FirstOrDefault(token => file.Contains(token));
        }

        protected static bool IsCodeComment(string line)
        {
            string trimmed = line.Trim();
            return trimmed.StartsWith("//", StringComparison.Ordinal)
                || trimmed.StartsWith("#", StringComparison.Ordinal)
                || trimmed.StartsWith("*", StringComparison.Ordinal);
        }

        protected static bool IsComment(string line)
        {
            return IsCodeComment(line) || line.Trim().StartsWith("<!--", StringComparison.Ordinal);
        }

        /// <summary>
        /// Tells whether a path holds test code, which is a harness rather than product behaviour: a test that asserts a
        /// throw should never have to write the product log, and a test fixture may write the very pattern the check
        /// prohibits. A directory named for tests, or a project whose name ends in <c>.Tests</c>, is one.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when the path is test code.</returns>
        protected static bool IsTestSource(string path)
        {
            return TestSourcePath.IsTestSource(path);
        }

        /// <summary>
        /// Marks a control as needing a document or attestation a person must supply, and records why.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="reason">What the checkout did or did not show.</param>
        /// <param name="checklist">What a person must supply.</param>
        protected static void NeedsHuman(ControlResult result, string reason, params string[] checklist)
        {
            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = reason,
                FilePath = null,
                line = 0
            });

            foreach (string item in checklist)
            {
                result.HumanEvidenceChecklist.Add(item);
            }
        }

        /// <summary>
        /// Marks a control as partially meeting the requirement with one finding.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="finding">The finding that explains the gap.</param>
        protected static void Partial(ControlResult result, Finding finding)
        {
            result.status = ControlStatus.Partial;
            result.Findings.Add(finding);
        }
    }
}
