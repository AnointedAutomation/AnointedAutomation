// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Reports a control that only a person can prove, such as an incident response plan or a training record, as
    /// <see cref="ControlStatus.NeedsHumanEvidence"/> with a checklist. It also records any file in the checkout that
    /// looks like the document, so the checklist is concrete.
    /// </summary>
    internal sealed class HumanEvidenceCollector : SharedCollector
    {

        /// <summary>
        /// What a person must supply.
        /// </summary>
        private readonly string[] checklist;
        /// <summary>
        /// The tokens that show a document or a configuration already exists.
        /// </summary>
        private readonly string[] evidenceTokens;

        /// <summary>
        /// Creates a human evidence collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        /// <param name="evidenceTokens">The tokens that show a supporting document or configuration exists.</param>
        /// <param name="checklist">What a person must supply.</param>
        public HumanEvidenceCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition, string[] evidenceTokens, string[] checklist)
            : base(scan, definition)
        {
            this.evidenceTokens = evidenceTokens;
            this.checklist = checklist;
        }

        /// <summary>
        /// Reports the control as needing human evidence, records any supporting file and fills the checklist.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            string reason = "A person must supply the document or attestation for this control.";
            foreach (string token in evidenceTokens)
            {
                // Match on word boundaries: the abbreviations SoA, NDA and BAA are short enough that a plain substring
                // search would point a reviewer at a file that only contains "reasonable", "standard" or "bandwidth".
                Regex pattern = new Regex("(?<!\\w)" + Regex.Escape(token) + "(?!\\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));
                ScannedFile? file = null;
                int line = 0;
                foreach (ScannedFile candidate in Scan.Files)
                {
                    Match match = pattern.CheckedMatch(candidate.Text);
                    if (!match.Success)
                    {
                        continue;
                    }

                    file = candidate;
                    line = LineOfMatch(candidate, match.Index);
                    break;
                }

                if (file == null)
                {
                    continue;
                }

                reason = "A file in the checkout mentions '" + token + "', but only a person can confirm the document is current and complete.";
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "document",
                    Description = "The checkout mentions '" + token + "'.",
                    FilePath = file.Path,
                    line = line
                });
                break;
            }

            NeedsHuman(result, reason, checklist);
        }

        /// <summary>
        /// Finds the one based line of a match in a scanned file.
        /// </summary>
        /// <param name="file">The scanned file.</param>
        /// <param name="index">The character index of the match.</param>
        /// <returns>The one based line.</returns>
        private static int LineOfMatch(ScannedFile file, int index)
        {
            int line = 1;
            for (int i = 0; i < index; i++)
            {
                if (file.Text[i] == '\n')
                {
                    line++;
                }
            }

            return line;
        }
    }
}
