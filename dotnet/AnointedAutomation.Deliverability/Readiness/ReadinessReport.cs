// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.Deliverability.Readiness
{
    /// <summary>
    /// How one requirement came out for one provider: its stable id, the status, whether it is required for bulk
    /// senders, and its weight in the score.
    /// </summary>
    public sealed class RequirementResult
    {
        /// <summary>Creates a requirement result. The score is the only caller, so the constructor stays internal.</summary>
        /// <param name="id">The stable requirement id from the table.</param>
        /// <param name="status">How the requirement came out.</param>
        /// <param name="hard">True when the sender is not ready while the requirement is failed or not assessed.</param>
        /// <param name="weight">The weight of the requirement in the score, 0 to 100.</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
        internal RequirementResult(string id, RequirementStatus status, bool hard, int weight)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            Id = id;
            Status = status;
            Hard = hard;
            Weight = weight;
        }

        /// <summary>True when the sender is not ready while the requirement is failed or not assessed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool Hard { get; }

        /// <summary>The stable requirement id from the table, for example <c>dmarc</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>How the requirement came out.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public RequirementStatus Status { get; }

        /// <summary>The weight of the requirement in the score, 0 to 100.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int Weight { get; }
    }

    /// <summary>
    /// The readiness of one provider: the score from 0 to 100 (null when nothing could be scored), whether the sender
    /// is ready, every requirement in table order, and the failed and not-assessed ids in table order.
    /// </summary>
    public sealed class ProviderReadiness
    {
        private readonly IReadOnlyList<string> _failed;
        private readonly IReadOnlyList<string> _notAssessed;
        private readonly IReadOnlyList<RequirementResult> _requirements;

        /// <summary>Creates a provider result. The score is the only caller, so the constructor stays internal.</summary>
        /// <param name="provider">The provider: <c>gmail</c> or <c>yahoo</c>.</param>
        /// <param name="ready">True when no hard requirement failed or went unassessed.</param>
        /// <param name="score">The weighted score, or null when no requirement could be scored.</param>
        /// <param name="requirements">Every requirement of the provider, in table order.</param>
        /// <param name="failed">The failed requirement ids, in table order.</param>
        /// <param name="notAssessed">The not-assessed requirement ids, in table order.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal ProviderReadiness(
            string provider,
            bool ready,
            int? score,
            IReadOnlyList<RequirementResult> requirements,
            IReadOnlyList<string> failed,
            IReadOnlyList<string> notAssessed)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }
            if (requirements == null)
            {
                throw new ArgumentNullException(nameof(requirements));
            }
            if (failed == null)
            {
                throw new ArgumentNullException(nameof(failed));
            }
            if (notAssessed == null)
            {
                throw new ArgumentNullException(nameof(notAssessed));
            }

            Provider = provider;
            Ready = ready;
            Score = score;
            _requirements = new List<RequirementResult>(requirements).AsReadOnly();
            _failed = new List<string>(failed).AsReadOnly();
            _notAssessed = new List<string>(notAssessed).AsReadOnly();
        }

        /// <summary>The failed requirement ids, in table order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<string> Failed { get { return _failed; } }

        /// <summary>The not-assessed requirement ids, in table order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<string> NotAssessed { get { return _notAssessed; } }

        /// <summary>The provider: <c>gmail</c> or <c>yahoo</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Provider { get; }

        /// <summary>True when no hard requirement failed or went unassessed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Ready { get; }

        /// <summary>Every requirement of the provider, in table order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<RequirementResult> Requirements { get { return _requirements; } }

        /// <summary>The weighted score from 0 to 100, or null when no requirement could be scored.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int? Score { get; }
    }

    /// <summary>
    /// The readiness of both providers and the findings behind it. <see cref="ToJson"/> writes the same shape the npm
    /// port must return.
    /// </summary>
    public sealed class ReadinessReport
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly IReadOnlyList<DeliverabilityFinding> _findings;
        private readonly IReadOnlyList<ProviderReadiness> _providers;

        /// <summary>Creates a report. The score is the only caller, so the constructor stays internal.</summary>
        /// <param name="providers">The provider results, gmail first.</param>
        /// <param name="findings">The findings, sorted by severity descending, then code and evidence.</param>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        internal ReadinessReport(IReadOnlyList<ProviderReadiness> providers, IReadOnlyList<DeliverabilityFinding> findings)
        {
            if (providers == null)
            {
                throw new ArgumentNullException(nameof(providers));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            _providers = new List<ProviderReadiness>(providers).AsReadOnly();
            _findings = new List<DeliverabilityFinding>(findings).AsReadOnly();
        }

        /// <summary>The findings, sorted by severity descending, then code and evidence ordinal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<DeliverabilityFinding> Findings { get { return _findings; } }

        /// <summary>The provider results, gmail first and then yahoo.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<ProviderReadiness> Providers { get { return _providers; } }

        /// <summary>
        /// Renders the report as
        /// <c>{"providers":[{"provider","ready","score","requirements":[{"id","status","hard","weight"}],"failed":[ids],"notAssessed":[ids]}],"findings":[{"code","severity","message","evidence","docUrl"}]}</c>
        /// with camelCase names and a lower-case status and severity string.
        /// </summary>
        /// <returns>The JSON text.</returns>
        public string ToJson()
        {
            ReportJson payload = new ReportJson();

            for (int i = 0; i < _providers.Count; i++)
            {
                ProviderReadiness provider = _providers[i];
                ProviderJson item = new ProviderJson();
                item.Provider = provider.Provider;
                item.Ready = provider.Ready;
                item.Score = provider.Score;

                for (int j = 0; j < provider.Requirements.Count; j++)
                {
                    RequirementResult requirement = provider.Requirements[j];
                    RequirementJson row = new RequirementJson();
                    row.Id = requirement.Id;
                    row.Status = StatusText(requirement.Status);
                    row.Hard = requirement.Hard;
                    row.Weight = requirement.Weight;
                    item.Requirements.Add(row);
                }

                item.Failed.AddRange(provider.Failed);
                item.NotAssessed.AddRange(provider.NotAssessed);
                payload.Providers.Add(item);
            }

            for (int i = 0; i < _findings.Count; i++)
            {
                DeliverabilityFinding finding = _findings[i];
                FindingJson item = new FindingJson();
                item.Code = finding.Code;
                item.Severity = SeverityText(finding.Severity);
                item.Message = finding.Message;
                item.Evidence = finding.Evidence;
                item.DocUrl = finding.DocUrl;
                payload.Findings.Add(item);
            }

            return JsonSerializer.Serialize(payload, JsonOptions);
        }

        private static string SeverityText(DeliverabilitySeverity severity)
        {
            if (severity == DeliverabilitySeverity.Error)
            {
                return "error";
            }
            if (severity == DeliverabilitySeverity.Warning)
            {
                return "warning";
            }
            return "info";
        }

        /// <summary>Writes a requirement status as the lower camel text the JSON contract uses.</summary>
        /// <param name="status">The status.</param>
        /// <returns><c>passed</c>, <c>failed</c>, <c>notAssessed</c>, <c>notApplicable</c> or <c>none</c>.</returns>
        private static string StatusText(RequirementStatus status)
        {
            if (status == RequirementStatus.Passed)
            {
                return "passed";
            }
            if (status == RequirementStatus.Failed)
            {
                return "failed";
            }
            if (status == RequirementStatus.NotAssessed)
            {
                return "notAssessed";
            }
            if (status == RequirementStatus.NotApplicable)
            {
                return "notApplicable";
            }
            return "none";
        }

        private sealed class FindingJson
        {
            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string Code { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public string DocUrl { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public string Evidence { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public string Message { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public string Severity { get; set; } = string.Empty;
        }

        private sealed class ProviderJson
        {
            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public List<string> Failed { get; set; } = new List<string>();

            [System.Text.Json.Serialization.JsonPropertyOrder(5)]
            public List<string> NotAssessed { get; set; } = new List<string>();

            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string Provider { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public bool Ready { get; set; }

            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public List<RequirementJson> Requirements { get; set; } = new List<RequirementJson>();

            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public int? Score { get; set; }
        }

        private sealed class ReportJson
        {
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public List<FindingJson> Findings { get; set; } = new List<FindingJson>();

            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public List<ProviderJson> Providers { get; set; } = new List<ProviderJson>();
        }

        private sealed class RequirementJson
        {
            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public bool Hard { get; set; }

            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string Id { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public string Status { get; set; } = string.Empty;

            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public int Weight { get; set; }
        }
    }
}
