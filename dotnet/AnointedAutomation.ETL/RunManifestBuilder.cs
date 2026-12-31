// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Builds auditable run manifests and portable verification manifests from run results.
    /// <para>Kept separate from <see cref="MigrationEngine"/> so the engine stays focused on execution
    /// while manifest assembly owns the lineage, checksum and artifact-reference types.</para></summary>
    public static class RunManifestBuilder
    {
        private const string TargetSchemaNameHashLabel = "target-schema";

        /// <summary>Builds the stable run id from the plan hash and source fingerprint.</summary>
        public static string BuildRunId(string planHash, string sourceFingerprint)
        {
            if (string.IsNullOrWhiteSpace(planHash)) { throw new ArgumentException("The plan hash must not be empty.", nameof(planHash)); }
            if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }
            return "run:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(planHash + "|" + sourceFingerprint)));
        }

        /// <summary>Builds a versioned run manifest from a completed apply run.</summary>
        public static async Task<RunManifest> BuildManifestAsync(MigrationPlan plan, ISourceAdapter source, ITargetAdapter target, string runId, RunStateRunData runData, VerificationConclusion verificationConclusion, CancellationToken cancellationToken)
        {
            if (plan == null) { throw new ArgumentNullException(nameof(plan)); }
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (target == null) { throw new ArgumentNullException(nameof(target)); }
            if (string.IsNullOrWhiteSpace(runId)) { throw new ArgumentException("The run id must not be empty.", nameof(runId)); }
            if (runData == null) { throw new ArgumentNullException(nameof(runData)); }

            DataSchema sourceSchema = await source.DiscoverSchemaAsync(cancellationToken).ConfigureAwait(false);
            DataSchema targetSchema = await target.DiscoverSchemaAsync(cancellationToken).ConfigureAwait(false);

            ArtifactRef sourceRef = new ArtifactRef(source.Name, ArtifactKind.Table, runData.SourceFingerprint);
            string targetRefDigest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(TargetSchemaNameHashLabel + "|" + plan.TargetSchemaName)));
            ArtifactRef targetRef = new ArtifactRef(target.Name, ArtifactKind.Table, targetRefDigest);

            List<StepCount> stepCounts = new List<StepCount>
            {
                new StepCount("apply", runData.Summary.Total, runData.Summary.Written),
            };
            DispositionTotals disposition = new DispositionTotals(runData.Summary.Written, runData.Summary.Skipped, runData.Summary.Quarantined, runData.Summary.Ambiguous, runData.Summary.Failed, runData.Summary.Unresolved);

            List<JsonObject> checksumRows = CanonicalRows(runData.Rows);
            VerificationMode mode = target.Capabilities.CanReadBack ? VerificationMode.Full : VerificationMode.Sampled;
            CanonicalChecksumResult checksum = new CanonicalChecksumResult(ChecksumScope.TargetRows, CanonicalChecksum.Compute(checksumRows), mode == VerificationMode.Sampled);

            List<LineageEdge> edges = new List<LineageEdge>
            {
                new LineageEdge(sourceRef, targetRef, "writes"),
            };
            List<ArtifactRef> protectedRefs = new List<ArtifactRef> { targetRef };

            RunWatermark watermark = new RunWatermark(DateTimeOffset.UtcNow, null, null, null, runData.Summary.Total);

            return new RunManifest(runId, plan.PlanVersion, runData.PlanHash, sourceRef, targetRef,
                sourceSchema.Fingerprint(), targetSchema.Fingerprint(), null,
                watermark, stepCounts, disposition, checksum, edges, protectedRefs,
                mode, verificationConclusion, Array.Empty<ArtifactChange>());
        }

        /// <summary>Builds a portable verification manifest from an apply run.</summary>
        public static async Task<VerificationManifest?> TryVerifyAsync(MigrationPlan plan, IReadOnlyList<RowResult> rows, ITargetAdapter target, string runId, CancellationToken cancellationToken)
        {
            if (plan == null) { throw new ArgumentNullException(nameof(plan)); }
            if (rows == null) { throw new ArgumentNullException(nameof(rows)); }
            if (target == null) { throw new ArgumentNullException(nameof(target)); }
            if (string.IsNullOrWhiteSpace(runId)) { throw new ArgumentException("The run id must not be empty.", nameof(runId)); }

            if (!target.Capabilities.CanReadBack) { return null; }

            VerificationReport report = await MigrationEngine.VerifyAsync(plan, rows, target, cancellationToken).ConfigureAwait(false);
            string targetRefDigest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(TargetSchemaNameHashLabel + "|" + plan.TargetSchemaName)));
            ArtifactRef targetRef = new ArtifactRef(target.Name, ArtifactKind.Table, targetRefDigest);

            List<JsonObject> checksumRows = CanonicalRows(rows.Where(r => r.Outcome == RowOutcome.Written || r.Outcome == RowOutcome.Skipped).ToList());
            string checksum = CanonicalChecksum.Compute(checksumRows);

            VerificationConclusion conclusion = report.MissingCount == 0 ? VerificationConclusion.Passed : VerificationConclusion.Failed;

            List<ArtifactVerification> verifications = new List<ArtifactVerification>
            {
                new ArtifactVerification(targetRef, CanonicalChecksum.Algorithm, ChecksumScope.TargetRows, checksum, report.MissingCount == 0),
            };
            List<ArtifactChange> changes = new List<ArtifactChange>();
            if (report.MissingCount > 0)
            {
                changes.Add(new ArtifactChange(targetRef, ArtifactChangeType.Missing, DateTimeOffset.UtcNow));
            }

            return new VerificationManifest(runId, plan.ComputePlanHash(), VerificationMode.Full, conclusion,
                verifications, changes, null, report.WrittenCount);
        }

        private static List<JsonObject> CanonicalRows(IReadOnlyList<RowResult> rows)
        {
            List<JsonObject> list = new List<JsonObject>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                RowResult r = rows[i];
                JsonObject o = new JsonObject
                {
                    ["sourceId"] = r.SourceId,
                    ["outcome"] = r.Outcome.ToString(),
                    ["targetKey"] = r.TargetKey == null ? string.Empty : r.TargetKey,
                };
                list.Add(o);
            }
            return list;
        }

        /// <summary>Carries the run data needed to build a manifest.</summary>
        public sealed class RunStateRunData
        {
            /// <summary>Creates run data.</summary>
            /// <param name="summary">The run summary.</param>
            /// <param name="planHash">The stable plan hash.</param>
            /// <param name="sourceFingerprint">The source fingerprint.</param>
            /// <param name="rows">The per-row outcomes.</param>
            public RunStateRunData(RunSummary summary, string planHash, string sourceFingerprint, IReadOnlyList<RowResult> rows)
            {
                if (summary == null) { throw new ArgumentNullException(nameof(summary)); }
                if (string.IsNullOrWhiteSpace(planHash)) { throw new ArgumentException("The plan hash must not be empty.", nameof(planHash)); }
                if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }
                if (rows == null) { throw new ArgumentNullException(nameof(rows)); }

                Summary = summary;
                PlanHash = planHash;
                SourceFingerprint = sourceFingerprint;
                Rows = rows;
            }

            /// <summary>Gets the run summary.</summary>
            public RunSummary Summary { get; }
            /// <summary>Gets the stable plan hash.</summary>
            public string PlanHash { get; }
            /// <summary>Gets the source fingerprint.</summary>
            public string SourceFingerprint { get; }
            /// <summary>Gets the per-row outcomes.</summary>
            public IReadOnlyList<RowResult> Rows { get; }
        }
    }
}
