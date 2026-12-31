// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>The verification result of one artifact.</summary>
    public sealed class ArtifactVerification
    {
        /// <summary>Creates an artifact verification result.</summary>
        public ArtifactVerification(ArtifactRef reference, string algorithm, ChecksumScope scope, string value, bool matched)
        {
            if (reference == null) { throw new ArgumentNullException(nameof(reference)); }
            if (string.IsNullOrWhiteSpace(algorithm)) { throw new ArgumentException("The algorithm must not be empty.", nameof(algorithm)); }
            if (scope == ChecksumScope.Unknown) { throw new ArgumentException("The checksum scope must be specified.", nameof(scope)); }
            if (string.IsNullOrWhiteSpace(value)) { throw new ArgumentException("The checksum value must not be empty.", nameof(value)); }

            Reference = reference;
            Algorithm = algorithm;
            Scope = scope;
            Value = value;
            Matched = matched;
        }

        /// <summary>Gets the verified artifact reference.</summary>
        public ArtifactRef Reference { get; }
        /// <summary>Gets the checksum algorithm used.</summary>
        public string Algorithm { get; }
        /// <summary>Gets the scope the checksum covers.</summary>
        public ChecksumScope Scope { get; }
        /// <summary>Gets the observed checksum value.</summary>
        public string Value { get; }
        /// <summary>Gets whether the observed value matched the expected digest.</summary>
        public bool Matched { get; }
    }

    /// <summary>
    /// Portable verification manifest. Records whether each artifact matched its expected digest,
    /// the full-vs-sampled mode, and any missing or changed artifacts. Sampled evidence is marked
    /// approximate and is never presented as full proof.
    /// </summary>
    public sealed class VerificationManifest
    {
        private const string ReferenceProperty = "Reference";

        /// <summary>Creates a verification manifest.</summary>
        public VerificationManifest(string runId, string planHash, VerificationMode mode, VerificationConclusion conclusion,
            IReadOnlyList<ArtifactVerification> artifactVerifications, IReadOnlyList<ArtifactChange> missingOrChangedArtifacts,
            int? sampleSize, int totalRows, DateTimeOffset? generatedAt = null)
        {
            if (string.IsNullOrWhiteSpace(runId)) { throw new ArgumentException("The run id must not be empty.", nameof(runId)); }
            if (string.IsNullOrWhiteSpace(planHash)) { throw new ArgumentException("The plan hash must not be empty.", nameof(planHash)); }
            if (artifactVerifications == null) { throw new ArgumentNullException(nameof(artifactVerifications)); }
            if (missingOrChangedArtifacts == null) { throw new ArgumentNullException(nameof(missingOrChangedArtifacts)); }
            if (totalRows < 0) { throw new ArgumentOutOfRangeException(nameof(totalRows), "Total rows must not be negative."); }

            RunId = runId;
            PlanHash = planHash;
            Mode = mode;
            Conclusion = conclusion;
            ArtifactVerifications = new ReadOnlyCollection<ArtifactVerification>(new List<ArtifactVerification>(artifactVerifications));
            MissingOrChangedArtifacts = new ReadOnlyCollection<ArtifactChange>(new List<ArtifactChange>(missingOrChangedArtifacts));
            SampleSize = sampleSize;
            TotalRows = totalRows;
            GeneratedAt = generatedAt.GetValueOrDefault(DateTimeOffset.UtcNow);
        }

        /// <summary>Gets the manifest schema version.</summary>
        public string ManifestVersion { get; } = RunManifest.RunManifestVersion;
        /// <summary>Gets the stable run id.</summary>
        public string RunId { get; }
        /// <summary>Gets the stable plan hash.</summary>
        public string PlanHash { get; }
        /// <summary>Gets whether verification was full or sampled.</summary>
        public VerificationMode Mode { get; }
        /// <summary>Gets the verification conclusion.</summary>
        public VerificationConclusion Conclusion { get; }
        /// <summary>Gets per-artifact verification results.</summary>
        public IReadOnlyList<ArtifactVerification> ArtifactVerifications { get; }
        /// <summary>Gets missing or changed artifacts detected during verification.</summary>
        public IReadOnlyList<ArtifactChange> MissingOrChangedArtifacts { get; }
        /// <summary>Gets the sample size when mode is sampled, otherwise null.</summary>
        public int? SampleSize { get; }
        /// <summary>Gets the total row count covered by verification.</summary>
        public int TotalRows { get; }
        /// <summary>True when only a sample was checked; the result is approximate, not full proof.</summary>
        public bool IsSampled => Mode == VerificationMode.Sampled;
        /// <summary>Gets the manifest generation time (UTC).</summary>
        public DateTimeOffset GeneratedAt { get; }

        /// <summary>Serializes the verification manifest to portable JSON.</summary>
        public string ToJson()
        {
            JsonObject obj = new JsonObject
            {
                ["ManifestVersion"] = ManifestVersion,
                ["RunId"] = RunId,
                ["PlanHash"] = PlanHash,
                ["Mode"] = (int)Mode,
                ["Conclusion"] = (int)Conclusion,
                ["TotalRows"] = TotalRows,
                ["IsSampled"] = IsSampled,
            };
            if (SampleSize.HasValue) { obj["SampleSize"] = SampleSize.Value; }
            JsonArray verifications = new JsonArray();
            for (int i = 0; i < ArtifactVerifications.Count; i++)
            {
                ArtifactVerification v = ArtifactVerifications[i];
                verifications.Add(new JsonObject
                {
                    [ReferenceProperty] = WriteArtifactRef(v.Reference),
                    ["Algorithm"] = v.Algorithm,
                    ["Scope"] = (int)v.Scope,
                    ["Value"] = v.Value,
                    ["Matched"] = v.Matched,
                });
            }
            obj["ArtifactVerifications"] = verifications;
            JsonArray changes = new JsonArray();
            for (int i = 0; i < MissingOrChangedArtifacts.Count; i++)
            {
                ArtifactChange c = MissingOrChangedArtifacts[i];
                changes.Add(new JsonObject
                {
                    [ReferenceProperty] = WriteArtifactRef(c.Reference),
                    ["ChangeType"] = (int)c.ChangeType,
                    ["DetectedAt"] = c.DetectedAt.ToString("o", CultureInfo.InvariantCulture),
                });
            }
            obj["MissingOrChangedArtifacts"] = changes;
            obj["GeneratedAt"] = GeneratedAt.ToString("o", CultureInfo.InvariantCulture);

            return obj.ToJsonString();
        }

        /// <summary>Parses a verification manifest previously produced by <see cref="ToJson"/>.</summary>
        public static VerificationManifest FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) { throw new ArgumentException("The verification manifest JSON must not be empty.", nameof(json)); }

            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;
            string runId = GetString(root, "RunId");
            string planHash = GetString(root, "PlanHash");
            VerificationMode mode = GetEnum<VerificationMode>(root, "Mode");
            VerificationConclusion conclusion = GetEnum<VerificationConclusion>(root, "Conclusion");
            int totalRows = GetInt(root, "TotalRows");
            int? sampleSize = GetNullableInt(root, "SampleSize");
            List<ArtifactVerification> verifications = new List<ArtifactVerification>();
            if (root.TryGetProperty("ArtifactVerifications", out JsonElement verifArray) && verifArray.ValueKind == JsonValueKind.Array)
            {
                for (int i = 0; i < verifArray.GetArrayLength(); i++)
                {
                    JsonElement o = verifArray[i];
                    verifications.Add(new ArtifactVerification(ReadArtifactRef(o, ReferenceProperty), GetString(o, "Algorithm"),
                        GetEnum<ChecksumScope>(o, "Scope"), GetString(o, "Value"), GetBool(o, "Matched")));
                }
            }
            List<ArtifactChange> changes = new List<ArtifactChange>();
            if (root.TryGetProperty("MissingOrChangedArtifacts", out JsonElement changeArray) && changeArray.ValueKind == JsonValueKind.Array)
            {
                for (int i = 0; i < changeArray.GetArrayLength(); i++)
                {
                    JsonElement o = changeArray[i];
                    changes.Add(new ArtifactChange(ReadArtifactRef(o, ReferenceProperty), GetEnum<ArtifactChangeType>(o, "ChangeType"), GetDateTime(o, "DetectedAt")));
                }
            }

            return new VerificationManifest(runId, planHash, mode, conclusion, verifications, changes, sampleSize, totalRows);
        }

        private static JsonObject WriteArtifactRef(ArtifactRef r)
        {
            return new JsonObject
            {
                ["Name"] = r.Name,
                ["Kind"] = (int)r.Kind,
                ["Ref"] = r.Ref,
            };
        }

        private static ArtifactRef ReadArtifactRef(JsonElement obj, string propertyName)
        {
            JsonElement o = GetObject(obj, propertyName);
            return new ArtifactRef(GetString(o, "Name"), GetEnum<ArtifactKind>(o, "Kind"), GetString(o, "Ref"), GetNullableString(o, "LocationHint"));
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

        private static int? GetNullableInt(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) { return null; }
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

        private static JsonElement GetObject(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("The verification manifest is missing the '" + name + "' object.");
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
}
