// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.PackageScan
{
    /// <summary>One capability or threat a scan reports, with where it was found and a masked evidence snippet.</summary>
    public sealed class ScanFinding
    {
        /// <summary>The most characters an evidence snippet may hold.</summary>
        public const int MaxEvidenceLength = 200;

        /// <summary>Creates a finding without an evidence snippet.</summary>
        /// <param name="ruleId">The id of the rule that reported the finding.</param>
        /// <param name="kind">Whether the finding is a capability or a threat.</param>
        /// <param name="phase">When the code the finding was found in runs.</param>
        /// <param name="packageName">The package the finding belongs to.</param>
        /// <param name="filePath">The file the finding was found in.</param>
        /// <param name="location">The line or member name inside the file.</param>
        /// <param name="message">A plain-language description of the finding.</param>
        public ScanFinding(
            string ruleId,
            FindingKind kind,
            FindingPhase phase,
            string packageName,
            string filePath,
            string location,
            string message)
            : this(ruleId, kind, phase, packageName, filePath, location, string.Empty, message)
        {
        }

        /// <summary>Creates a finding.</summary>
        /// <param name="ruleId">The id of the rule that reported the finding.</param>
        /// <param name="kind">Whether the finding is a capability or a threat.</param>
        /// <param name="phase">When the code the finding was found in runs.</param>
        /// <param name="packageName">The package the finding belongs to.</param>
        /// <param name="filePath">The file the finding was found in.</param>
        /// <param name="location">The line or member name inside the file.</param>
        /// <param name="evidence">The masked snippet of code that triggered the rule, at most 200 characters.</param>
        /// <param name="message">A plain-language description of the finding.</param>
        /// <exception cref="ArgumentException">A required text argument is empty, or the evidence is longer than 200 characters.</exception>
        public ScanFinding(
            string ruleId,
            FindingKind kind,
            FindingPhase phase,
            string packageName,
            string filePath,
            string location,
            string evidence,
            string message)
        {
            if (string.IsNullOrEmpty(ruleId))
            {
                throw new ArgumentException("A scan finding needs a non-empty rule id.", nameof(ruleId));
            }

            if (string.IsNullOrEmpty(packageName))
            {
                throw new ArgumentException("A scan finding needs a non-empty package name.", nameof(packageName));
            }

            if (string.IsNullOrEmpty(filePath))
            {
                throw new ArgumentException("A scan finding needs a non-empty file path.", nameof(filePath));
            }

            if (string.IsNullOrEmpty(message))
            {
                throw new ArgumentException("A scan finding needs a non-empty message.", nameof(message));
            }

            if (evidence.Length > MaxEvidenceLength)
            {
                throw new ArgumentException("The evidence snippet must be at most " + MaxEvidenceLength + " characters.", nameof(evidence));
            }

            RuleId = ruleId;
            Kind = kind;
            Phase = phase;
            PackageName = packageName;
            FilePath = filePath;
            Location = location;
            Evidence = evidence;
            Message = message;
        }

        /// <summary>The masked snippet of code that triggered the rule, at most 200 characters. Empty when there is none.</summary>
        public string Evidence { get; }

        /// <summary>The file the finding was found in.</summary>
        public string FilePath { get; }

        /// <summary>Whether the finding is a capability or a threat.</summary>
        public FindingKind Kind { get; }

        /// <summary>The line or member name inside the file that holds the finding, or empty when it is not known.</summary>
        public string Location { get; }

        /// <summary>A plain-language description of the finding.</summary>
        public string Message { get; }

        /// <summary>The package the finding belongs to.</summary>
        public string PackageName { get; }

        /// <summary>When the code the finding was found in runs.</summary>
        public FindingPhase Phase { get; }

        /// <summary>The id of the rule that reported the finding.</summary>
        public string RuleId { get; }
    }
}
