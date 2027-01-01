// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Quality-gate evaluation helpers that compose with <see cref="MigrationEngine"/> without duplicating it.</summary>
    public static class MigrationQualityExtensions
    {
        /// <summary>Evaluates pre-load quality gates against the source in one streaming pass. Does not write to target.</summary>
        /// <param name="plan">Plan (used for context only).</param>
        /// <param name="source">Source adapter.</param>
        /// <param name="rules">Declarative gate rules.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Gate report.</returns>
        public static async Task<QualityGateReport> EvaluatePreLoadAsync(MigrationPlan plan, ISourceAdapter source, IReadOnlyList<QualityGateRule> rules, CancellationToken cancellationToken)
        {
            if (plan == null) { throw new ArgumentNullException(nameof(plan)); }
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (rules == null) { throw new ArgumentNullException(nameof(rules)); }
            string fingerprint = await source.GetFingerprintAsync(cancellationToken).ConfigureAwait(false);
            return await QualityGateEvaluator.EvaluateAsync(rules, source, QualityGatePhase.PreLoad, fingerprint, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Runs migration with pre-load quality gates evaluated in the engine index pass and post-load quality gates
        /// evaluated after writes over the written and skipped target rows. Blocking pre-load findings return a blocked
        /// summary with the observed fingerprint and prevent target writes. Quarantine findings mark affected rows as
        /// <see cref="RowOutcome.Quarantined"/> and write only unaffected rows. Post-load findings are reported as a
        /// post-load finding without rollback.
        /// </summary>
        /// <param name="engine">Engine.</param>
        /// <param name="plan">Plan.</param>
        /// <param name="source">Source.</param>
        /// <param name="target">Target.</param>
        /// <param name="options">Run options.</param>
        /// <param name="rules">Quality gate rules.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Run summary. No target writes occur when a blocking gate fails.</returns>
        public static Task<RunSummary> RunWithQualityGatesAsync(MigrationEngine engine, MigrationPlan plan, ISourceAdapter source, ITargetAdapter target, MigrationRunOptions options, IReadOnlyList<QualityGateRule> rules, CancellationToken cancellationToken)
        {
            if (engine == null) { throw new ArgumentNullException(nameof(engine)); }
            if (plan == null) { throw new ArgumentNullException(nameof(plan)); }
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (target == null) { throw new ArgumentNullException(nameof(target)); }
            if (options == null) { throw new ArgumentNullException(nameof(options)); }
            if (rules == null) { throw new ArgumentNullException(nameof(rules)); }
            MigrationRunOptions gateOptions = new MigrationRunOptions(options.DryRun, options.AllowResume, options.ExpectedSourceFingerprint, options.ExpectedPlanHash, rules);
            return engine.RunAsync(plan, source, target, gateOptions, cancellationToken);
        }
    }
}
