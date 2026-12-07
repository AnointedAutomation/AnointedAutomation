// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The reference collector: checks that the checkout carries a license file.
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
        /// The file names the collector accepts as a license file.
        /// </summary>
        private static readonly string[] LicenseFileNames = { "LICENSE", "LICENSE.md", "LICENSE.txt" };

        /// <summary>
        /// The stable id of the control: <c>AA-DOC-LICENSE</c>.
        /// </summary>
        public string ControlId => ControlIdentifier;

        /// <summary>
        /// The framework the control belongs to: SOC 2.
        /// </summary>
        public ComplianceFramework Framework => ComplianceFramework.Soc2;

        /// <summary>
        /// Looks for a license file and reports it as evidence, or reports the missing file as a finding.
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

            IReadOnlyList<string> licenseFiles = context.FindFiles(LicenseFileNames);

            ControlResult result = new ControlResult
            {
                ControlId = ControlIdentifier,
                Title = ControlTitle
            };

            if (licenseFiles.Count > 0)
            {
                result.status = ControlStatus.Pass;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "file",
                    Description = "License file",
                    FilePath = licenseFiles[0],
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
            result.HumanEvidenceChecklist.Add("Confirm the license is the intended one.");

            return result;
        }
    }
}
