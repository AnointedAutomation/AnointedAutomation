// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The reference collector: checks that the checkout carries a license file at its root.
    /// </summary>
    public sealed class LicenseFilePresenceCollector : IComplianceCollector
    {
        /// <summary>
        /// The id of the control.
        /// </summary>
        public const string ControlIdentifier = "AA-DOC-LICENSE";

        /// <summary>
        /// The title every result of this collector carries.
        /// </summary>
        public const string ControlTitle = "A license file is present";

        /// <summary>
        /// The file names the collector accepts as a license file, each looked up at the repository root.
        /// </summary>
        private static readonly string[] LicenseFileNames = { "LICENSE", "LICENSE.md", "LICENSE.txt" };

        /// <summary>
        /// The stable id of the control: <c>AA-DOC-LICENSE</c>.
        /// </summary>
        public string ControlId => ControlIdentifier;

        /// <summary>
        /// Looks for a license file at the repository root and reports it as evidence, or reports the missing file as a
        /// finding.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <returns>A Pass with the license file as evidence, or a Fail with a High finding and a human checklist.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        public ControlResult Collect(CollectorContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            string licenseFile = string.Empty;
            foreach (string candidate in LicenseFileNames)
            {
                string actualPath;
                if (context.TryFindFile(candidate, out actualPath))
                {
                    licenseFile = actualPath;
                    break;
                }
            }

            ControlResult result = new ControlResult
            {
                ControlId = ControlIdentifier,
                Title = ControlTitle
            };

            if (licenseFile.Length > 0)
            {
                result.status = ControlStatus.Pass;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "file",
                    Description = "License file",
                    FilePath = licenseFile,
                    line = 0
                });

                return result;
            }

            result.status = ControlStatus.Fail;
            result.Findings.Add(new Finding
            {
                RuleId = ControlIdentifier,
                severity = FindingSeverity.High,
                Message = "No LICENSE file was found at the repository root.",
                Remediation = "Add a LICENSE file.",
                FilePath = string.Empty,
                line = 0
            });
            result.HumanEvidenceChecklist.Add("Choose a license and add it at the repository root.");

            return result;
        }
    }
}
