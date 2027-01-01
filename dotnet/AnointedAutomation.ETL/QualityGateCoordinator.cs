// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>Coordinates pre-load and post-load quality gate streams for a migration run without coupling <see cref="MigrationEngine" /> to the gate types.</summary>
    internal sealed class QualityGateCoordinator
    {
        private readonly QualityGateStream postStream;
        private readonly QualityGateStream preStream;
        private readonly string sourceFingerprint;

        /// <summary>Creates a coordinator for the supplied rules and observed fingerprint.</summary>
        /// <param name="rules">Quality gate rules.</param>
        /// <param name="sourceFingerprint">Observed source fingerprint.</param>
        public QualityGateCoordinator(IReadOnlyList<QualityGateRule> rules, string sourceFingerprint)
        {
            if (rules == null) { throw new ArgumentNullException(nameof(rules)); }
            if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }
            this.sourceFingerprint = sourceFingerprint;
            preStream = new QualityGateStream(rules, sourceFingerprint, QualityGatePhase.PreLoad);
            postStream = new QualityGateStream(rules, sourceFingerprint, QualityGatePhase.PostLoad);
        }

        /// <summary>Gets whether a blocking pre-load finding occurred.</summary>
        public bool HasBlockingFailure { get { return preStream.HasBlockingFailure; } }

        /// <summary>Gets whether all affected rows must be quarantined.</summary>
        public bool QuarantineAll { get { return preStream.QuarantineAll; } }

        /// <summary>Gets the quarantined source ids.</summary>
        public IReadOnlyCollection<string> QuarantinedSourceIds { get { return preStream.QuarantinedSourceIds; } }

        /// <summary>Records a source row into the pre-load stream.</summary>
        /// <param name="record">Source record.</param>
        public void RecordPre(SourceRecord record)
        {
            preStream.Add(record);
        }

        /// <summary>Completes pre-load evaluation.</summary>
        public void CompletePre()
        {
            preStream.Complete();
        }

        /// <summary>Builds the pre-load report.</summary>
        /// <returns>Report.</returns>
        public QualityGateReport BuildPreReport()
        {
            return preStream.BuildReport(QualityGatePhase.PreLoad);
        }

        /// <summary>Records a written target row into the post-load stream.</summary>
        /// <param name="record">Source record carrying the target payload.</param>
        public void RecordPost(SourceRecord record)
        {
            postStream.Add(record);
        }

        /// <summary>Completes post-load evaluation.</summary>
        public void CompletePost()
        {
            postStream.Complete();
        }

        /// <summary>Builds the post-load report.</summary>
        /// <returns>Report.</returns>
        public QualityGateReport BuildPostReport()
        {
            return postStream.BuildReport(QualityGatePhase.PostLoad);
        }

        /// <summary>Builds a blocked run summary from the pre-load findings.</summary>
        /// <param name="plan">Migration plan.</param>
        /// <param name="options">Run options.</param>
        /// <returns>Blocked summary.</returns>
        public RunSummary BuildBlockedSummary(MigrationPlan plan, MigrationRunOptions options)
        {
            QualityGateReport report = BuildPreReport();
            IReadOnlyList<QualityGateFinding> findings = report.Findings;
            List<RowResult> rows = new List<RowResult>();
            for (int i = 0; i < findings.Count; i++)
            {
                QualityGateFinding finding = findings[i];
                rows.Add(new RowResult("quality-gate:" + finding.GateName, null, RowOutcome.Failed, finding.ReasonCode, finding.Message, finding.Evidence));
            }

            if (rows.Count == 0)
            {
                rows.Add(new RowResult("quality-gate", null, RowOutcome.Failed, "quality-gate-blocked", "A quality gate blocked the run.", null));
            }

            RunSummarySpec spec = new RunSummarySpec
            {
                PlanName = plan.Name,
                PlanHash = plan.ComputePlanHash(),
                SourceFingerprint = sourceFingerprint,
                Phase = RunPhase.Validate,
                DryRun = options.DryRun,
                Resumed = false,
                Total = rows.Count,
                Failed = rows.Count,
                Rows = rows,
                MaxBufferedSourceRecords = rows.Count,
                QualityGateReport = report
            };
            return new RunSummary(spec);
        }

        /// <summary>Gets the observed fingerprint.</summary>
        public string SourceFingerprint { get { return sourceFingerprint; } }
    }
}
// Jesus is King ✝️