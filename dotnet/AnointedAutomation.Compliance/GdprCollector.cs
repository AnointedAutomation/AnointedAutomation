// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The base of every GDPR control collector: it owns the scan, stamps the catalog title on the result and offers the
    /// little helpers each control repeats.
    /// </summary>
    internal abstract class GdprCollector : EvidenceCollector
    {

        /// <summary>
        /// The directory names that hold test harnesses rather than production source.
        /// </summary>
        private static readonly string[] TestDirectoryNames = { "test", "tests", "testdata", "__tests__", "spec", "specs" };
        /// <summary>
        /// Creates a collector over one scan.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        protected GdprCollector(GdprProjectScan scan)
        {
            Scan = scan;
        }

        /// <summary>
        /// The stable id of the control, which is also its rule id.
        /// </summary>
        public abstract override string ControlId { get; }

        /// <summary>
        /// The catalog definition of the control.
        /// </summary>
        protected override GdprControlDefinition Definition
        {
            get
            {
                GdprControlDefinition? definition = GdprControlCatalog.Find(ControlId);
                if (definition == null)
                {
                    throw new InvalidOperationException($"Control {ControlId} is not in the GDPR catalog.");
                }

                return definition;
            }
        }

        /// <summary>
        /// The checkout scan.
        /// </summary>
        protected GdprProjectScan Scan { get; }

        /// <summary>
        /// Builds a finding at the first file and line that carries a token, or with no location when no file does.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <param name="token">The token to locate, or null.</param>
        /// <returns>The finding.</returns>
        protected Finding At(FindingSeverity severity, string message, string? token)
        {
            return Scan.FindingAt(ControlId, severity, message, Definition.Remediation, token);
        }

        /// <summary>
        /// Builds a finding at the first personal data field in production source, so a missing capability still points
        /// at the code that should have it and never at a test harness.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <returns>The finding.</returns>
        protected Finding AtFirstPersonalData(FindingSeverity severity, string message)
        {
            DetectedField? field = Scan.DetectedFields.FirstOrDefault(field =>
                !IsTestSource(field.FilePath));
            if (field != null)
            {
                return InFile(field.FilePath, field.line, severity, message);
            }

            ScannedFile? file = Scan.CodeFiles().FirstOrDefault(file =>
                !IsTestSource(file.Path));
            if (file != null)
            {
                return InFile(file.Path, 1, severity, message);
            }

            return At(severity, message, null);
        }

        /// <summary>
        /// Lists the personal data kinds the scan detected, in scan order.
        /// </summary>
        /// <returns>The field names, or an empty string when none was found.</returns>
        protected string DetectedFieldNames()
        {
            List<string> names = new List<string>();
            foreach (DetectedField field in Scan.DetectedFields)
            {
                names.Add(field.Name);
            }

            return names.Count == 0 ? string.Empty : string.Join(", ", names);
        }

        /// <summary>
        /// Marks a control as needing a document or attestation a person must supply.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected static void NeedsHuman(ControlResult result)
        {
            result.status = ControlStatus.NeedsHumanEvidence;
        }

        /// <summary>
        /// Tells whether a path holds test code, which never anchors a checkout-wide finding: a test harness is not the
        /// production code that has to gain the missing capability.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when a directory of the path is named for tests or a project ends in <c>.Tests</c>.</returns>
        private static bool IsTestSource(string path)
        {
            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length - 1; i++)
            {
                string name = segments[i].ToLowerInvariant();
                if (TestDirectoryNames.Any(test => string.Equals(name, test, StringComparison.Ordinal)))
                {
                    return true;
                }

                if (name.EndsWith(".tests", StringComparison.Ordinal) || name.EndsWith(".test", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
