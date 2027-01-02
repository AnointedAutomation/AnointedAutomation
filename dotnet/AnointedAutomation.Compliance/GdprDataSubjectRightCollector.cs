// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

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
}
