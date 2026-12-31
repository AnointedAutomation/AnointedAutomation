// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>How a verification was performed.</summary>
    public enum VerificationMode
    {
        /// <summary>The mode was not determined.</summary>
        Unknown = 0,
        /// <summary>Every applicable row/artifact was checked.</summary>
        Full = 1,
        /// <summary>Only a bounded sample was checked; the result is approximate, not full proof.</summary>
        Sampled = 2,
    }

    /// <summary>The conclusion of a verification.</summary>
    public enum VerificationConclusion
    {
        /// <summary>The conclusion was not determined.</summary>
        Unknown = 0,
        /// <summary>All checked artifacts matched their expected digests.</summary>
        Passed = 1,
        /// <summary>At least one checked artifact was missing or changed.</summary>
        Failed = 2,
        /// <summary>Verification could not be completed (for example sampled evidence or no readback).</summary>
        Inconclusive = 3,
    }

    /// <summary>The scope a canonical checksum covers.</summary>
    public enum ChecksumScope
    {
        /// <summary>The scope was not determined.</summary>
        Unknown = 0,
        /// <summary>The checksum covers the full source row set.</summary>
        SourceRows = 1,
        /// <summary>The checksum covers the full target row set.</summary>
        TargetRows = 2,
        /// <summary>The checksum covers the manifest itself.</summary>
        Manifest = 3,
        /// <summary>The checksum covers only sampled evidence.</summary>
        SampledEvidence = 4,
    }

    /// <summary>The kind of change detected on a lineage artifact.</summary>
    public enum ArtifactChangeType
    {
        /// <summary>The change type was not determined.</summary>
        Unknown = 0,
        /// <summary>An expected artifact is missing.</summary>
        Missing = 1,
        /// <summary>An artifact digest differs from the expected digest.</summary>
        Changed = 2,
    }

    /// <summary>The kind of a lineage or artifact reference.</summary>
    public enum ArtifactKind
    {
        /// <summary>The kind was not determined.</summary>
        Unknown = 0,
        /// <summary>A database table or collection.</summary>
        Table = 1,
        /// <summary>A local file.</summary>
        File = 2,
        ///<summary>A SaaS or provider collection/resource.</summary>
        Collection = 3,
        /// <summary>A migration plan file.</summary>
        Plan = 4,
        /// <summary>A run or verification manifest file.</summary>
        Manifest = 5,
    }

    /// <summary>A safe, secret-free reference to a dataset or artifact.
    /// <para>The <see cref="Ref"/> is a stable fingerprint or location key. It is never a DSN,
    /// connection string, credential, or raw business value.</para></summary>
    public sealed class ArtifactRef
    {
        /// <summary>Creates an artifact reference.</summary>
        /// <param name="name">Human-friendly artifact name.</param>
        /// <param name="kind">The artifact kind.</param>
        /// <param name="reference">Stable reference/fingerprint; never a secret or DSN.</param>
        /// <param name="locationHint">Optional safe location hint (no secrets).</param>
        public ArtifactRef(string name, ArtifactKind kind, string reference, string? locationHint = null)
        {
            if (string.IsNullOrWhiteSpace(name)) { throw new ArgumentException("The artifact name must not be empty.", nameof(name)); }
            if (kind == ArtifactKind.Unknown) { throw new ArgumentException("The artifact kind must be specified for '" + name + "'.", nameof(kind)); }
            if (string.IsNullOrWhiteSpace(reference)) { throw new ArgumentException("The artifact reference must not be empty.", nameof(reference)); }

            Name = name;
            Kind = kind;
            Ref = reference;
            LocationHint = locationHint;
        }

        /// <summary>Gets the artifact name.</summary>
        public string Name { get; }
        /// <summary>Gets the artifact kind.</summary>
        public ArtifactKind Kind { get; }
        /// <summary>Gets the stable reference/fingerprint (never a secret or DSN).</summary>
        public string Ref { get; }
        /// <summary>Gets an optional safe location hint, or null.</summary>
        public string? LocationHint { get; }

        /// <summary>Returns a stable fingerprint for this reference.</summary>
        public string Fingerprint()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Name);
            sb.Append('|');
            sb.Append((int)Kind);
            sb.Append('|');
            sb.Append(Ref);
            if (!string.IsNullOrEmpty(LocationHint))
            {
                sb.Append('|');
                sb.Append(LocationHint);
            }
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
        }
    }

    /// <summary>One dependency edge in a dataset lineage graph.</summary>
    public sealed class LineageEdge
    {
        /// <summary>Creates a lineage edge.</summary>
        /// <param name="from">The source artifact reference.</param>
        /// <param name="to">The target artifact reference.</param>
        /// <param name="relationship">The relationship (for example "reads", "writes", "derives-from").</param>
        public LineageEdge(ArtifactRef from, ArtifactRef to, string relationship)
        {
            if (from == null) { throw new ArgumentNullException(nameof(from)); }
            if (to == null) { throw new ArgumentNullException(nameof(to)); }
            if (string.IsNullOrWhiteSpace(relationship)) { throw new ArgumentException("The relationship must not be empty.", nameof(relationship)); }

            From = from;
            To = to;
            Relationship = relationship;
        }

        /// <summary>Gets the source artifact.</summary>
        public ArtifactRef From { get; }
        /// <summary>Gets the target artifact.</summary>
        public ArtifactRef To { get; }
        /// <summary>Gets the relationship.</summary>
        public string Relationship { get; }
    }

    /// <summary>Exact input/output row count for one pipeline step.</summary>
    public sealed class StepCount
    {
        /// <summary>Creates a step count.</summary>
        /// <param name="stepName">The step name.</param>
        /// <param name="inputCount">Input row count.</param>
        /// <param name="outputCount">Output row count.</param>
        public StepCount(string stepName, int inputCount, int outputCount)
        {
            if (string.IsNullOrWhiteSpace(stepName)) { throw new ArgumentException("The step name must not be empty.", nameof(stepName)); }
            if (inputCount < 0 || outputCount < 0) { throw new ArgumentOutOfRangeException(nameof(inputCount), "Step counts must not be negative."); }

            StepName = stepName;
            InputCount = inputCount;
            OutputCount = outputCount;
        }

        /// <summary>Gets the step name.</summary>
        public string StepName { get; }
        /// <summary>Gets the input row count.</summary>
        public int InputCount { get; }
        /// <summary>Gets the output row count.</summary>
        public int OutputCount { get; }
    }

    /// <summary>Disposition totals for a run; every source row is accounted for exactly once.</summary>
    public sealed class DispositionTotals
    {
        /// <summary>Creates disposition totals.</summary>
        public DispositionTotals(int written, int skipped, int quarantined, int ambiguous, int failed, int unresolved)
        {
            if (written < 0 || skipped < 0 || quarantined < 0 || ambiguous < 0 || failed < 0 || unresolved < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(written), "Disposition counts must not be negative.");
            }

            Written = written;
            Skipped = skipped;
            Quarantined = quarantined;
            Ambiguous = ambiguous;
            Failed = failed;
            Unresolved = unresolved;
            Total = written + skipped + quarantined + ambiguous + failed + unresolved;
        }

        /// <summary>Gets written rows.</summary>
        public int Written { get; }
        /// <summary>Gets skipped rows.</summary>
        public int Skipped { get; }
        /// <summary>Gets quarantined rows.</summary>
        public int Quarantined { get; }
        /// <summary>Gets ambiguous rows.</summary>
        public int Ambiguous { get; }
        /// <summary>Gets failed rows.</summary>
        public int Failed { get; }
        /// <summary>Gets unresolved rows.</summary>
        public int Unresolved { get; }
        /// <summary>Gets the total accounted rows.</summary>
        public int Total { get; }

        /// <summary>True when the dispositions account for every row exactly once (always true by construction).</summary>
        public bool Reconciles()
        {
            return Written + Skipped + Quarantined + Ambiguous + Failed + Unresolved == Total;
        }
    }

    /// <summary>The result of a canonical checksum over a row set or artifact.</summary>
    public sealed class CanonicalChecksumResult
    {
        /// <summary>Creates a checksum result.</summary>
        public CanonicalChecksumResult(ChecksumScope scope, string value, bool isApproximate, string? algorithm = null)
        {
            if (scope == ChecksumScope.Unknown) { throw new ArgumentException("The checksum scope must be specified.", nameof(scope)); }
            if (string.IsNullOrWhiteSpace(value)) { throw new ArgumentException("The checksum value must not be empty.", nameof(value)); }

            Scope = scope;
            Value = value;
            IsApproximate = isApproximate;
            Algorithm = string.IsNullOrWhiteSpace(algorithm) ? "SHA-256" : algorithm;
        }

        /// <summary>Gets the canonical checksum algorithm.</summary>
        public string Algorithm { get; }
        /// <summary>Gets the scope the checksum covers.</summary>
        public ChecksumScope Scope { get; }
        /// <summary>Gets the hex checksum value.</summary>
        public string Value { get; }
        /// <summary>True when the checksum covers only sampled evidence and is not full proof.</summary>
        public bool IsApproximate { get; }
    }

    /// <summary>A detected change on a lineage artifact.</summary>
    public sealed class ArtifactChange
    {
        /// <summary>Creates an artifact change record.</summary>
        public ArtifactChange(ArtifactRef reference, ArtifactChangeType changeType, DateTimeOffset detectedAt)
        {
            if (reference == null) { throw new ArgumentNullException(nameof(reference)); }
            if (changeType == ArtifactChangeType.Unknown) { throw new ArgumentException("The change type must be specified.", nameof(changeType)); }

            Reference = reference;
            ChangeType = changeType;
            DetectedAt = detectedAt;
        }

        /// <summary>Gets the changed artifact reference.</summary>
        public ArtifactRef Reference { get; }
        /// <summary>Gets the kind of change.</summary>
        public ArtifactChangeType ChangeType { get; }
        /// <summary>Gets the time the change was detected (UTC).</summary>
        public DateTimeOffset DetectedAt { get; }
    }

    /// <summary>The source row watermark and time window for a run.</summary>
    public sealed class RunWatermark
    {
        /// <summary>Creates a run watermark.</summary>
        public RunWatermark(DateTimeOffset startedAt, DateTimeOffset? completedAt, string? sourceFirstIdHash, string? sourceLastIdHash, int rowCount)
        {
            if (rowCount < 0) { throw new ArgumentOutOfRangeException(nameof(rowCount), "Row count must not be negative."); }

            StartedAt = startedAt;
            CompletedAt = completedAt;
            Duration = completedAt.HasValue ? completedAt.Value - startedAt : default;
            SourceFirstIdHash = sourceFirstIdHash;
            SourceLastIdHash = sourceLastIdHash;
            RowCount = rowCount;
        }

        /// <summary>Gets the run start time (UTC).</summary>
        public DateTimeOffset StartedAt { get; }
        /// <summary>Gets the run completion time (UTC), or null when still running.</summary>
        public DateTimeOffset? CompletedAt { get; }
        /// <summary>Gets the run duration.</summary>
        public TimeSpan Duration { get; }
        /// <summary>Gets a hash of the first source id, or null.</summary>
        public string? SourceFirstIdHash { get; }
        /// <summary>Gets a hash of the last source id, or null.</summary>
        public string? SourceLastIdHash { get; }
        /// <summary>Gets the source row count in the window.</summary>
        public int RowCount { get; }
    }

    /// <summary>
    /// Versioned, auditable run manifest. Links an exact plan version and source/target artifacts,
    /// records schema/recipe digests, the watermark/window, per-step input/output counts, disposition
    /// totals, a canonical checksum with algorithm and scope, dependency edges and protected artifact
    /// references, and an explicit full-vs-sampled verification conclusion.
    /// </summary>
    public sealed class RunManifest
    {
        /// <summary>The schema version of the auditable run manifest.</summary>
        public const string RunManifestVersion = "1.0";

        /// <summary>Creates a run manifest.</summary>
        public RunManifest(string runId, string planVersion, string planHash, ArtifactRef sourceRef, ArtifactRef targetRef,
            string sourceSchemaFingerprint, string targetSchemaFingerprint, string? recipeDigest,
            RunWatermark watermark, IReadOnlyList<StepCount> stepCounts, DispositionTotals disposition,
            CanonicalChecksumResult checksum, IReadOnlyList<LineageEdge> dependencyEdges,
            IReadOnlyList<ArtifactRef> protectedArtifactRefs, VerificationMode verificationMode,
            VerificationConclusion verificationConclusion, IReadOnlyList<ArtifactChange> missingOrChangedArtifacts,
            DateTimeOffset? generatedAt = null)
        {
            ValidateConstructorArguments(runId, planVersion, planHash, sourceRef, targetRef, sourceSchemaFingerprint, targetSchemaFingerprint, watermark, stepCounts, disposition, checksum, dependencyEdges, protectedArtifactRefs, missingOrChangedArtifacts);

            RunId = runId;
            PlanVersion = planVersion;
            PlanHash = planHash;
            SourceRef = sourceRef;
            TargetRef = targetRef;
            SourceSchemaFingerprint = sourceSchemaFingerprint;
            TargetSchemaFingerprint = targetSchemaFingerprint;
            RecipeDigest = recipeDigest;
            Watermark = watermark;
            StepCounts = new ReadOnlyCollection<StepCount>(new List<StepCount>(stepCounts));
            Disposition = disposition;
            Checksum = checksum;
            DependencyEdges = new ReadOnlyCollection<LineageEdge>(new List<LineageEdge>(dependencyEdges));
            ProtectedArtifactRefs = new ReadOnlyCollection<ArtifactRef>(new List<ArtifactRef>(protectedArtifactRefs));
            VerificationMode = verificationMode;
            VerificationConclusion = verificationConclusion;
            MissingOrChangedArtifacts = new ReadOnlyCollection<ArtifactChange>(new List<ArtifactChange>(missingOrChangedArtifacts));
            GeneratedAt = generatedAt.HasValue ? generatedAt.Value : DateTimeOffset.UtcNow;
        }

        private static void ValidateConstructorArguments(string runId, string planVersion, string planHash, ArtifactRef sourceRef, ArtifactRef targetRef, string sourceSchemaFingerprint, string targetSchemaFingerprint, RunWatermark watermark, IReadOnlyList<StepCount> stepCounts, DispositionTotals disposition, CanonicalChecksumResult checksum, IReadOnlyList<LineageEdge> dependencyEdges, IReadOnlyList<ArtifactRef> protectedArtifactRefs, IReadOnlyList<ArtifactChange> missingOrChangedArtifacts)
        {
            RequireNonEmpty(runId, nameof(runId));
            RequireNonEmpty(planVersion, nameof(planVersion));
            RequireNonEmpty(planHash, nameof(planHash));
            RequireNotNull(sourceRef, nameof(sourceRef));
            RequireNotNull(targetRef, nameof(targetRef));
            RequireNonEmpty(sourceSchemaFingerprint, nameof(sourceSchemaFingerprint));
            RequireNonEmpty(targetSchemaFingerprint, nameof(targetSchemaFingerprint));
            RequireNotNull(watermark, nameof(watermark));
            RequireNotNull(stepCounts, nameof(stepCounts));
            RequireNotNull(disposition, nameof(disposition));
            RequireNotNull(checksum, nameof(checksum));
            RequireNotNull(dependencyEdges, nameof(dependencyEdges));
            RequireNotNull(protectedArtifactRefs, nameof(protectedArtifactRefs));
            RequireNotNull(missingOrChangedArtifacts, nameof(missingOrChangedArtifacts));
            if (!disposition.Reconciles()) { throw new ArgumentException("Disposition totals must account for every row exactly once.", nameof(disposition)); }
        }

        private static void RequireNonEmpty(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value)) { throw new ArgumentException("The value must not be empty.", name); }
        }

        private static void RequireNotNull<T>(T value, string name) where T : class
        {
            if (value == null) { throw new ArgumentNullException(name); }
        }

        /// <summary>Gets the manifest schema version.</summary>
        public string ManifestVersion { get; } = RunManifestVersion;
        /// <summary>Gets the stable run id.</summary>
        public string RunId { get; }
        /// <summary>Gets the declared plan version.</summary>
        public string PlanVersion { get; }
        /// <summary>Gets the stable plan hash.</summary>
        public string PlanHash { get; }
        /// <summary>Gets the source artifact reference.</summary>
        public ArtifactRef SourceRef { get; }
        /// <summary>Gets the target artifact reference.</summary>
        public ArtifactRef TargetRef { get; }
        /// <summary>Gets the source schema fingerprint.</summary>
        public string SourceSchemaFingerprint { get; }
        /// <summary>Gets the target schema fingerprint.</summary>
        public string TargetSchemaFingerprint { get; }
        /// <summary>Gets the transformation recipe digest, or null when no recipe was used.</summary>
        public string? RecipeDigest { get; }
        /// <summary>Gets the run watermark and window.</summary>
        public RunWatermark Watermark { get; }
        /// <summary>Gets per-step input/output counts.</summary>
        public IReadOnlyList<StepCount> StepCounts { get; }
        /// <summary>Gets disposition totals (written/skipped/quarantined/ambiguous/failed/unresolved).</summary>
        public DispositionTotals Disposition { get; }
        /// <summary>Gets the canonical checksum with algorithm and scope.</summary>
        public CanonicalChecksumResult Checksum { get; }
        /// <summary>Gets dependency edges (dataset lineage).</summary>
        public IReadOnlyList<LineageEdge> DependencyEdges { get; }
        /// <summary>Gets protected artifact references that must not be modified.</summary>
        public IReadOnlyList<ArtifactRef> ProtectedArtifactRefs { get; }
        /// <summary>Gets whether verification was full or sampled.</summary>
        public VerificationMode VerificationMode { get; }
        /// <summary>Gets the verification conclusion.</summary>
        public VerificationConclusion VerificationConclusion { get; }
        /// <summary>Gets missing or changed artifacts detected during verification.</summary>
        public IReadOnlyList<ArtifactChange> MissingOrChangedArtifacts { get; }
        /// <summary>Gets the manifest generation time (UTC).</summary>
        public DateTimeOffset GeneratedAt { get; }

        /// <summary>Returns a stable hash of the manifest for audit linkage.</summary>
        public string ComputeManifestHash()
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(InstanceToCanonicalJson())));
        }

        /// <summary>Serializes the manifest to portable JSON (no secrets or raw business values).</summary>
        public string ToJson()
        {
            return InstanceToCanonicalJson();
        }

        /// <summary>Parses a manifest previously produced by <see cref="ToJson"/>.</summary>
        /// <param name="json">The manifest JSON.</param>
        public static RunManifest FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) { throw new ArgumentException("The manifest JSON must not be empty.", nameof(json)); }

            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;
            string runId = GetString(root, "RunId");
            string planVersion = GetString(root, "PlanVersion");
            string planHash = GetString(root, "PlanHash");
            ArtifactRef sourceRef = ReadArtifactRef(root, "SourceRef");
            ArtifactRef targetRef = ReadArtifactRef(root, "TargetRef");
            string sourceSchemaFingerprint = GetString(root, "SourceSchemaFingerprint");
            string targetSchemaFingerprint = GetString(root, "TargetSchemaFingerprint");
            string? recipeDigest = GetNullableString(root, "RecipeDigest");
            RunWatermark watermark = ReadWatermark(root, "Watermark");
            List<StepCount> stepCounts = ReadStepCounts(root, "StepCounts");
            DispositionTotals disposition = ReadDisposition(root, "Disposition");
            CanonicalChecksumResult checksum = ReadChecksum(root, "Checksum");
            List<LineageEdge> edges = ReadEdges(root, "DependencyEdges");
            List<ArtifactRef> protectedRefs = ReadArtifactRefs(root, "ProtectedArtifactRefs");
            VerificationMode mode = GetEnum<VerificationMode>(root, "VerificationMode");
            VerificationConclusion conclusion = GetEnum<VerificationConclusion>(root, "VerificationConclusion");
            List<ArtifactChange> changes = ReadChanges(root, "MissingOrChangedArtifacts");
            DateTimeOffset generatedAt = GetDateTime(root, "GeneratedAt");

            return new RunManifest(runId, planVersion, planHash, sourceRef, targetRef,
                sourceSchemaFingerprint, targetSchemaFingerprint, recipeDigest,
                watermark, stepCounts, disposition, checksum, edges, protectedRefs,
                mode, conclusion, changes, generatedAt);
        }

        private string InstanceToCanonicalJson()
        {
            JsonObject obj = new JsonObject
            {
                ["ManifestVersion"] = ManifestVersion,
                ["RunId"] = RunId,
                ["PlanVersion"] = PlanVersion,
                ["PlanHash"] = PlanHash,
                ["SourceRef"] = WriteArtifactRef(SourceRef),
                ["TargetRef"] = WriteArtifactRef(TargetRef),
                ["SourceSchemaFingerprint"] = SourceSchemaFingerprint,
                ["TargetSchemaFingerprint"] = TargetSchemaFingerprint,
            };
            if (!string.IsNullOrEmpty(RecipeDigest)) { obj["RecipeDigest"] = RecipeDigest; }
            obj["Watermark"] = WriteWatermark(Watermark);
            obj["StepCounts"] = WriteStepCounts(StepCounts);
            obj["Disposition"] = WriteDisposition(Disposition);
            obj["Checksum"] = WriteChecksum(Checksum);
            obj["DependencyEdges"] = WriteEdges(DependencyEdges);
            obj["ProtectedArtifactRefs"] = WriteArtifactRefs(ProtectedArtifactRefs);
            obj["VerificationMode"] = (int)VerificationMode;
            obj["VerificationConclusion"] = (int)VerificationConclusion;
            obj["MissingOrChangedArtifacts"] = WriteChanges(MissingOrChangedArtifacts);
            obj["GeneratedAt"] = GeneratedAt.ToString("o", CultureInfo.InvariantCulture);

            return obj.ToJsonString();
        }

        private static JsonObject WriteArtifactRef(ArtifactRef r)
        {
            JsonObject obj = new JsonObject
            {
                ["Name"] = r.Name,
                ["Kind"] = (int)r.Kind,
                ["Ref"] = r.Ref,
            };
            if (!string.IsNullOrEmpty(r.LocationHint)) { obj["LocationHint"] = r.LocationHint; }
            return obj;
        }

        private static ArtifactRef ReadArtifactRef(JsonElement root, string propertyName)
        {
            JsonElement obj = GetObject(root, propertyName);
            string name = GetString(obj, "Name");
            ArtifactKind kind = GetEnum<ArtifactKind>(obj, "Kind");
            string reference = GetString(obj, "Ref");
            string? locationHint = GetNullableString(obj, "LocationHint");
            return new ArtifactRef(name, kind, reference, locationHint);
        }

        private static JsonObject WriteWatermark(RunWatermark w)
        {
            JsonObject obj = new JsonObject
            {
                ["StartedAt"] = w.StartedAt.ToString("o", CultureInfo.InvariantCulture),
                ["RowCount"] = w.RowCount,
            };
            if (w.CompletedAt.HasValue) { obj["CompletedAt"] = w.CompletedAt.Value.ToString("o", CultureInfo.InvariantCulture); }
            if (!string.IsNullOrEmpty(w.SourceFirstIdHash)) { obj["SourceFirstIdHash"] = w.SourceFirstIdHash; }
            if (!string.IsNullOrEmpty(w.SourceLastIdHash)) { obj["SourceLastIdHash"] = w.SourceLastIdHash; }
            return obj;
        }

        private static RunWatermark ReadWatermark(JsonElement root, string propertyName)
        {
            JsonElement obj = GetObject(root, propertyName);
            DateTimeOffset startedAt = GetDateTime(obj, "StartedAt");
            DateTimeOffset? completedAt = GetNullableDateTime(obj, "CompletedAt");
            string? first = GetNullableString(obj, "SourceFirstIdHash");
            string? last = GetNullableString(obj, "SourceLastIdHash");
            int rowCount = GetInt(obj, "RowCount");
            return new RunWatermark(startedAt, completedAt, first, last, rowCount);
        }

        private static JsonArray WriteStepCounts(IReadOnlyList<StepCount> counts)
        {
            JsonArray arr = new JsonArray();
            for (int i = 0; i < counts.Count; i++)
            {
                StepCount c = counts[i];
                JsonObject o = new JsonObject { ["StepName"] = c.StepName, ["InputCount"] = c.InputCount, ["OutputCount"] = c.OutputCount };
                arr.Add(o);
            }
            return arr;
        }

        private static List<StepCount> ReadStepCounts(JsonElement root, string propertyName)
        {
            List<StepCount> list = new List<StepCount>();
            JsonElement arr = GetArray(root, propertyName);
            for (int i = 0; i < arr.GetArrayLength(); i++)
            {
                JsonElement o = arr[i];
                list.Add(new StepCount(GetString(o, "StepName"), GetInt(o, "InputCount"), GetInt(o, "OutputCount")));
            }
            return list;
        }

        private static JsonObject WriteDisposition(DispositionTotals d)
        {
            return new JsonObject
            {
                ["Written"] = d.Written,
                ["Skipped"] = d.Skipped,
                ["Quarantined"] = d.Quarantined,
                ["Ambiguous"] = d.Ambiguous,
                ["Failed"] = d.Failed,
                ["Unresolved"] = d.Unresolved,
                ["Total"] = d.Total,
            };
        }

        private static DispositionTotals ReadDisposition(JsonElement root, string propertyName)
        {
            JsonElement obj = GetObject(root, propertyName);
            return new DispositionTotals(GetInt(obj, "Written"), GetInt(obj, "Skipped"), GetInt(obj, "Quarantined"),
                GetInt(obj, "Ambiguous"), GetInt(obj, "Failed"), GetInt(obj, "Unresolved"));
        }

        private static JsonObject WriteChecksum(CanonicalChecksumResult c)
        {
            return new JsonObject
            {
                ["Algorithm"] = c.Algorithm,
                ["Scope"] = (int)c.Scope,
                ["Value"] = c.Value,
                ["IsApproximate"] = c.IsApproximate,
            };
        }

        private static CanonicalChecksumResult ReadChecksum(JsonElement root, string propertyName)
        {
            JsonElement obj = GetObject(root, propertyName);
            ChecksumScope scope = GetEnum<ChecksumScope>(obj, "Scope");
            string value = GetString(obj, "Value");
            bool approx = GetBool(obj, "IsApproximate");
            string? algorithmNode = GetNullableString(obj, "Algorithm");
            string algorithm = algorithmNode == null ? "SHA-256" : algorithmNode;
            return new CanonicalChecksumResult(scope, value, approx, algorithm);
        }

        private static JsonArray WriteEdges(IReadOnlyList<LineageEdge> edges)
        {
            JsonArray arr = new JsonArray();
            for (int i = 0; i < edges.Count; i++)
            {
                LineageEdge e = edges[i];
                JsonObject o = new JsonObject
                {
                    ["From"] = WriteArtifactRef(e.From),
                    ["To"] = WriteArtifactRef(e.To),
                    ["Relationship"] = e.Relationship,
                };
                arr.Add(o);
            }
            return arr;
        }

        private static List<LineageEdge> ReadEdges(JsonElement root, string propertyName)
        {
            List<LineageEdge> list = new List<LineageEdge>();
            JsonElement arr = GetArray(root, propertyName);
            for (int i = 0; i < arr.GetArrayLength(); i++)
            {
                JsonElement o = arr[i];
                list.Add(new LineageEdge(ReadArtifactRef(o, "From"), ReadArtifactRef(o, "To"), GetString(o, "Relationship")));
            }
            return list;
        }

        private static JsonArray WriteArtifactRefs(IReadOnlyList<ArtifactRef> refs)
        {
            JsonArray arr = new JsonArray();
            for (int i = 0; i < refs.Count; i++) { arr.Add(WriteArtifactRef(refs[i])); }
            return arr;
        }

        private static List<ArtifactRef> ReadArtifactRefs(JsonElement root, string propertyName)
        {
            List<ArtifactRef> list = new List<ArtifactRef>();
            JsonElement arr = GetArray(root, propertyName);
            for (int i = 0; i < arr.GetArrayLength(); i++) { list.Add(ReadArtifactRefFromElement(arr[i])); }
            return list;
        }

        private static ArtifactRef ReadArtifactRefFromElement(JsonElement obj)
        {
            string name = GetString(obj, "Name");
            ArtifactKind kind = GetEnum<ArtifactKind>(obj, "Kind");
            string reference = GetString(obj, "Ref");
            string? locationHint = GetNullableString(obj, "LocationHint");
            return new ArtifactRef(name, kind, reference, locationHint);
        }

        private static JsonArray WriteChanges(IReadOnlyList<ArtifactChange> changes)
        {
            JsonArray arr = new JsonArray();
            for (int i = 0; i < changes.Count; i++)
            {
                ArtifactChange c = changes[i];
                JsonObject o = new JsonObject
                {
                    ["Reference"] = WriteArtifactRef(c.Reference),
                    ["ChangeType"] = (int)c.ChangeType,
                    ["DetectedAt"] = c.DetectedAt.ToString("o", CultureInfo.InvariantCulture),
                };
                arr.Add(o);
            }
            return arr;
        }

        private static List<ArtifactChange> ReadChanges(JsonElement root, string propertyName)
        {
            List<ArtifactChange> list = new List<ArtifactChange>();
            JsonElement arr = GetArray(root, propertyName);
            for (int i = 0; i < arr.GetArrayLength(); i++)
            {
                JsonElement o = arr[i];
                list.Add(new ArtifactChange(ReadArtifactRef(o, "Reference"), GetEnum<ArtifactChangeType>(o, "ChangeType"), GetDateTime(o, "DetectedAt")));
            }
            return list;
        }

        private static string GetString(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) { return string.Empty; }
            string? s = value.GetString();
            return s == null ? string.Empty : s;
        }

        private static string? GetNullableString(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) { return null; }
            return value.GetString();
        }

        private static int GetInt(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value)) { return 0; }
            return value.GetInt32();
        }

        private static bool GetBool(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value)) { return false; }
            return value.GetBoolean();
        }

        private static DateTimeOffset GetDateTime(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) { return default; }
            return DateTimeOffset.Parse(value.GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        private static DateTimeOffset? GetNullableDateTime(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) { return null; }
            return DateTimeOffset.Parse(value.GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        private static JsonElement GetObject(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("The manifest is missing the '" + name + "' object.");
            }
            return value;
        }

        private static JsonElement GetArray(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException("The manifest is missing the '" + name + "' array.");
            }
            return value;
        }

        private static T GetEnum<T>(JsonElement obj, string name) where T : struct, Enum
        {
            if (!obj.TryGetProperty(name, out JsonElement value)) { return default; }
            if (value.TryGetInt32(out int i)) { return (T)Enum.ToObject(typeof(T), i); }
            return default;
        }
    }

    /// <summary>The result of a manifest-producing run: the summary, bounded metrics, the auditable
    /// manifest, and the optional portable verification manifest.</summary>
    public sealed class RunManifestResult
    {
        /// <summary>Creates a run manifest result.</summary>
        public RunManifestResult(RunSummary summary)
        {
            if (summary == null) { throw new ArgumentNullException(nameof(summary)); }
            Summary = summary;
            Metrics = new RunMetrics(Array.Empty<MetricsEvent>());
        }

        /// <summary>Gets the machine-readable run summary.</summary>
        public RunSummary Summary { get; }
        /// <summary>Gets the bounded run metrics.</summary>
        public RunMetrics Metrics { get; set; }
        /// <summary>Gets the versioned run manifest (null for dry-run/preview).</summary>
        public RunManifest? Manifest { get; set; }
        /// <summary>Gets the portable verification manifest (null when verification was not performed).</summary>
        public VerificationManifest? Verification { get; set; }
    }
}
