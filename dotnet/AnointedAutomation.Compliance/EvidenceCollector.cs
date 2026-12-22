// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{
    internal abstract class EvidenceCollector : ControlCollector
    {
        protected static readonly string[] DeletionTokens = { "delete", "purge", "erase", "anonymi", "remove" };

        protected abstract ControlDefinition Definition { get; }

        protected override string Title => Definition.Title;

        /// <summary>
        /// Finds the first source file that deletes personal data by retention.
        /// </summary>
        /// <returns>The file, or null when none was found.</returns>
        protected static ScannedFile? FindRetentionJob(IEnumerable<ScannedFile> files)
        {
            foreach (ScannedFile file in files)
            {
                if (!file.Contains("retention") && !file.Contains("retain"))
                {
                    continue;
                }

                if (DeletionTokens.Any(token => file.Contains(token)))
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Builds a finding at a known file and line.
        /// </summary>
        /// <param name="filePath">The repository relative path of the file.</param>
        /// <param name="line">The one based line, or 0 for the whole file.</param>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <returns>The finding.</returns>
        protected Finding InFile(string filePath, int line, FindingSeverity severity, string message)
        {
            return new Finding
            {
                RuleId = ControlId,
                severity = severity,
                Message = message,
                Remediation = Definition.Remediation,
                FilePath = filePath,
                line = line
            };
        }

        /// <summary>
        /// Marks a control as not applying to this checkout and records why.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="reason">Why the control does not apply.</param>
        protected static void NotApplicable(ControlResult result, string reason)
        {
            result.status = ControlStatus.NotApplicable;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = reason,
                FilePath = null,
                line = 0
            });
        }

        /// <summary>
        /// Marks a control as passing and records the file that proves it.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="description">What the evidence shows.</param>
        /// <param name="filePath">The repository relative path of the file.</param>
        /// <param name="line">The one based line, or 0 for the whole file.</param>
        protected static void Pass(ControlResult result, string description, string filePath, int line)
        {
            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "source",
                Description = description,
                FilePath = filePath,
                line = line
            });
        }

        /// <summary>
        /// Marks a control as passing and records what proves it.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="description">What the evidence shows.</param>
        protected static void Pass(ControlResult result, string description)
        {
            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = description,
                FilePath = null,
                line = 0
            });
        }
    }
}
