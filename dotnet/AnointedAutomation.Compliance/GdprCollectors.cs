// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The base of every GDPR control collector: it owns the scan, stamps the catalog title on the result and offers the
    /// little helpers each control repeats.
    /// </summary>
    internal abstract class GdprCollector : IComplianceCollector
    {

        /// <summary>
        /// The directory names that hold test harnesses rather than production source.
        /// </summary>
        private static readonly string[] TestDirectoryNames = { "test", "tests", "testdata", "__tests__", "spec", "specs" };
        /// <summary>
        /// Creates a collector over one scan.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        protected GdprCollector(GdprProjectScan scan)
        {
            Scan = scan;
        }

        /// <summary>
        /// The stable id of the control, which is also its rule id.
        /// </summary>
        public abstract string ControlId { get; }

        /// <summary>
        /// The catalog definition of the control.
        /// </summary>
        protected GdprControlDefinition Definition
        {
            get
            {
                GdprControlDefinition? definition = GdprControlCatalog.Find(ControlId);
                if (definition == null)
                {
                    throw new InvalidOperationException($"Control {ControlId} is not in the GDPR catalog.");
                }

                return definition;
            }
        }

        /// <summary>
        /// The checkout scan.
        /// </summary>
        protected GdprProjectScan Scan { get; }

        /// <summary>
        /// Runs the control over the checkout.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <returns>The control result, with its id and catalog title already set.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        public ControlResult Collect(CollectorContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ControlResult result = new ControlResult
            {
                ControlId = ControlId,
                Title = Definition.Title
            };

            CollectCore(result);
            return result;
        }

        /// <summary>
        /// Builds a finding at the first file and line that carries a token, or with no location when no file does.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <param name="token">The token to locate, or null.</param>
        /// <returns>The finding.</returns>
        protected Finding At(FindingSeverity severity, string message, string? token)
        {
            return Scan.FindingAt(ControlId, severity, message, Definition.Remediation, token);
        }

        /// <summary>
        /// Builds a finding at the first personal data field in production source, so a missing capability still points
        /// at the code that should have it and never at a test harness.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <returns>The finding.</returns>
        protected Finding AtFirstPersonalData(FindingSeverity severity, string message)
        {
            DetectedField? field = Scan.DetectedFields.FirstOrDefault(field =>
                !IsTestSource(field.FilePath));
            if (field != null)
            {
                return InFile(field.FilePath, field.line, severity, message);
            }

            ScannedFile? file = Scan.CodeFiles().FirstOrDefault(file =>
                !IsTestSource(file.Path));
            if (file != null)
            {
                return InFile(file.Path, 1, severity, message);
            }

            return At(severity, message, null);
        }

        /// <summary>
        /// Fills the result the collector was given.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected abstract void CollectCore(ControlResult result);

        /// <summary>
        /// Lists the personal data kinds the scan detected, in scan order.
        /// </summary>
        /// <returns>The field names, or an empty string when none was found.</returns>
        protected string DetectedFieldNames()
        {
            List<string> names = new List<string>();
            foreach (DetectedField field in Scan.DetectedFields)
            {
                names.Add(field.Name);
            }

            return names.Count == 0 ? string.Empty : string.Join(", ", names);
        }

        /// <summary>
        /// Builds a finding at a known file and line.
        /// </summary>
        /// <param name="filePath">The repository relative path of the file.</param>
        /// <param name="line">The one based line, or 0 for the whole file.</param>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <returns>The finding.</returns>
        protected Finding InFile(string filePath, int line, FindingSeverity severity, string message)
        {
            return new Finding
            {
                RuleId = ControlId,
                severity = severity,
                Message = message,
                Remediation = Definition.Remediation,
                FilePath = filePath,
                line = line
            };
        }

        /// <summary>
        /// Marks a control as needing a document or attestation a person must supply.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected static void NeedsHuman(ControlResult result)
        {
            result.status = ControlStatus.NeedsHumanEvidence;
        }

        /// <summary>
        /// Marks a control as not applying to this checkout and records why.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="reason">Why the control does not apply.</param>
        protected static void NotApplicable(ControlResult result, string reason)
        {
            result.status = ControlStatus.NotApplicable;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = reason,
                FilePath = null,
                line = 0
            });
        }

        /// <summary>
        /// Marks a control as passing and records what proves it.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="description">What the evidence shows.</param>
        protected static void Pass(ControlResult result, string description)
        {
            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = description,
                FilePath = null,
                line = 0
            });
        }

        /// <summary>
        /// Marks a control as passing and records the file that proves it.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="description">What the evidence shows.</param>
        /// <param name="filePath">The repository relative path of the file.</param>
        /// <param name="line">The one based line, or 0 for the whole file.</param>
        protected static void Pass(ControlResult result, string description, string filePath, int line)
        {
            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "source",
                Description = description,
                FilePath = filePath,
                line = line
            });
        }

        /// <summary>
        /// Tells whether a path holds test code, which never anchors a checkout-wide finding: a test harness is not the
        /// production code that has to gain the missing capability.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when a directory of the path is named for tests or a project ends in <c>.Tests</c>.</returns>
        private static bool IsTestSource(string path)
        {
            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length - 1; i++)
            {
                string name = segments[i].ToLowerInvariant();
                if (TestDirectoryNames.Any(test => string.Equals(name, test, StringComparison.Ordinal)))
                {
                    return true;
                }

                if (name.EndsWith(".tests", StringComparison.Ordinal) || name.EndsWith(".test", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Checks that every personal data field the code handles is declared in the data inventory with a purpose and a
    /// retention period.
    /// </summary>
    internal sealed class GdprDataInventoryCollector : GdprCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprDataInventoryCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-DATA-INVENTORY";

        /// <summary>
        /// Reports every invented field that is missing, every entry without a purpose or retention, and every field the
        /// code handles but the inventory does not name.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (Scan.Inventory.Count == 0)
            {
                if (Scan.DetectedFields.Count == 0)
                {
                    NotApplicable(result, "No personal data field and no data inventory were found in this checkout.");
                    return;
                }

                result.status = ControlStatus.Fail;
                result.Findings.Add(AtFirstPersonalData(
                    FindingSeverity.High,
                    "The code handles personal data (" + DetectedFieldNames()
                        + ") but no data-inventory.yaml declares its fields, purposes and retention periods."));
                return;
            }

            foreach (PersonalDataEntry entry in Scan.Inventory)
            {
                if (string.IsNullOrWhiteSpace(entry.Field))
                {
                    result.Findings.Add(InFile(
                        entry.FilePath,
                        entry.line,
                        FindingSeverity.High,
                        "An inventory entry declares no field."));
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.Purpose))
                {
                    result.Findings.Add(InFile(
                        entry.FilePath,
                        entry.line,
                        FindingSeverity.High,
                        "The inventory entry for " + entry.Field + " declares no purpose."));
                }

                if (string.IsNullOrWhiteSpace(entry.Retention))
                {
                    result.Findings.Add(InFile(
                        entry.FilePath,
                        entry.line,
                        FindingSeverity.High,
                        "The inventory entry for " + entry.Field + " declares no retention period."));
                }
            }

            foreach (DetectedField field in Scan.DetectedFields)
            {
                if (Covered(field.Name))
                {
                    continue;
                }

                result.Findings.Add(InFile(
                    field.FilePath,
                    field.line,
                    FindingSeverity.High,
                    "The code handles the personal data field '" + field.Name + "' but the data inventory does not name it."));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            Pass(
                result,
                "The data inventory declares " + Scan.Inventory.Count
                    + " field(s) with a purpose and a retention period, including every personal data field the code handles.");
        }

        /// <summary>
        /// Tells whether an inventory entry covers a detected field.
        /// </summary>
        /// <param name="name">The canonical field name.</param>
        /// <returns>True when an entry names the field.</returns>
        private bool Covered(string name)
        {
            return Scan.Inventory.Any(entry => entry.Field.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }

    /// <summary>
    /// Checks that every inventory entry declares a lawful basis and that consent-based processing records who consented,
    /// when, and to which policy version.
    /// </summary>
    internal sealed class GdprLawfulBasisCollector : GdprCollector
    {
        /// <summary>
        /// The tokens that prove a consent record stores when consent was given.
        /// </summary>
        private static readonly string[] TimeTokens = { "timestamp", "grantedat", "granted-at", "capturedat", "recordedat", "createdat", "consentedat" };

        /// <summary>
        /// The tokens that prove a consent record stores the policy version.
        /// </summary>
        private static readonly string[] VersionTokens = { "version", "policyversion", "policy-version" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprLawfulBasisCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-LAWFUL-BASIS";

        /// <summary>
        /// Reports entries with no lawful basis, and consent-based processing with no consent capture.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (Scan.Inventory.Count == 0)
            {
                if (Scan.DetectedFields.Count == 0)
                {
                    NotApplicable(result, "No personal data field and no data inventory were found in this checkout.");
                    return;
                }

                result.status = ControlStatus.Fail;
                result.Findings.Add(AtFirstPersonalData(
                    FindingSeverity.High,
                    "No data inventory declares a lawful basis for the personal data this code handles."));
                return;
            }

            PersonalDataEntry? consentEntry = CheckLawfulBases(result);

            if (consentEntry != null && !HasConsentCapture())
            {
                result.Findings.Add(InFile(
                    consentEntry.FilePath,
                    consentEntry.line,
                    FindingSeverity.High,
                    "Consent-based processing is declared for '"
                        + consentEntry.Field
                        + "' but no source file records the consent with its policy version and the time it was given."));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            Pass(
                result,
                "All " + Scan.Inventory.Count + " inventory entr(y/ies) declare a lawful basis; consent-based processing has a capture record.");
        }

        private PersonalDataEntry? CheckLawfulBases(ControlResult result)
        {
            PersonalDataEntry? consentEntry = null;
            foreach (PersonalDataEntry entry in Scan.Inventory)
            {
                if (string.IsNullOrWhiteSpace(entry.LawfulBasis))
                {
                    result.Findings.Add(InFile(
                        entry.FilePath,
                        entry.line,
                        FindingSeverity.High,
                        "The inventory entry for '"
                            + (string.IsNullOrWhiteSpace(entry.Field) ? "an unnamed field" : entry.Field)
                            + "' declares no lawful basis."));
                    continue;
                }

                if (entry.LawfulBasis.IndexOf("consent", StringComparison.OrdinalIgnoreCase) >= 0
                    && consentEntry == null)
                {
                    consentEntry = entry;
                }
            }
            return consentEntry;
        }

        /// <summary>
        /// Tells whether a source file records a consent with its policy version and its timestamp.
        /// </summary>
        /// <returns>True when a consent record was found.</returns>
        private bool HasConsentCapture()
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (!file.Contains("consent"))
                {
                    continue;
                }

                bool hasVersion = VersionTokens.Any(token => file.Contains(token));

                if (!hasVersion)
                {
                    continue;
                }

                if (TimeTokens.Any(token => file.Contains(token)))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Checks that an endpoint or handler exists for one data-subject right.
    /// </summary>
    internal sealed class GdprDataSubjectRightCollector : GdprCollector
    {
        /// <summary>
        /// Splits a PascalCase or separated name into lower-case words, so <c>UserController</c> gives <c>user</c> and
        /// <c>controller</c>, and <c>api/user</c> gives <c>api</c> and <c>user</c>.
        /// </summary>
        private static readonly Regex CamelCaseBoundary = new Regex(
            "(?<=[a-z0-9])(?=[A-Z])",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches a class declaration, capturing its name, so a handler class can prove the right.
        /// </summary>
        private static readonly Regex ClassPattern = new Regex(
            @"\bclass\s+(?<name>\w+)",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches a class route attribute, capturing its route, so a route that names the account scopes the routes in it.
        /// </summary>
        private static readonly Regex ClassRoutePattern = new Regex(
            @"\[\s*Route\s*\(\s*""(?<route>[^""]*)""",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches an export handler class, for example <c>GdprExportService</c> or <c>DataExport</c>. The name must end at
        /// the export word or continue with a PascalCase word, so an unrelated <c>DataExporter</c> class does not count.
        /// </summary>
        private static readonly Regex ExportHandlerClassPattern = new Regex(
            @"\bclass\s+\w*(?:GdprExport|DataExport)(?:[A-Z]\w*)?\b",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches a route attribute, capturing its verb and its route.
        /// </summary>
        private static readonly Regex RoutePattern = new Regex(
            @"\[\s*Http(?<verb>Get|Post|Put|Patch|Delete)\s*\(\s*""(?<route>[^""]*)""",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The words that show a class serves the signed-in person's own record, which is the scope a rectification route
        /// must write to.
        /// </summary>
        private static readonly string[] UserScopeWords = { "user", "users", "account", "accounts", "me" };

        /// <summary>
        /// The id of the control.
        /// </summary>
        private readonly string controlId;

        /// <summary>
        /// The name of the right used in the finding.
        /// </summary>
        private readonly string rightName;

        /// <summary>
        /// The tokens that prove an endpoint or handler for the right exists.
        /// </summary>
        private readonly string[] tokens;

        /// <summary>
        /// Creates a collector for one data-subject right.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="controlId">The control id.</param>
        /// <param name="rightName">The name of the right, for example <c>access</c>.</param>
        /// <param name="tokens">The tokens that prove the endpoint or handler exists.</param>
        public GdprDataSubjectRightCollector(GdprProjectScan scan, string controlId, string rightName, string[] tokens)
            : base(scan)
        {
            this.controlId = controlId;
            this.rightName = rightName;
            this.tokens = tokens;
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => controlId;

        /// <summary>
        /// Passes when an endpoint or handler named for the right exists, and fails otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (ScannedFile file in Scan.ProductionCodeFiles())
            {
                string normalisedText = Normalise(file.Text);
                foreach (string token in tokens)
                {
                    string normalisedToken = Normalise(token);
                    if (normalisedText.IndexOf(normalisedToken, StringComparison.Ordinal) < 0)
                    {
                        continue;
                    }

                    Pass(
                        result,
                        "An endpoint or handler for the right of " + rightName + " was found.",
                        file.Path,
                        LineOf(file, normalisedToken));
                    return;
                }
            }

            if (TryRouteEvidence(result))
            {
                return;
            }

            if (TryExportHandlerClass(result))
            {
                return;
            }

            result.status = ControlStatus.Fail;
            result.Findings.Add(AtFirstPersonalData(
                FindingSeverity.High,
                "No endpoint or handler for the right of " + rightName + " was found in the checkout."));
        }

        /// <summary>
        /// Tells whether any of the words is one of the given words.
        /// </summary>
        /// <param name="words">The words to search.</param>
        /// <param name="candidates">The words to look for.</param>
        /// <returns>True when a candidate occurs.</returns>
        private static bool HasAnyWord(string[] words, string[] candidates)
        {
            return candidates.Any(candidate => HasWord(words, candidate));
        }

        /// <summary>
        /// Tells whether one of the route words is the given word, so a route never matches inside a longer word.
        /// </summary>
        /// <param name="words">The route words.</param>
        /// <param name="word">The word to look for.</param>
        /// <returns>True when the word occurs.</returns>
        private static bool HasWord(string[] words, string word)
        {
            return words.Any(candidate => string.Equals(candidate, word, StringComparison.Ordinal));
        }

        /// <summary>
        /// Tells whether a verb changes the resource, which is the shape of a rectification endpoint.
        /// </summary>
        /// <param name="verb">The HTTP verb of the attribute.</param>
        /// <returns>True for <c>Put</c> and <c>Patch</c>.</returns>
        private static bool IsWriteVerb(string verb)
        {
            return string.Equals(verb, "Put", StringComparison.OrdinalIgnoreCase)
                || string.Equals(verb, "Patch", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Finds the line a normalised token first occurs on, so a finding keeps a real line after matching ignores
        /// separators.
        /// </summary>
        /// <param name="file">The file to search.</param>
        /// <param name="normalisedToken">The token, already normalised.</param>
        /// <returns>The one based line, or 1 when the token does not sit on one line.</returns>
        private static int LineOf(ScannedFile file, string normalisedToken)
        {
            string[] lines = file.Text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (Normalise(lines[i]).IndexOf(normalisedToken, StringComparison.Ordinal) >= 0)
                {
                    return i + 1;
                }
            }

            return 1;
        }

        /// <summary>
        /// Normalises text for matching: lower case, with hyphens, underscores and slashes dropped, so
        /// <c>export-data</c>, <c>export_data</c> and <c>exportData</c> compare equal.
        /// </summary>
        /// <param name="text">The text to normalise.</param>
        /// <returns>The normalised text.</returns>
        private static string Normalise(string text)
        {
            return text.ToLowerInvariant().Replace("-", string.Empty).Replace("_", string.Empty).Replace("/", string.Empty);
        }

        /// <summary>
        /// Tells whether a route attribute proves the right this collector checks.
        /// </summary>
        /// <param name="verb">The HTTP verb of the attribute, for example <c>Put</c>.</param>
        /// <param name="route">The route text, for example <c>export-data</c>.</param>
        /// <returns>True when the verb and route prove the right.</returns>
        private bool RouteProvesRight(string verb, string route)
        {
            string[] words = route.ToLowerInvariant().Split(new[] { '-', '_', '/', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            switch (rightName)
            {
                case "portability":
                    return HasWord(words, "export")
                        && (HasWord(words, "data") || HasWord(words, "personal") || HasWord(words, "user"));
                case "rectification":
                    return IsWriteVerb(verb) && (HasWord(words, "profile") || HasWord(words, "me"));
                default:
                    return false;
            }
        }

        /// <summary>
        /// Tells whether the class the routes sit in serves the signed-in person's own record, from its name or its class
        /// route. A write to <c>profile</c> in <c>UserController</c> or under <c>[Route("api/user")]</c> counts; the same
        /// write in a controller for another resource does not.
        /// </summary>
        /// <param name="file">The source file.</param>
        /// <returns>True when the class name or class route names the user or the account.</returns>
        private static bool ScopeProvesUser(ScannedFile file)
        {
            Match classMatch = ClassPattern.CheckedMatch(file.Text);
            if (classMatch.Success && HasAnyWord(WordsOf(classMatch.Groups["name"].Value), UserScopeWords))
            {
                return true;
            }

            Match routeMatch = ClassRoutePattern.CheckedMatch(file.Text);
            return routeMatch.Success && HasAnyWord(WordsOf(routeMatch.Groups["route"].Value), UserScopeWords);
        }

        /// <summary>
        /// Passes when a class is named for the export, so a checkout whose portability handler is a service rather than a
        /// route still passes.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <returns>True when an export handler class proved the right.</returns>
        private bool TryExportHandlerClass(ControlResult result)
        {
            if (!string.Equals(rightName, "portability", StringComparison.Ordinal))
            {
                return false;
            }

            foreach (ScannedFile file in Scan.ProductionCodeFiles())
            {
                Match match = ExportHandlerClassPattern.CheckedMatch(file.Text);
                if (!match.Success)
                {
                    continue;
                }

                Pass(
                    result,
                    "An endpoint or handler for the right of " + rightName + " was found.",
                    file.Path,
                    LineOf(file, match.Value));
                return true;
            }

            return false;
        }

        /// <summary>
        /// Passes when a route attribute proves the right, which covers a right served under a route whose words the
        /// token list cannot spell, for example <c>export-data</c> or a write on <c>profile</c>.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <returns>True when a route proved the right.</returns>
        private bool TryRouteEvidence(ControlResult result)
        {
            foreach (ScannedFile file in Scan.ProductionCodeFiles())
            {
                if (string.Equals(rightName, "rectification", StringComparison.Ordinal) && !ScopeProvesUser(file))
                {
                    continue;
                }

                foreach (Match match in RoutePattern.ReadMatches(file.Text))
                {
                    if (!RouteProvesRight(match.Groups["verb"].Value, match.Groups["route"].Value))
                    {
                        continue;
                    }

                    Pass(
                        result,
                        "An endpoint or handler for the right of " + rightName + " was found.",
                        file.Path,
                        file.LineOf(match.Value));
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Splits a name into lower-case words at its camel-case boundaries and its separators.
        /// </summary>
        /// <param name="name">The name to split.</param>
        /// <returns>The words of the name.</returns>
        private static string[] WordsOf(string name)
        {
            return CamelCaseBoundary.Replace(name, " ")
                .ToLowerInvariant()
                .Split(new[] { '-', '_', '/', ' ', '.', '[', ']', '(', ')', '"' }, StringSplitOptions.RemoveEmptyEntries);
        }
    }

    /// <summary>
    /// Checks that a scheduled job deletes personal data when its retention period ends.
    /// </summary>
    internal sealed class GdprRetentionJobCollector : GdprCollector
    {
        /// <summary>
        /// The words that show data is removed.
        /// </summary>
        private static readonly string[] DeletionTokens = { "delete", "purge", "erase", "anonymi", "remove" };

        /// <summary>
        /// The words that show the removal runs on a schedule.
        /// </summary>
        private static readonly string[] ScheduleTokens = { "cron", "schedule", "backgroundservice", "ihostedservice", "timer", "quartz", "hangfire" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprRetentionJobCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-RETENTION-JOBS";

        /// <summary>
        /// Reports a missing retention job, and a retention job with no scheduled trigger.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? job = FindRetentionJob();
            if (job == null)
            {
                result.status = ControlStatus.Fail;
                result.Findings.Add(AtFirstPersonalData(
                    FindingSeverity.High,
                    "No source file deletes or anonymises personal data when its retention period ends."));
                return;
            }

            int line = job.LineOf("retention");
            if (line == 0)
            {
                line = job.LineOfAny(DeletionTokens);
            }

            bool scheduled = ScheduleTokens.Any(token => job.Contains(token));

            if (!scheduled)
            {
                result.status = ControlStatus.Partial;
                result.Findings.Add(InFile(
                    job.Path,
                    line,
                    FindingSeverity.Medium,
                    "Retention deletion exists but no scheduled trigger was found, so it runs only when something calls it."));
                return;
            }

            Pass(result, "A scheduled retention job deletes personal data when its retention period ends.", job.Path, line);
        }

        /// <summary>
        /// Finds the first source file that deletes personal data by retention.
        /// </summary>
        /// <returns>The file, or null when none was found.</returns>
        private ScannedFile? FindRetentionJob()
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (!file.Contains("retention") && !file.Contains("retain"))
                {
                    continue;
                }

                if (DeletionTokens.Any(token => file.Contains(token)))
                {
                    return file;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Checks that log calls never write raw personal data, which would spread it beyond the systems that need it.
    /// </summary>
    internal sealed class GdprLogPiiCollector : GdprCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports, so a large checkout cannot flood the report.
        /// </summary>
        private const int MaxFindings = 25;

        /// <summary>
        /// Matches an identifier chain such as <c>user.Email</c>, <c>request?.RemoteIp</c> or <c>ex.GetType().FullName</c>.
        /// </summary>
        private static readonly Regex IdentifierChainPattern = new Regex(
            @"[A-Za-z_][A-Za-z0-9_]*(?:\(\))?(?:\s*\??\.\s*[A-Za-z_][A-Za-z0-9_]*(?:\(\))?)*",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches a logging call, built from the markers in the embedded <c>Resources/logging-markers.json</c> data file.
        /// </summary>
        private static readonly Regex LogCallPattern = LoggingMarkers.LogCallPattern;

        /// <summary>
        /// Splits a member name into its words: camel-case humps, upper-case runs and digits.
        /// </summary>
        private static readonly Regex NameWordPattern = new Regex(
            @"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|[0-9]+",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The last words of an owner whose <c>FullName</c> member is a person's name. Elsewhere <c>x.FullName</c> is the
        /// .NET path or qualified name of a file, directory, type, assembly or collection namespace, not personal data.
        /// </summary>
        private static readonly string[] PersonOwnerWords =
        {
            "user", "customer", "member", "person", "contact", "recipient", "profile", "account", "buyer", "ticket", "employee",
            "patient", "student", "owner", "subscriber", "applicant", "sender", "signer"
        };

        /// <summary>
        /// The personal data names a logged value can end with, written as joined lower-case words. A value counts when the
        /// last words of its last member spell one of them: <c>user.Email</c>, <c>customerEmail</c>, <c>RemoteIp</c>,
        /// <c>ShippingAddress</c>; never <c>EmailSent</c>, <c>email.Length</c> or <c>Ship</c>.
        /// </summary>
        private static readonly string[] PiiNames =
        {
            "email", "emailaddress", "phone", "phonenumber", "ssn", "socialsecuritynumber", "dateofbirth", "dob", "fullname",
            "firstname", "lastname", "address", "ipaddress", "ip", "remoteip", "clientip", "passport", "iban", "nationalid"
        };

        /// <summary>
        /// Matches a call that hides the value before it is written, which is the compliant pattern: a pseudonymising,
        /// masking or hashing helper, or a project <c>*ForLog</c> helper that renders a value safe for the log.
        /// </summary>
        private static readonly Regex PseudonymisationPattern = new Regex(
            @"(pseudonym|redact|mask|hash|anonymi|tokeni|sha256|hmac|ForLog\b)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprLogPiiCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-LOG-PII";

        /// <summary>
        /// Reports every log call that carries a personal data word without hiding it first.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int total = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (!LogsPersonalData(line))
                    {
                        continue;
                    }

                    total++;
                    if (result.Findings.Count < MaxFindings)
                    {
                        result.Findings.Add(InFile(
                            file.Path,
                            i + 1,
                            FindingSeverity.High,
                            "A log call writes personal data without pseudonymising it first."));
                    }
                }
            }

            if (total > MaxFindings)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The scan stopped listing log calls after " + MaxFindings + "; " + (total - MaxFindings) + " more were found.",
                    null));
            }

            if (total > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            Pass(result, "No log call in the " + CountCodeFiles() + " source file(s) writes raw personal data.");
        }

        /// <summary>
        /// Tells whether a source line hands raw personal data to a log call. Only logged values count: the holes of an
        /// interpolated or structured message (<c>{email}</c>, <c>${user.email}</c>) and the code outside string literals
        /// from the log call to the end of the line (format arguments and concatenated values). A word inside the message
        /// text, such as "the alert email was not sent", is prose and never counts.
        /// </summary>
        /// <param name="line">The source line.</param>
        /// <returns>True when the line logs a personal data value without hiding it first.</returns>
        internal static bool LogsPersonalData(string line)
        {
            Match call = LogCallPattern.CheckedMatch(line);
            if (!call.Success || PseudonymisationPattern.CheckedIsMatch(line))
            {
                return false;
            }

            string values = LoggedValues(line.Substring(call.Index));
            foreach (Match chain in IdentifierChainPattern.ReadMatches(values))
            {
                int next = chain.Index + chain.Length;
                bool endsInCall = next < values.Length && values[next] == '(';
                if (IsPiiValue(chain.Value, endsInCall))
                {
                    return true;
                }
            }

            return false;
        }

        private static int CopyHole(string line, int index, StringBuilder values)
        {
            if (index + 1 < line.Length && line[index + 1] == '{')
            {
                return index + 2;
            }
            int close = line.IndexOf('}', index);
            int end = close < 0 ? line.Length : close;
            values.Append(' ').Append(line, index + 1, end - index - 1).Append(' ');
            return close < 0 ? line.Length : close + 1;
        }

        /// <summary>
        /// Copies the interpolation holes of one literal into the logged values and skips its prose.
        /// </summary>
        /// <param name="line">The source line.</param>
        /// <param name="index">The index of the opening quote.</param>
        /// <param name="verbatim">Whether the literal is verbatim, where a doubled quote is escaped and a backslash is not.</param>
        /// <param name="quote">The quote character of the literal.</param>
        /// <param name="values">The logged values to append to.</param>
        /// <returns>The index just past the closing quote, or the line length when the literal does not close.</returns>
        private static int CopyHolesAndSkipProse(string line, int index, bool verbatim, char quote, StringBuilder values)
        {
            index++;
            while (index < line.Length)
            {
                char current = line[index];
                if (!verbatim && current == '\\')
                {
                    index += 2;
                    continue;
                }

                if (current == quote)
                {
                    if (verbatim && Doubled(line, index, quote))
                    {
                        index += 2;
                        continue;
                    }

                    return index + 1;
                }

                if (current == '{')
                {
                    index = CopyHole(line, index, values);
                    continue;
                }

                if (current == '}' && Doubled(line, index, '}'))
                {
                    index += 2;
                    continue;
                }

                index++;
            }

            return index;
        }

        /// <summary>
        /// Counts the source files the control inspected.
        /// </summary>
        /// <returns>The number of source files.</returns>
        private int CountCodeFiles()
        {
            int count = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                count++;
            }

            return count;
        }

        private static bool Doubled(string line, int index, char value)
        {
            return index + 1 < line.Length && line[index + 1] == value;
        }

        /// <summary>
        /// Tells whether a member access is a <c>FullName</c> whose owner is not a person, such as
        /// <c>file.FullName</c> or <c>GetType().FullName</c>.
        /// </summary>
        /// <param name="words">The words of the last member.</param>
        /// <param name="ownerWords">The words of the member before it.</param>
        /// <returns>True when the value is a path or qualified name.</returns>
        private static bool IsNonPersonFullName(List<string> words, List<string> ownerWords)
        {
            if (words.Count != 2 || !string.Equals(words[0] + words[1], "fullname", StringComparison.Ordinal))
            {
                return false;
            }

            return ownerWords.All(ownerWord =>
                !PersonOwnerWords.Any(person => string.Equals(ownerWord, person, StringComparison.Ordinal)));
        }

        /// <summary>
        /// Tells whether one member of an identifier chain names personal data: its last words spell one of
        /// <see cref="PiiNames"/>, and it is not a <c>FullName</c> that is a path or a qualified name.
        /// </summary>
        /// <param name="members">The members of the chain.</param>
        /// <param name="index">The index of the member to read.</param>
        /// <returns>True when the member is personal data.</returns>
        private static bool IsPiiMember(string[] members, int index)
        {
            List<string> words = MemberWords(members[index]);
            if (index > 0 && IsNonPersonFullName(words, MemberWords(members[index - 1])))
            {
                return false;
            }

            StringBuilder suffixBuilder = new StringBuilder();
            for (int i = words.Count - 1; i >= 0; i--)
            {
                suffixBuilder.Insert(0, words[i]);
                string suffix = suffixBuilder.ToString();
                if (PiiNames.Any(name => string.Equals(suffix, name, StringComparison.Ordinal)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Tells whether an identifier chain names a personal data value: the last words of its last member spell one of
        /// <see cref="PiiNames"/>. When the chain ends in a method call, <c>user.Email.ToLower()</c>, the member the call is
        /// made on is read as well, so a transformed value is still the personal data it was.
        /// </summary>
        /// <param name="chain">The identifier chain, for example <c>user.Email</c>.</param>
        /// <param name="endsInCall">Whether the last member of the chain is the name of a method being called.</param>
        /// <returns>True when the value is personal data.</returns>
        private static bool IsPiiValue(string chain, bool endsInCall)
        {
            string[] members = chain.Split('.');
            int last = members.Length - 1;
            if (IsPiiMember(members, last))
            {
                return true;
            }

            return (endsInCall || members[last].EndsWith("()", StringComparison.Ordinal)) && last > 0 && IsPiiMember(members, last - 1);
        }

        /// <summary>
        /// Takes the logged values out of a line: every interpolation hole, which holds the value the message writes, and
        /// the code outside the literal text, which holds a format argument or a concatenated identifier. The prose of the
        /// message is left out, so the word <c>email</c> in a sentence such as "the alert email was NOT sent" is not a
        /// logged value.
        /// </summary>
        /// <param name="line">The source line.</param>
        /// <returns>The logged values, separated by spaces.</returns>
        private static string LoggedValues(string line)
        {
            StringBuilder values = new StringBuilder(line.Length);
            int index = 0;
            while (index < line.Length)
            {
                char current = line[index];
                if (current == '"' || current == '\'' || current == '`')
                {
                    bool verbatim = current == '"' && index > 0 && line[index - 1] == '@';
                    index = CopyHolesAndSkipProse(line, index, verbatim, current, values);
                    continue;
                }

                values.Append(current);
                index++;
            }

            return values.ToString();
        }

        /// <summary>
        /// Splits one member of an identifier chain into lower-case words.
        /// </summary>
        /// <param name="member">The member, for example <c>RemoteIp</c> or <c>GetType()</c>.</param>
        /// <returns>The words.</returns>
        private static List<string> MemberWords(string member)
        {
            List<string> words = new List<string>();
            foreach (Match word in NameWordPattern.ReadMatches(member))
            {
                words.Add(word.Value.ToLowerInvariant());
            }

            return words;
        }
    }

    /// <summary>
    /// One third-party processor endpoint the code calls, with where it was first found.
    /// </summary>
    internal sealed class GdprTransferPoint
    {
        /// <summary>
        /// Creates a transfer point.
        /// </summary>
        /// <param name="host">The processor host.</param>
        /// <param name="filePath">The file it was first found in.</param>
        /// <param name="line">The one based line it was first found on.</param>
        public GdprTransferPoint(string host, string filePath, int line)
        {
            Host = host;
            FilePath = filePath;
            this.line = line;
        }

        /// <summary>
        /// The repository relative path of the file it was first found in.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string FilePath { get; }

        /// <summary>
        /// The processor host, for example <c>api.sendgrid.com</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Host { get; }

        /// <summary>
        /// The one based line it was first found on.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int line { get; }
    }

    /// <summary>
    /// Finds the third-party processor endpoints the checkout calls and the document that records their transfer
    /// mechanism.
    /// </summary>
    internal static class GdprTransferScan
    {
        /// <summary>
        /// The phrases that show a document records a transfer mechanism.
        /// </summary>
        private static readonly string[] MechanismTokens =
        {
            "standard contractual clauses", "adequacy decision", "binding corporate rules", "data privacy framework"
        };

        /// <summary>
        /// The processor hosts the audit recognises.
        /// </summary>
        private static readonly string[] ProcessorHosts =
        {
            "api.sendgrid.com", "api.stripe.com", "api.twilio.com", "api.openai.com", "googleapis.com",
            "amazonaws.com", "sentry.io", "api.segment.io", "cdn.segment.com", "auth0.com",
            "api.mailchimp.com", "api.hubspot.com", "salesforce.com", "datadoghq.com", "api.mixpanel.com",
            "api.braze.com", "api.iterable.com", "api.postmarkapp.com", "api.mailgun.net"
        };

        /// <summary>
        /// Lists the processor endpoints the checkout calls, one entry per host.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <returns>The transfer points, in host order.</returns>
        public static List<GdprTransferPoint> Points(GdprProjectScan scan)
        {
            List<GdprTransferPoint> points = new List<GdprTransferPoint>();
            foreach (string host in ProcessorHosts)
            {
                ScannedFile? file = scan.FirstFileContaining(host);
                if (file != null)
                {
                    points.Add(new GdprTransferPoint(host, file.Path, file.LineOf(host)));
                }
            }

            return points;
        }

        /// <summary>
        /// Finds the document that records the transfer mechanism.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <returns>The document, or null when none was found.</returns>
        public static ScannedFile? Record(GdprProjectScan scan)
        {
            ScannedFile? transfer = scan.Files.FirstOrDefault(file =>
                file.Path.IndexOf("transfer", StringComparison.OrdinalIgnoreCase) >= 0);
            if (transfer != null)
            {
                return transfer;
            }

            return scan.Files.FirstOrDefault(file => MechanismTokens.Any(token => file.Contains(token)));
        }

        /// <summary>
        /// Finds the line of the transfer mechanism in the record, or the line naming a transfer when the mechanism is
        /// stated in another way.
        /// </summary>
        /// <param name="file">The transfer record.</param>
        /// <returns>The one based line, or 0 when neither is found.</returns>
        public static int RecordLine(ScannedFile file)
        {
            int line = file.LineOfAny(MechanismTokens);
            return line > 0 ? line : file.LineOf("transfer");
        }
    }

    /// <summary>
    /// Checks that every third-party processor endpoint is covered by a documented transfer mechanism.
    /// </summary>
    internal sealed class GdprTransferCollector : GdprCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprTransferCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-TRANSFERS";

        /// <summary>
        /// Reports processor calls with no transfer document, and processors the document does not name.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            List<GdprTransferPoint> points = GdprTransferScan.Points(Scan);
            if (points.Count == 0)
            {
                NotApplicable(result, "No third-party processor endpoint was found in this checkout.");
                return;
            }

            ScannedFile? record = GdprTransferScan.Record(Scan);
            if (record == null)
            {
                result.status = ControlStatus.Fail;
                GdprTransferPoint first = points[0];
                result.Findings.Add(InFile(
                    first.FilePath,
                    first.line,
                    FindingSeverity.High,
                    "The code calls " + points.Count + " third-party processor endpoint(s) (" + HostList(points)
                        + ") but no transfer document records an adequacy decision or the standard contractual clauses."));
                return;
            }

            foreach (GdprTransferPoint point in points)
            {
                if (record.Text.IndexOf(point.Host, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                result.Findings.Add(InFile(
                    point.FilePath,
                    point.line,
                    FindingSeverity.Medium,
                    "The transfer record does not name the processor " + point.Host + "."));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Partial;
                return;
            }

            Pass(
                result,
                "The transfer record names all " + points.Count + " processor endpoint(s): " + HostList(points) + ".",
                record.Path,
                GdprTransferScan.RecordLine(record));
        }

        /// <summary>
        /// Renders the detected hosts.
        /// </summary>
        /// <param name="points">The transfer points.</param>
        /// <returns>The hosts, separated by commas.</returns>
        private static string HostList(List<GdprTransferPoint> points)
        {
            List<string> hosts = new List<string>();
            foreach (GdprTransferPoint point in points)
            {
                hosts.Add(point.Host);
            }

            return string.Join(", ", hosts);
        }
    }

    /// <summary>
    /// Checks that a personal data breach hook notifies the supervisory authority within 72 hours.
    /// </summary>
    internal sealed class GdprBreachNotificationCollector : GdprCollector
    {
        /// <summary>
        /// The words that show the deadline is enforced.
        /// </summary>
        private static readonly string[] DeadlineTokens = { "72", "hour", "deadline", "supervisory" };

        /// <summary>
        /// The words that show a breach is reported.
        /// </summary>
        private static readonly string[] NotifyTokens = { "notify", "notification", "report", "supervisory", "inform" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprBreachNotificationCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-BREACH-NOTIFICATION";

        /// <summary>
        /// Passes when a breach hook reports and enforces the 72-hour deadline, and fails otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? mention = null;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (!file.Contains("breach"))
                {
                    continue;
                }

                if (mention == null)
                {
                    mention = file;
                }

                if (HasAny(file, NotifyTokens) && HasAny(file, DeadlineTokens))
                {
                    Pass(
                        result,
                        "A personal data breach hook reports to the supervisory authority within 72 hours.",
                        file.Path,
                        file.LineOf("breach"));
                    return;
                }
            }

            // A library cannot notify a supervisory authority: it ships code that other organisations run, so the Article 33
            // duty belongs to whoever operates the service. Reporting it as not applicable keeps a package repository from
            // failing a duty it can never discharge, while a checkout that ships a deployment artifact is still held to it.
            if (LibraryScope.IsLibrary(Scan.Context, Scan.Files))
            {
                NotApplicable(
                    result,
                    "This checkout ships packages and declares no hosted service, so it is a library: the Article 33 notification "
                    + "duty belongs to the organisation that operates the service. Audit that service's checkout, or add its "
                    + "deployment artifact here, to have the breach hook checked.");
                return;
            }

            result.status = ControlStatus.Fail;
            if (mention != null)
            {
                result.Findings.Add(InFile(
                    mention.Path,
                    mention.LineOf("breach"),
                    FindingSeverity.High,
                    "A personal data breach is mentioned but no notification hook reports it to the supervisory authority within 72 hours."));
                return;
            }

            result.Findings.Add(AtFirstPersonalData(
                FindingSeverity.High,
                "No personal data breach notification hook was found in the source."));
        }

        /// <summary>
        /// Tells whether a file contains any of the tokens.
        /// </summary>
        /// <param name="file">The file to search.</param>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>True when one token occurs.</returns>
        private static bool HasAny(ScannedFile file, string[] tokens)
        {
            return tokens.Any(token => file.Contains(token));
        }
    }

    /// <summary>
    /// Checks that privacy settings default to off, so no more data is processed than the data subject chose.
    /// </summary>
    internal sealed class GdprPrivacyByDefaultCollector : GdprCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports.
        /// </summary>
        private const int MaxFindings = 25;

        /// <summary>
        /// Matches a line that turns something on, so only a line that assigns true is split into the segments of the
        /// names it holds.
        /// </summary>
        private static readonly Regex AssignedTruePattern = new Regex(
            @"(?:=|:)\s*true\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The prefixes that start a comment line, which documents a setting rather than declaring one.
        /// </summary>
        private static readonly string[] CommentPrefixes = { "//", "/*", "*", "#", "<!--" };

        /// <summary>
        /// The extensions in which <c>name: true</c> is a named argument of a call and not a key of a literal.
        /// </summary>
        private static readonly string[] NamedArgumentExtensions = { ".cs", ".swift", ".kt", ".kts" };

        /// <summary>
        /// The opt-out markers that are written as two adjacent segments of a setting name.
        /// </summary>
        private static readonly HashSet<string> OptOutSegmentPairs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "optout", "optedout"
        };

        /// <summary>
        /// The words that mark a setting name as an opt-out flag, matched as a whole segment of the name. For such a
        /// flag, true switches the processing off, so it is the privacy-protective state.
        /// </summary>
        private static readonly HashSet<string> OptOutSegments = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "optout", "optedout", "unsubscribed", "suppressed", "disabled"
        };

        /// <summary>
        /// The privacy toggles that are written as two adjacent segments of a setting name.
        /// </summary>
        private static readonly HashSet<string> PrivacySegmentPairs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "sharedata", "analyticsconsent"
        };

        /// <summary>
        /// The privacy toggles a setting name can carry, matched only as a whole segment of the name.
        /// </summary>
        private static readonly HashSet<string> PrivacySegments = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "marketing", "tracking", "advertising", "profiling", "newsletter", "consent"
        };

        /// <summary>
        /// Matches the text before an assignment when it is a member or index access on an existing object
        /// (<c>settings.Flag</c>, <c>flags["X"]</c>), which sets state at run time. A member of <c>this</c>, <c>self</c> or
        /// <c>base</c> is the object declaring its own default, so it is not matched. A bare name, a typed declaration and
        /// an initializer entry such as <c>["X"] = true</c> inside an object creation are not matched either.
        /// </summary>
        private static readonly Regex RuntimeAssignmentTargetPattern = new Regex(
            @"^\s*(?!(?:this|self|base)\b)[A-Za-z_@$][A-Za-z0-9_@$]*(?:\.[A-Za-z_@$][A-Za-z0-9_@$]*|\[[^\]]*\])+\s*$",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprPrivacyByDefaultCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-PRIVACY-BY-DEFAULT";

        /// <summary>
        /// Reports every privacy-related setting that is on unless the data subject turns it off.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int total = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                // A test fixture is not a runtime default: a flag catalog guard names marketing flags to prove the
                // catalog, so the path rule the other framework collectors use also applies here.
                if (TestSourcePath.IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!IsPrivacySettingDefaultOn(lines[i], file.Path))
                    {
                        continue;
                    }

                    total++;
                    if (result.Findings.Count < MaxFindings)
                    {
                        result.Findings.Add(InFile(
                            file.Path,
                            i + 1,
                            FindingSeverity.High,
                            "A privacy-related setting defaults to true, so processing happens without an explicit choice."));
                    }
                }
            }

            if (total > MaxFindings)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The scan stopped listing defaulted settings after " + MaxFindings + "; " + (total - MaxFindings) + " more were found.",
                    null));
            }

            if (total > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            Pass(result, "No marketing, tracking, advertising, profiling, newsletter, sharing or consent setting defaults to true.");
        }

        /// <summary>
        /// Tells whether a setting name carries a privacy toggle as a whole segment. A name that also carries an opt-out
        /// marker (<c>marketingOptOut</c>) is an opt-out flag: true turns the processing off, so it is not reported.
        /// </summary>
        /// <param name="name">The setting name, or null when no name could be read.</param>
        /// <returns>True when the name is a privacy setting.</returns>
        internal static bool IsPrivacyName(string? name)
        {
            if (name == null)
            {
                return false;
            }

            List<string> segments = SegmentsOf(name);
            return !RemovesTrackingParameters(segments) && HasProcessingDefault(segments);
        }

        /// <summary>
        /// Adds the segment being read to the list and starts a new one.
        /// </summary>
        /// <param name="segments">The segments read so far.</param>
        /// <param name="current">The segment being read.</param>
        private static void Flush(List<string> segments, StringBuilder current)
        {
            if (current.Length > 0)
            {
                segments.Add(current.ToString());
                current.Clear();
            }
        }

        /// <summary>Checks a setting name for a privacy switch without an opt-out marker.</summary>
        /// <param name="segments">The words in the setting name in source order.</param>
        /// <returns>True when enabling the switch starts processing personal data.</returns>
        private static bool HasProcessingDefault(List<string> segments)
        {
            bool hasPrivacySegment = false;
            bool hasOptOutMarker = false;
            for (int i = 0; i < segments.Count; i++)
            {
                if (PrivacySegments.Contains(segments[i]))
                {
                    hasPrivacySegment = true;
                }

                if (i + 1 < segments.Count && PrivacySegmentPairs.Contains(segments[i] + segments[i + 1]))
                {
                    hasPrivacySegment = true;
                }

                if (OptOutSegments.Contains(segments[i]))
                {
                    hasOptOutMarker = true;
                }

                if (i + 1 < segments.Count && OptOutSegmentPairs.Contains(segments[i] + segments[i + 1]))
                {
                    hasOptOutMarker = true;
                }
            }

            return hasPrivacySegment && !hasOptOutMarker;
        }

        /// <summary>
        /// Tells whether a character can be part of a setting name: a letter, a digit or the punctuation a name may hold.
        /// </summary>
        /// <param name="value">The character to read.</param>
        /// <returns>True when the character can be part of a name.</returns>
        private static bool IsNameCharacter(char value)
        {
            return char.IsLetterOrDigit(value) || value == '_' || value == '.' || value == '$' || value == '@';
        }

        /// <summary>
        /// Tells whether <c>name: true</c> in a file is a named argument of a call, which it is in C#, Swift and Kotlin
        /// and is not in a JavaScript, TypeScript or Python object literal.
        /// </summary>
        /// <param name="path">The repository relative path of the file.</param>
        /// <returns>True when the colon names an argument.</returns>
        private static bool IsNamedArgumentLanguage(string path)
        {
            return NamedArgumentExtensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Tells whether a line turns on a setting whose name carries a privacy toggle as a whole segment, so an
        /// internal operational flag such as an analytics rollup job is not read as a user privacy setting. A comment
        /// documents a setting without declaring it, a <c>name: true</c> in C#, Swift or Kotlin is a named argument of a
        /// call, and a <c>settings.Flag = true;</c> statement sets state at run time, so none of the three is a default.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <param name="path">The repository relative path of the file, which decides how <c>name: true</c> reads.</param>
        /// <returns>True when a privacy setting on the line is assigned true.</returns>
        private static bool IsPrivacySettingDefaultOn(string line, string path)
        {
            string trimmed = line.TrimStart();
            if (CommentPrefixes.Any(prefix => trimmed.StartsWith(prefix, StringComparison.Ordinal)))
            {
                return false;
            }

            bool colonIsNamedArgument = IsNamedArgumentLanguage(path);
            foreach (int index in AssignedTruePattern.ReadMatches(line).Select(match => match.Index))
            {
                if (colonIsNamedArgument && line[index] == ':')
                {
                    continue;
                }

                if (RuntimeAssignmentTargetPattern.CheckedIsMatch(line.Substring(0, index)))
                {
                    continue;
                }

                if (IsPrivacyName(NameBeforeAssignment(line, index)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Reads the name that the assignment operator at <paramref name="index"/> turns on: the identifier or the
        /// quoted key just before the operator. The privacy word must therefore belong to the setting that is assigned
        /// true, so a privacy flag set to false on the same line as an operational flag set to true is not read as on.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <param name="index">The index of the assignment operator.</param>
        /// <returns>The assigned name, or null when the line holds none.</returns>
        private static string? NameBeforeAssignment(string line, int index)
        {
            int end = PreviousNameEnd(line, index);
            if (end < 0)
            {
                return null;
            }

            char last = line[end];
            if (last == ']')
            {
                int bracket = line.LastIndexOf('[', end);
                return bracket < 0 ? null : line.Substring(bracket + 1, end - bracket - 1);
            }

            if (last == '"' || last == '\'')
            {
                int quote = line.LastIndexOf(last, end - 1);
                return quote < 0 ? null : line.Substring(quote + 1, end - quote - 1);
            }

            int start = end;
            while (start >= 0 && IsNameCharacter(line[start]))
            {
                start--;
            }

            return start == end ? null : line.Substring(start + 1, end - start);
        }

        private static int PreviousNameEnd(string line, int index)
        {
            int end = SkipSpaces(line, index - 1);
            // A property declaration puts its accessors between the name and the default.
            while (end >= 0 && line[end] == '}')
            {
                int brace = line.LastIndexOf('{', end);
                if (brace < 0)
                {
                    return -1;
                }

                end = SkipSpaces(line, brace - 1);
            }
            return end;
        }

        /// <summary>Recognizes a setting dedicated to removing tracking parameters.</summary>
        /// <param name="segments">The words in the setting name in source order.</param>
        /// <returns>True only for the removal setting alone. Compound names still require a privacy check.</returns>
        private static bool RemovesTrackingParameters(List<string> segments)
        {
            return segments.Count == 3
                && (string.Equals(segments[0], "remove", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(segments[0], "strip", StringComparison.OrdinalIgnoreCase))
                && string.Equals(segments[1], "tracking", StringComparison.OrdinalIgnoreCase)
                && string.Equals(segments[2], "parameters", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Splits a line into the word segments of the names it holds, so a toggle is matched as a whole segment and not
        /// as a substring: <c>ANALYTICS_ROLLUP_ENABLED</c> holds <c>analytics</c> and <c>rollup</c> but no privacy
        /// toggle, while <c>AnalyticsConsent</c> holds <c>consent</c>.
        /// </summary>
        /// <param name="line">The line to split.</param>
        /// <returns>The segments, in the order they appear.</returns>
        private static List<string> SegmentsOf(string line)
        {
            List<string> segments = new List<string>();
            StringBuilder current = new StringBuilder();
            for (int i = 0; i < line.Length; i++)
            {
                char value = line[i];
                if (!char.IsLetterOrDigit(value))
                {
                    Flush(segments, current);
                    continue;
                }

                if (current.Length > 0)
                {
                    char previous = line[i - 1];
                    bool startsSegment = char.IsUpper(value)
                        && (char.IsLower(previous) || char.IsDigit(previous)
                            || (char.IsUpper(previous) && i + 1 < line.Length && char.IsLower(line[i + 1])));
                    if (startsSegment)
                    {
                        Flush(segments, current);
                    }
                }

                current.Append(value);
            }

            Flush(segments, current);
            return segments;
        }

        private static int SkipSpaces(string line, int end)
        {
            while (end >= 0 && char.IsWhiteSpace(line[end]))
            {
                end--;
            }
            return end;
        }
    }

    /// <summary>
    /// Checks that a privacy notice exists, and asks a person to review its wording.
    /// </summary>
    internal sealed class GdprPrivacyNoticeCollector : GdprCollector
    {
        /// <summary>
        /// Matches a web address whose path names a privacy notice.
        /// </summary>
        private static readonly Regex PrivacyUrlPattern = new Regex(
            @"https?://[^\s""'<>\)\]]*privacy[^\s""'<>\)\]]*",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprPrivacyNoticeCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-PRIVACY-NOTICE";

        /// <summary>
        /// Fails when no notice exists, and asks a person to review the wording when one does.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (string filePath in Scan.Files.Select(file => file.Path))
            {
                string path = filePath.ToLowerInvariant();
                if (path.IndexOf("privacy", StringComparison.Ordinal) < 0
                    || (path.IndexOf("notice", StringComparison.Ordinal) < 0 && path.IndexOf("policy", StringComparison.Ordinal) < 0))
                {
                    continue;
                }

                NeedsHuman(result);
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "document",
                    Description = "A privacy notice is held in the repository; a person must confirm its wording.",
                    FilePath = filePath,
                    line = 0
                });
                AddChecklist(result);
                return;
            }

            foreach (ScannedFile file in Scan.Files)
            {
                Match match = PrivacyUrlPattern.CheckedMatch(file.Text);
                if (!match.Success)
                {
                    continue;
                }

                NeedsHuman(result);
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "url",
                    Description = "A privacy notice URL is referenced by the project; a person must open it and review the wording.",
                    FilePath = file.Path,
                    line = file.LineOf(match.Value)
                });
                AddChecklist(result);
                return;
            }

            result.status = ControlStatus.Fail;
            result.Findings.Add(AtFirstPersonalData(
                FindingSeverity.High,
                "No privacy notice and no privacy policy URL were found in the checkout."));
        }

        /// <summary>
        /// Adds the wording review the notice needs.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        private static void AddChecklist(ControlResult result)
        {
            result.HumanEvidenceChecklist.Add("Confirm the privacy notice states the controller's identity and contact details (Article 13(1)(a)).");
            result.HumanEvidenceChecklist.Add("Confirm it names every purpose, lawful basis, recipient and third-country transfer in the data inventory.");
            result.HumanEvidenceChecklist.Add("Confirm it states the retention periods and every data-subject right, including the right to complain to a supervisory authority.");
            result.HumanEvidenceChecklist.Add("Confirm it gives the DPO contact details and the date of its last review.");
        }
    }

    /// <summary>
    /// Assembles the GDPR controls in catalog order.
    /// </summary>
    internal static class GdprCollectorFactory
    {
        /// <summary>
        /// Creates the collectors for one checkout.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <returns>The collectors, in the order the controls appear in the catalog.</returns>
        public static IReadOnlyList<IComplianceCollector> Create(GdprProjectScan scan)
        {
            return new List<IComplianceCollector>
            {
                new GdprDataInventoryCollector(scan),
                new GdprLawfulBasisCollector(scan),
                new GdprDataSubjectRightCollector(scan, "GDPR-DSR-ACCESS", "access", new[] { "gdpr/access", "datasubjectaccess", "rightofaccess", "requestmydata", "downloadmydata", "accessrequest" }),
                new GdprDataSubjectRightCollector(scan, "GDPR-DSR-RECTIFICATION", "rectification", new[] { "gdpr/rectify", "rectification", "rectifymydata", "correctmydata", "updatepersonaldata" }),
                new GdprDataSubjectRightCollector(scan, "GDPR-DSR-ERASURE", "erasure", new[] { "gdpr/erase", "erasure", "righttobeforgotten", "deletemydata", "deletepersonaldata", "erasepersonaldata" }),
                new GdprDataSubjectRightCollector(scan, "GDPR-DSR-PORTABILITY", "portability", new[] { "gdpr/export", "portability", "dataportability", "exportmydata", "exportpersonaldata", "exportdata", "machinereadable" }),
                new GdprDataSubjectRightCollector(scan, "GDPR-DSR-OBJECTION", "objection", new[] { "gdpr/object", "objection", "objectprocessing", "restrictprocessing", "optoutofprocessing" }),
                new GdprRetentionJobCollector(scan),
                new GdprLogPiiCollector(scan),
                new GdprTransferCollector(scan),
                new GdprBreachNotificationCollector(scan),
                new GdprPrivacyByDefaultCollector(scan),
                new GdprPrivacyNoticeCollector(scan),
                new GdprRopaCollector(scan),
                new GdprProcessorDpaCollector(scan),
                new GdprDpiaCollector(scan),
                new GdprDpoCollector(scan)
            };
        }
    }
}
