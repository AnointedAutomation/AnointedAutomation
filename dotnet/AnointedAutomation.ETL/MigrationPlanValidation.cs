// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{

    /// <summary>The result of validating one versioned plan against source and target profiles.</summary>
    public sealed class MigrationPlanValidation
    {
        internal MigrationPlanValidation(string planVersion, string sourceFingerprint, string targetFingerprint, IReadOnlyList<PlanFinding> findings, IReadOnlyList<string> topologicalOrder, IReadOnlyList<string> cycles, IReadOnlyList<string> renamedFields, IReadOnlyList<MigrationDimension> unsupportedDimensions, bool requiresStaging)
        {
            PlanVersion = planVersion;
            SourceFingerprint = sourceFingerprint;
            TargetFingerprint = targetFingerprint;
            Findings = findings;
            TopologicalOrder = topologicalOrder;
            Cycles = cycles;
            RenamedFields = renamedFields;
            UnsupportedDimensions = unsupportedDimensions;
            RequiresStaging = requiresStaging;
            bool valid = true;
            for (int i = 0; i < findings.Count; i++)
            {
                if (findings[i].Severity == PlanFindingSeverity.Error) { valid = false; }
            }

            IsValid = valid;
        }

        /// <summary>Gets the first reference cycle found in the target profile, in edge order, or empty when the profile is acyclic.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<string> Cycles { get; }

        /// <summary>Gets the findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<PlanFinding> Findings { get; }

        /// <summary>Gets whether no finding has error severity.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public bool IsValid { get; }

        /// <summary>Gets the plan version that was validated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string PlanVersion { get; }

        /// <summary>Gets the mappings whose source and target names differ (explicit renames).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public IReadOnlyList<string> RenamedFields { get; }

        /// <summary>Gets whether a cycle needs staging before apply.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public bool RequiresStaging { get; }

        /// <summary>Gets the source schema fingerprint that was validated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string SourceFingerprint { get; }

        /// <summary>Gets the target schema fingerprint that was validated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string TargetFingerprint { get; }

        /// <summary>Gets the deterministic apply order of target objects (parents before children), or empty when a cycle blocks ordering.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<string> TopologicalOrder { get; }

        /// <summary>Gets the dimensions this validation could not fully check; they are reported, never ignored.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<MigrationDimension> UnsupportedDimensions { get; }

        /// <summary>Creates an approval pinned to the validated plan and schema digests.</summary>
        /// <param name="plan">The validated plan.</param>
        /// <returns>The approval.</returns>
        public MigrationPlanApproval CreateApproval(MigrationPlan plan)
        {
            if (plan == null) { throw new ArgumentNullException(nameof(plan)); }
            if (!IsValid) { throw new InvalidOperationException("The plan has blocking findings and cannot be approved."); }
            return new MigrationPlanApproval(PlanVersion, plan.ComputePlanHash(), SourceFingerprint, TargetFingerprint);
        }
    }
}
