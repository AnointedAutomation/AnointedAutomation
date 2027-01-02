// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{

    /// <summary>Approval of one plan against fixed source and target schema fingerprints.</summary>
    public sealed class MigrationPlanApproval
    {
        internal MigrationPlanApproval(string planVersion, string planHash, string sourceFingerprint, string targetFingerprint)
        {
            PlanVersion = planVersion;
            PlanHash = planHash;
            SourceFingerprint = sourceFingerprint;
            TargetFingerprint = targetFingerprint;
        }

        /// <summary>Gets the plan hash that was approved.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string PlanHash { get; }

        /// <summary>Gets the plan version that was approved.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string PlanVersion { get; }

        /// <summary>Gets the source schema fingerprint that was approved.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string SourceFingerprint { get; }

        /// <summary>Gets the target schema fingerprint that was approved.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string TargetFingerprint { get; }

        /// <summary>Returns true only when the plan and both schema profiles still match the approved digests.</summary>
        /// <param name="plan">The plan to check.</param>
        /// <param name="source">The current source profile.</param>
        /// <param name="target">The current target profile.</param>
        /// <returns>True when the approval is still valid.</returns>
        public bool IsCurrentFor(MigrationPlan plan, SchemaProfile source, SchemaProfile target)
        {
            if (plan == null) { throw new ArgumentNullException(nameof(plan)); }
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (target == null) { throw new ArgumentNullException(nameof(target)); }
            return string.Equals(PlanVersion, plan.PlanVersion, StringComparison.Ordinal)
                && string.Equals(PlanHash, plan.ComputePlanHash(), StringComparison.Ordinal)
                && string.Equals(SourceFingerprint, source.Fingerprint(), StringComparison.Ordinal)
                && string.Equals(TargetFingerprint, target.Fingerprint(), StringComparison.Ordinal);
        }
    }
}
