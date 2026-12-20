// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.Deliverability
{
    /// <summary>
    /// How much a <see cref="DeliverabilityFinding"/> matters. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0); a check never reports it.
    /// </summary>
    public enum DeliverabilitySeverity
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Worth knowing, nothing to fix.</summary>
        Info = 1,

        /// <summary>A real problem that does not stop delivery on its own.</summary>
        Warning = 2,

        /// <summary>The message or campaign will be rejected or treated as spam as it stands.</summary>
        Error = 3
    }

    /// <summary>
    /// One machine-readable result: a stable code, a severity, a human message, the raw record or header text it is
    /// about, and the specification or guideline that explains the rule. The shape matches
    /// <c>AnointedAutomation.SEO.SeoFinding</c> so both kits report the same way, without a package dependency between
    /// them.
    /// </summary>
    public sealed class DeliverabilityFinding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="code">Stable dotted code, for example <c>spf.record.missing</c>. Not null or empty.</param>
        /// <param name="severity">How much it matters. <see cref="DeliverabilitySeverity.None"/> is rejected.</param>
        /// <param name="message">Human readable explanation. Not null or empty.</param>
        /// <param name="evidence">The raw record, header or value the finding is about. Not null or empty.</param>
        /// <param name="docUrl">Absolute https RFC or guideline URL that explains the rule. Not null or empty.</param>
        /// <exception cref="ArgumentException">
        /// The code, message, evidence or docUrl is null or empty, or the severity is None.
        /// </exception>
        public DeliverabilityFinding(string code, DeliverabilitySeverity severity, string message, string evidence, string docUrl)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("A finding needs a code.", nameof(code));
            }
            if (severity == DeliverabilitySeverity.None)
            {
                throw new ArgumentException("A finding needs a severity.", nameof(severity));
            }
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("A finding needs a message.", nameof(message));
            }
            if (string.IsNullOrWhiteSpace(evidence))
            {
                throw new ArgumentException("A finding needs evidence.", nameof(evidence));
            }
            if (string.IsNullOrWhiteSpace(docUrl))
            {
                throw new ArgumentException("A finding needs a documentation URL.", nameof(docUrl));
            }

            Code = code;
            Severity = severity;
            Message = message;
            Evidence = evidence;
            DocUrl = docUrl;
        }

        /// <summary>Stable dotted code, for example <c>spf.record.missing</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Code { get; }

        /// <summary>Absolute https RFC or guideline URL that explains the rule.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string DocUrl { get; }

        /// <summary>The raw record, header or value the finding is about.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Evidence { get; }

        /// <summary>Human readable explanation.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Message { get; }

        /// <summary>How much the finding matters.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public DeliverabilitySeverity Severity { get; }

        /// <summary>Renders the finding as <c>[Severity] code: message (evidence) docUrl</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            return "[" + Severity + "] " + Code + ": " + Message + " (" + Evidence + ") " + DocUrl;
        }
    }

    /// <summary>
    /// A set of findings with the counts and the verdict every check reports through. Findings are sorted
    /// deterministically on read: severity descending, then code and evidence ordinal, so two runs over the same
    /// answers produce the same output.
    /// </summary>
    public sealed class DeliverabilityReport
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly List<DeliverabilityFinding> _findings = new List<DeliverabilityFinding>();

        /// <summary>Creates an empty report.</summary>
        public DeliverabilityReport()
        {
        }

        /// <summary>Number of error findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int ErrorCount { get { return Count(DeliverabilitySeverity.Error); } }

        /// <summary>Every finding, sorted by severity descending, then code and evidence ordinal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<DeliverabilityFinding> Findings
        {
            get
            {
                List<DeliverabilityFinding> sorted = new List<DeliverabilityFinding>(_findings);
                sorted.Sort(Compare);
                return sorted;
            }
        }

        /// <summary>Number of info findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int InfoCount { get { return Count(DeliverabilitySeverity.Info); } }

        /// <summary>True when no finding has <see cref="DeliverabilitySeverity.Error"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Passed { get { return ErrorCount == 0; } }

        /// <summary>Number of warning findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int WarningCount { get { return Count(DeliverabilitySeverity.Warning); } }

        /// <summary>Adds one finding to the report.</summary>
        /// <param name="finding">The finding to add.</param>
        /// <exception cref="ArgumentNullException"><paramref name="finding"/> is null.</exception>
        public void Add(DeliverabilityFinding finding)
        {
            if (finding == null)
            {
                throw new ArgumentNullException(nameof(finding));
            }
            _findings.Add(finding);
        }

        /// <summary>Adds every finding of a sequence.</summary>
        /// <param name="findings">The findings to add.</param>
        /// <exception cref="ArgumentNullException">The sequence or one of its findings is null.</exception>
        public void AddRange(IEnumerable<DeliverabilityFinding> findings)
        {
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }
            foreach (DeliverabilityFinding finding in findings)
            {
                Add(finding);
            }
        }

        /// <summary>Counts findings of one severity.</summary>
        /// <param name="severity">The severity to count.</param>
        /// <returns>The number of findings with that severity.</returns>
        public int Count(DeliverabilitySeverity severity)
        {
            int count = 0;
            for (int i = 0; i < _findings.Count; i++)
            {
                if (_findings[i].Severity == severity)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Renders the report as
        /// <c>{"passed","errorCount","warningCount","infoCount","findings":[{"code","severity","message","evidence","docUrl"}]}</c>.
        /// The severity is a lower-case string, the same shape the npm package returns from <c>toJSON()</c>.
        /// </summary>
        /// <returns>The JSON text.</returns>
        public string ToJson()
        {
            ReportJson payload = new ReportJson();
            payload.Passed = Passed;
            payload.ErrorCount = ErrorCount;
            payload.WarningCount = WarningCount;
            payload.InfoCount = InfoCount;

            IReadOnlyList<DeliverabilityFinding> sorted = Findings;
            for (int i = 0; i < sorted.Count; i++)
            {
                DeliverabilityFinding finding = sorted[i];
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

        private static int Compare(DeliverabilityFinding left, DeliverabilityFinding right)
        {
            int bySeverity = ((int)right.Severity).CompareTo((int)left.Severity);
            if (bySeverity != 0)
            {
                return bySeverity;
            }
            int byCode = string.CompareOrdinal(left.Code, right.Code);
            if (byCode != 0)
            {
                return byCode;
            }
            return string.CompareOrdinal(left.Evidence, right.Evidence);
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

        private sealed class ReportJson
        {
            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public int ErrorCount { get; set; }

            [System.Text.Json.Serialization.JsonPropertyOrder(4)]
            public List<FindingJson> Findings { get; set; } = new List<FindingJson>();

            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public int InfoCount { get; set; }

            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public bool Passed { get; set; }

            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public int WarningCount { get; set; }
        }
    }
}
