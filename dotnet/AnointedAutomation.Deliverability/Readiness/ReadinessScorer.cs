// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using AnointedAutomation.Deliverability.Dkim;
using AnointedAutomation.Deliverability.Dmarc;
using AnointedAutomation.Deliverability.Ptr;
using AnointedAutomation.Deliverability.Unsubscribe;

namespace AnointedAutomation.Deliverability.Readiness
{
    /// <summary>
    /// Turns the SPF, DKIM, DMARC, unsubscribe and PTR results into one 0 to 100 readiness score and a ready flag per
    /// provider (Gmail and Yahoo), driven by a requirements table that can change without a code change. The score is
    /// the weighted share of the requirements that passed, rounded away from zero; any failed hard requirement caps it
    /// at 69, and a requirement whose input was not supplied is not assessed rather than passed.
    /// </summary>
    public sealed class ReadinessScorer
    {
        private const string DkimCheck = "dkim-valid";
        private const string DmarcCheck = "dmarc-published";
        private const int Ed25519KeyBits = 256;

        private const string FailedCode = "readiness.requirement-failed";
        private const string Gmail = "gmail";
        private const int HardFailureScoreCap = 69;
        private const string MessageFormatCheck = "rfc5322-format";
        private const int MinimumRsaKeyBits = 1024;
        private const string NotAssessedCode = "readiness.not-assessed";
        private const string PtrCheck = "ptr-forward-confirmed";
        private const string RequirementRowPrefix = "Requirement row ";
        private const string ResourceName = "AnointedAutomation.Deliverability.requirements.json";
        private const string SpamRateCheck = "spam-rate-below-0.30";
        private const decimal SpamRateThreshold = 0.30m;
        private const string SpfCheck = "spf-valid";
        private const string TlsCheck = "tls";
        private const string UnsubscribeCheck = "unsubscribe-one-click";
        private const string Yahoo = "yahoo";

        private static readonly string[] KnownChecks = new string[]
        {
            SpfCheck,
            DkimCheck,
            DmarcCheck,
            UnsubscribeCheck,
            PtrCheck,
            SpamRateCheck,
            TlsCheck,
            MessageFormatCheck
        };

        private static readonly string[] KnownFields = new string[]
        {
            "id",
            "provider",
            "check",
            "hard",
            "bulkOnly",
            "marketingOnly",
            "weight",
            "source"
        };

        private readonly IReadOnlyList<RequirementRow> _rows;

        private ReadinessScorer(IReadOnlyList<RequirementRow> rows)
        {
            _rows = rows;
        }

        /// <summary>Loads an alternative requirement table, so a weight can change without a code change.</summary>
        /// <param name="requirementsJson">The JSON array of requirement rows.</param>
        /// <returns>The scorer.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="requirementsJson"/> is null.</exception>
        /// <exception cref="InvalidDataException">
        /// A row has an unknown field, an unknown check name, an unknown provider, an id that repeats within its provider,
        /// or a value outside the allowed range, or a provider has no row.
        /// </exception>
        /// <exception cref="JsonException">The text is not valid JSON.</exception>
        public static ReadinessScorer Load(Stream requirementsJson)
        {
            if (requirementsJson == null)
            {
                throw new ArgumentNullException(nameof(requirementsJson));
            }

            List<RequirementRow> rows = new List<RequirementRow>();
            using (JsonDocument document = JsonDocument.Parse(requirementsJson))
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Array)
                {
                    throw new InvalidDataException("The requirement table must be a JSON array of rows.");
                }

                int index = 0;
                foreach (JsonElement element in root.EnumerateArray())
                {
                    rows.Add(ParseRow(element, index));
                    index++;
                }
            }

