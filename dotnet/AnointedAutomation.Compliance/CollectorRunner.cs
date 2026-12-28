// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Runs collectors over one checkout and assembles their results into a <see cref="ComplianceRun"/>.
    /// </summary>
    public static class CollectorRunner
    {
        /// <summary>
        /// The rule id of the finding a collector leaves behind when it throws.
        /// </summary>
        public const string CollectorFailedRuleId = "COLLECTOR-FAILED";

        /// <summary>
        /// Runs every collector against the context, in the given order, into a new run.
        /// </summary>
        /// <param name="framework">The framework the run checks.</param>
        /// <param name="toolVersion">The version of the tool producing the run.</param>
        /// <param name="context">The checkout to inspect.</param>
        /// <param name="collectors">The collectors to run, in order.</param>
        /// <returns>The validated run. A collector that throws becomes a Fail control with a <c>COLLECTOR-FAILED</c> finding instead of stopping the run.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="toolVersion"/>, <paramref name="context"/>, <paramref name="collectors"/> or one of its entries is null.</exception>
        /// <exception cref="OperationCanceledException">The context's token was canceled; no partial run is returned.</exception>
        /// <exception cref="ArgumentException">A collector has no <see cref="IComplianceCollector.ControlId"/>; the message names its index.</exception>
        public static ComplianceRun Run(ComplianceFramework framework, string toolVersion, CollectorContext context, IReadOnlyList<IComplianceCollector> collectors)
        {
            if (toolVersion == null)
            {
                throw new ArgumentNullException(nameof(toolVersion));
            }

            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (collectors == null)
            {
                throw new ArgumentNullException(nameof(collectors));
            }

            for (int i = 0; i < collectors.Count; i++)
            {
                IComplianceCollector collector = collectors[i];
                if (collector == null)
                {
                    throw new ArgumentNullException(nameof(collectors), $"The collector at index {i} is null.");
                }

                if (string.IsNullOrWhiteSpace(collector.ControlId))
                {
                    throw new ArgumentException($"The collector at index {i} has no ControlId.", nameof(collectors));
                }
            }

            ComplianceRun run = new ComplianceRun
            {
                framework = framework,
                RootPath = context.RootPath,
                ToolVersion = toolVersion,
                startedAt = DateTimeOffset.UtcNow
            };

            foreach (IComplianceCollector collector in collectors)
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                run.Controls.Add(CollectOne(collector, context));
            }

            // Read after the collectors, so a path a collector's own walk skipped is listed too.
            run.Scope = context.SnapshotScope();

            run.finishedAt = DateTimeOffset.UtcNow;
            run.Validate();
            return run;
        }

        /// <summary>
        /// Runs one collector, turning a throw into a Fail control instead of letting it escape.
        /// </summary>
        /// <param name="collector">The collector to run; its id is already known to be present.</param>
        /// <param name="context">The checkout to inspect.</param>
        /// <returns>The collector's result, or a Fail control describing what it threw.</returns>
        private static ControlResult CollectOne(IComplianceCollector collector, CollectorContext context)
        {
            try
            {
                ControlResult result = collector.Collect(context);
                if (result == null)
                {
                    // The interface promises a result, so a null one is the collector's failure, not the run's.
                    throw new InvalidOperationException($"Collector {collector.ControlId} returned no result.");
                }

                return result;
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex) && !typeof(OperationCanceledException).IsAssignableFrom(ex.GetType()))
            {
                LogMessage.Error($"CollectorRunner: collector {collector.ControlId} threw and was recorded as failed.", ex);

                ControlResult failed = new ControlResult
                {
                    ControlId = collector.ControlId,
                    Title = "The collector did not complete",
                    status = ControlStatus.Fail
                };

                // The remediation and path never carry the exception's own message, which can hold rooted paths; the
                // AuditRunner contract shows only these fields to a caller.
                failed.Findings.Add(new Finding
                {
                    RuleId = CollectorFailedRuleId,
                    Message = ex.Message,
                    Remediation = AuditRunner.DescribeFailure(ex),
                    FilePath = AuditRunner.FailurePath(ex),
                    line = 0,
                    severity = FindingSeverity.Critical
                });

                return failed;
            }
        }
    }
}
