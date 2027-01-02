// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO
{

    /// <summary>
    /// A set of findings with a 0-100 score. Errors cost 25 points, warnings 8 and info 1, so the score never reaches
    /// zero by accumulation alone; callers decide what a passing score is.
    /// </summary>
    public sealed class SeoReport
    {
        private readonly List<SeoFinding> _findings;

        /// <summary>Creates a report from findings.</summary>
        /// <param name="findings">The findings. A null list is treated as empty.</param>
        public SeoReport(IEnumerable<SeoFinding>? findings = null)
        {
            _findings = findings == null ? new List<SeoFinding>() : new List<SeoFinding>(findings);
        }

        /// <summary>Number of error findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int ErrorCount { get { return Count(SeoSeverity.Error); } }

        /// <summary>Every finding, in insertion order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<SeoFinding> Findings { get { return _findings; } }

        /// <summary>Number of info findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int InfoCount { get { return Count(SeoSeverity.Info); } }

        /// <summary>True when no finding has <see cref="SeoSeverity.Error"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Passed { get { return ErrorCount == 0; } }

        /// <summary>0-100 score: 100 minus 25 per error, 8 per warning and 1 per info, floored at 0.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int Score
        {
            get
            {
                int score = 100 - (ErrorCount * 25) - (WarningCount * 8) - (InfoCount * 1);
                return score < 0 ? 0 : score;
            }
        }

        /// <summary>Number of warning findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int WarningCount { get { return Count(SeoSeverity.Warning); } }

        /// <summary>Adds one finding to the report.</summary>
        /// <param name="finding">The finding to add.</param>
        /// <exception cref="ArgumentNullException"><paramref name="finding"/> is null.</exception>
        public void Add(SeoFinding finding)
        {
            if (finding == null)
            {
                throw new ArgumentNullException(nameof(finding));
            }
            _findings.Add(finding);
        }

        /// <summary>Adds every finding of another report.</summary>
        /// <param name="report">The report to merge. A null report is ignored.</param>
        public void AddRange(SeoReport? report)
        {
            if (report == null)
            {
                return;
            }
            _findings.AddRange(report._findings);
        }

        /// <summary>Counts findings of one severity.</summary>
        /// <param name="severity">The severity to count.</param>
        /// <returns>The number of findings with that severity.</returns>
        public int Count(SeoSeverity severity)
        {
            int count = 0;
            for (int i = 0; i < _findings.Count; i++)
            {
                if (_findings[i].Severity == severity)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