            EnsureProviderRow(rows, Gmail);
            EnsureProviderRow(rows, Yahoo);
            return new ReadinessScorer(rows);
        }

        /// <summary>Loads the requirement table embedded in this package.</summary>
        /// <returns>The scorer.</returns>
        /// <exception cref="InvalidOperationException">The embedded table is missing or invalid.</exception>
        public static ReadinessScorer LoadDefault()
        {
            Assembly assembly = typeof(ReadinessScorer).Assembly;
            Stream? stream = assembly.GetManifestResourceStream(ResourceName);
            if (stream == null)
            {
                throw new InvalidOperationException("The embedded requirement table " + ResourceName + " is missing.");
            }

            using (stream)
            {
                return Load(stream);
            }
        }

        /// <summary>Scores both providers for one sender profile.</summary>
        /// <param name="input">The check results.</param>
        /// <param name="profile">The sending volume, the message kind and the optional spam rate.</param>
        /// <returns>The provider results and the findings.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="input"/> or <paramref name="profile"/> is null.</exception>
        public ReadinessReport Score(ReadinessInput input, SenderProfile profile)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            DeliverabilityReport findings = new DeliverabilityReport();
            List<ProviderReadiness> providers = new List<ProviderReadiness>(2);
            providers.Add(ScoreProvider(Gmail, input, profile, findings));
            providers.Add(ScoreProvider(Yahoo, input, profile, findings));
            return new ReadinessReport(providers, findings.Findings);
        }

        /// <summary>Checks that a provider has at least one row, so neither provider is silently missing.</summary>
        /// <param name="rows">The parsed rows.</param>
        /// <param name="provider">The provider that must appear.</param>
        /// <exception cref="InvalidDataException">The provider has no row, or an id repeats within one provider.</exception>
        private static void EnsureProviderRow(IReadOnlyList<RequirementRow> rows, string provider)
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < rows.Count; i++)
            {
                RequirementRow row = rows[i];
                if (!string.Equals(row.Provider, provider, StringComparison.Ordinal))
                {
                    continue;
                }
                if (ids.Contains(row.Id))
                {
                    throw new InvalidDataException("The requirement table repeats the id " + row.Id + " for " + provider + ".");
                }
                ids.Add(row.Id);
            }

            if (ids.Count == 0)
            {
                throw new InvalidDataException("The requirement table has no row for " + provider + ".");
            }
        }

        private static string IndexText(int index)
        {
            return index.ToString(CultureInfo.InvariantCulture);
        }

        private static bool IsKnownCheck(string check)
        {
            for (int i = 0; i < KnownChecks.Length; i++)
            {
                if (string.Equals(KnownChecks[i], check, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsKnownField(string name)
        {
            for (int i = 0; i < KnownFields.Length; i++)
            {
                if (string.Equals(KnownFields[i], name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Reads one table row and validates every field.</summary>
        /// <param name="element">The row.</param>
        /// <param name="index">The row position, for the error message.</param>
        /// <returns>The row.</returns>
        /// <exception cref="InvalidDataException">The row is not an object or a value is unknown or out of range.</exception>
        private static RequirementRow ParseRow(JsonElement element, int index)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException(RequirementRowPrefix + IndexText(index) + " is not a JSON object.");
            }

            JsonProperty[] unknown = element.EnumerateObject().Where(property => !IsKnownField(property.Name)).ToArray();
            if (unknown.Length > 0)
            {
                throw new InvalidDataException(RequirementRowPrefix + IndexText(index) + " has the unknown field " + unknown[0].Name + ".");
            }

            string id = RequiredString(element, "id", index);
            string provider = RequiredString(element, "provider", index);
            if (!string.Equals(provider, Gmail, StringComparison.Ordinal) && !string.Equals(provider, Yahoo, StringComparison.Ordinal))
            {
                throw new InvalidDataException(RequirementRowPrefix + IndexText(index) + " names the unknown provider " + provider + ".");
            }

            string check = RequiredString(element, "check", index);
            if (!IsKnownCheck(check))
            {
                throw new InvalidDataException(RequirementRowPrefix + IndexText(index) + " names the unknown check " + check + ".");
            }

            bool hard = RequiredBoolean(element, "hard", index);
            bool bulkOnly = RequiredBoolean(element, "bulkOnly", index);
            bool marketingOnly = RequiredBoolean(element, "marketingOnly", index);
            int weight = RequiredWeight(element, index);
            string source = RequiredString(element, "source", index);

            return new RequirementRow
            {
                Id = id,
                Provider = provider,
                Check = check,
                Hard = hard,
                BulkOnly = bulkOnly,
                MarketingOnly = marketingOnly,
                Weight = weight,
                Source = source
            };
        }

        private static bool RequiredBoolean(JsonElement element, string name, int index)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value))
            {
                throw new InvalidDataException(RequirementRowPrefix + IndexText(index) + " needs " + name + ".");
            }
            if (value.ValueKind == JsonValueKind.True)
            {
                return true;
            }
            if (value.ValueKind == JsonValueKind.False)
            {
                return false;
            }
            throw new InvalidDataException(RequirementRowPrefix + IndexText(index) + " needs a boolean " + name + ".");
        }

        private static string RequiredString(JsonElement element, string name, int index)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException(RequirementRowPrefix + IndexText(index) + " needs a string " + name + ".");
            }

            string? text = value.GetString();
            if (text == null || string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidDataException(RequirementRowPrefix + IndexText(index) + " has a blank " + name + ".");
            }
            return text;
        }

        private static int RequiredWeight(JsonElement element, int index)
        {
            JsonElement value;
            int weight;
            if (!element.TryGetProperty("weight", out value) || !value.TryGetInt32(out weight))
            {
                throw new InvalidDataException(RequirementRowPrefix + IndexText(index) + " needs an integer weight.");
            }
            if (weight < 0 || weight > 100)
            {
                throw new InvalidDataException(RequirementRowPrefix + IndexText(index) + " has a weight outside 0 to 100.");
            }
            return weight;
        }

        /// <summary>Scores one provider from its rows, in table order.</summary>
        /// <param name="provider">The provider.</param>
        /// <param name="input">The check results.</param>
        /// <param name="profile">The sender profile.</param>
        /// <param name="findings">The report that collects findings.</param>
        /// <returns>The provider result.</returns>
        private ProviderReadiness ScoreProvider(
            string provider,
            ReadinessInput input,
            SenderProfile profile,
            DeliverabilityReport findings)
        {
            ScoreAccumulator accumulator = new ScoreAccumulator(provider, findings);
            for (int i = 0; i < _rows.Count; i++)
            {
                RequirementRow row = _rows[i];
                if (!string.Equals(row.Provider, provider, StringComparison.Ordinal))
                {
                    continue;
                }
                accumulator.Add(row, input, profile);
            }
            return accumulator.ToResult();
        }

        /// <summary>One row of the requirements table: a requirement, the check that decides it and its weight.</summary>
        private sealed class RequirementRow
        {
            internal bool BulkOnly { get; init; }

            internal string Check { get; init; } = "";

            internal bool Hard { get; init; }

            internal string Id { get; init; } = "";

            internal bool MarketingOnly { get; init; }

            internal string Provider { get; init; } = "";

            internal string Source { get; init; } = "";

            internal int Weight { get; init; }
        }

        private sealed class ScoreAccumulator
        {
            private readonly List<string> _failed = new List<string>();
            private readonly DeliverabilityReport _findings;
            private readonly List<string> _notAssessed = new List<string>();
            private readonly string _provider;
            private readonly List<RequirementResult> _results = new List<RequirementResult>();
            private decimal _failedWeight;
            private bool _hardFailed;
            private bool _hardNotAssessed;
            private decimal _passedWeight;

            internal ScoreAccumulator(string provider, DeliverabilityReport findings)
            {
                _provider = provider;
                _findings = findings;
            }

            internal void Add(RequirementRow row, ReadinessInput input, SenderProfile profile)
            {
                RequirementStatus status = Evaluate(row, input, profile);
                _results.Add(new RequirementResult(row.Id, status, row.Hard, row.Weight));

                if (status == RequirementStatus.Passed)
                {
                    _passedWeight += row.Weight;
                }
                else if (status == RequirementStatus.Failed)
                {
                    _failedWeight += row.Weight;
                    _failed.Add(row.Id);
                }
                else if (status == RequirementStatus.NotAssessed)
                {
                    _notAssessed.Add(row.Id);
                }

                if (status == RequirementStatus.Failed && row.Hard)
                {
                    RecordHardFailure(row);
                }
                if (status == RequirementStatus.NotAssessed)
                {
                    RecordNotAssessed(row);
                }
            }

            internal ProviderReadiness ToResult()
            {
                int? score = null;
                decimal denominator = _passedWeight + _failedWeight;
                if (denominator > 0m)
                {
                    int rounded = (int)decimal.Round(100m * _passedWeight / denominator, 0, MidpointRounding.AwayFromZero);
                    if (_hardFailed && rounded > HardFailureScoreCap)
                    {
                        rounded = HardFailureScoreCap;
                    }
                    score = rounded;
                }

                bool ready = !_hardFailed && !_hardNotAssessed;
                return new ProviderReadiness(_provider, ready, score, _results, _failed, _notAssessed);
            }

            /// <summary>Applies the row to the profile and the check results.</summary>
            /// <param name="row">The requirement row.</param>
            /// <param name="input">The check results.</param>
            /// <param name="profile">The sender profile.</param>
            /// <returns>How the requirement came out.</returns>
            private static RequirementStatus Evaluate(RequirementRow row, ReadinessInput input, SenderProfile profile)
            {
                if (!IsApplicable(row, profile))
                {
                    return RequirementStatus.NotApplicable;
                }
                return EvaluateCheck(row.Check, input, profile);
            }

            private static RequirementStatus EvaluateCheck(string check, ReadinessInput input, SenderProfile profile)
            {
                if (string.Equals(check, SpfCheck, StringComparison.Ordinal))
                {
                    return HasError(input.Spf.Findings) ? RequirementStatus.Failed : RequirementStatus.Passed;
                }
                if (string.Equals(check, DkimCheck, StringComparison.Ordinal))
                {
                    return HasUsableDkimKey(input.Dkim) ? RequirementStatus.Passed : RequirementStatus.Failed;
                }
                if (string.Equals(check, DmarcCheck, StringComparison.Ordinal))
                {
                    return EvaluateDmarc(input.Dmarc);
                }
                if (string.Equals(check, UnsubscribeCheck, StringComparison.Ordinal))
                {
                    return EvaluateUnsubscribe(input.Unsubscribe);
                }
                if (string.Equals(check, PtrCheck, StringComparison.Ordinal))
                {
                    return EvaluatePtr(input.Ptr);
                }
                if (string.Equals(check, SpamRateCheck, StringComparison.Ordinal))
                {
                    return EvaluateSpamRate(profile.SpamRatePercent);
                }
                return RequirementStatus.NotAssessed;
            }

            /// <summary>Decides the DMARC requirement: a policy, a failure, or an undetermined answer that DNS hid.</summary>
            /// <param name="dmarc">The DMARC result.</param>
            /// <returns>How the requirement came out.</returns>
            private static RequirementStatus EvaluateDmarc(DmarcResult dmarc)
            {
                if (dmarc.EffectivePolicy == DmarcPolicy.None)
                {
                    return RequirementStatus.NotAssessed;
                }
                if (HasError(dmarc.Findings))
                {
                    return RequirementStatus.Failed;
                }

                bool publishes = dmarc.EffectivePolicy == DmarcPolicy.NoneMonitor
                    || dmarc.EffectivePolicy == DmarcPolicy.Quarantine
                    || dmarc.EffectivePolicy == DmarcPolicy.Reject;
                return publishes ? RequirementStatus.Passed : RequirementStatus.Failed;
            }

            /// <summary>Decides the forward-confirmed reverse DNS requirement, which is unknown without addresses.</summary>
            /// <param name="ptr">The reverse DNS result, or null.</param>
            /// <returns>How the requirement came out.</returns>
            private static RequirementStatus EvaluatePtr(PtrResult? ptr)
            {
                if (ptr == null || ptr.Ips.Count == 0)
                {
                    return RequirementStatus.NotAssessed;
                }
                return HasError(ptr.Findings) ? RequirementStatus.Failed : RequirementStatus.Passed;
            }

            /// <summary>Decides the spam rate requirement, which is unknown without a value from the caller.</summary>
            /// <param name="spamRatePercent">The spam rate, or null.</param>
            /// <returns>How the requirement came out.</returns>
            private static RequirementStatus EvaluateSpamRate(decimal? spamRatePercent)
            {
                if (!spamRatePercent.HasValue)
                {
                    return RequirementStatus.NotAssessed;
                }
                return spamRatePercent.Value < SpamRateThreshold ? RequirementStatus.Passed : RequirementStatus.Failed;
            }

            /// <summary>Decides the one-click unsubscribe requirement, which is unknown when the header was not checked.</summary>
            /// <param name="unsubscribe">The unsubscribe result, or null.</param>
            /// <returns>How the requirement came out.</returns>
            private static RequirementStatus EvaluateUnsubscribe(UnsubscribeResult? unsubscribe)
            {
                if (unsubscribe == null)
                {
                    return RequirementStatus.NotAssessed;
                }
                return unsubscribe.OneClickReady ? RequirementStatus.Passed : RequirementStatus.Failed;
            }

            /// <summary>Checks whether a finding list carries an error.</summary>
            /// <param name="findings">The findings.</param>
            /// <returns>True when one finding is an error.</returns>
            private static bool HasError(IReadOnlyList<DeliverabilityFinding> findings)
            {
                for (int i = 0; i < findings.Count; i++)
                {
                    if (findings[i].Severity == DeliverabilitySeverity.Error)
                    {
                        return true;
                    }
                }
                return false;
            }

            /// <summary>Checks whether any selector has a key receivers would use.</summary>
            /// <param name="dkim">The DKIM result.</param>
            /// <returns>True when one selector is found, usable, not revoked and at least 1024 bits, or ed25519.</returns>
            private static bool HasUsableDkimKey(DkimResult dkim)
            {
                return dkim.Selectors.Any(IsUsableDkimSelector);
            }

            private static bool IsApplicable(RequirementRow row, SenderProfile profile)
            {
                if (row.BulkOnly && profile.Volume == SenderVolume.NonBulk)
                {
                    return false;
                }
                if (row.MarketingOnly && profile.Kind == MessageKind.Transactional)
                {
                    return false;
                }
                return true;
            }

            private static bool IsUsableDkimSelector(DkimSelectorResult selector)
            {
                if (!selector.Found || selector.Revoked || selector.TestMode)
                {
                    return false;
                }
                if (string.Equals(selector.KeyType, "ed25519", StringComparison.Ordinal))
                {
                    return selector.KeyBits.HasValue && selector.KeyBits.Value >= Ed25519KeyBits;
                }
                return selector.KeyBits.HasValue && selector.KeyBits.Value >= MinimumRsaKeyBits;
            }

            /// <summary>Writes the provider as the sentence subject it is.</summary>
            /// <param name="provider">The provider.</param>
            /// <returns><c>Gmail</c> or <c>Yahoo</c>.</returns>
            private static string Label(string provider)
            {
                if (string.Equals(provider, Gmail, StringComparison.Ordinal))
                {
                    return "Gmail";
                }
                return "Yahoo";
            }

            private void RecordHardFailure(RequirementRow row)
            {
                _hardFailed = true;
                string reason = row.BulkOnly
                    ? " and it is a hard requirement for bulk senders."
                    : " and it is a hard requirement.";
                _findings.Add(new DeliverabilityFinding(
                    FailedCode,
                    DeliverabilitySeverity.Error,
                    "The " + Label(_provider) + " requirement " + row.Id + " is not met" + reason,
                    _provider + ":" + row.Id,
                    row.Source));
            }

            private void RecordNotAssessed(RequirementRow row)
            {
                if (row.Hard)
                {
                    _hardNotAssessed = true;
                }
                _findings.Add(new DeliverabilityFinding(
                    NotAssessedCode,
                    DeliverabilitySeverity.Info,
                    "The " + Label(_provider) + " requirement " + row.Id + " was not assessed, so it is not counted as a pass.",
                    _provider + ":" + row.Id,
                    row.Source));
            }
        }
    }
}
