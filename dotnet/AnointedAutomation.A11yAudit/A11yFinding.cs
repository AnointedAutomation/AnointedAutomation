// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Net;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// One accessibility result on one page: which rule failed or needs review, how much it matters, the element it
    /// concerns, an escaped HTML snippet of that element, the visible words near it and the plain-language message. A
    /// finding is a typed result, never an exception: a failed audit is a finding, not a throw.
    /// </summary>
    public sealed class A11yFinding
    {

        /// <summary>The longest snippet kept, in characters, after escaping.</summary>
        public const int MaxSnippetLength = 200;

        /// <summary>Creates a finding.</summary>
        /// <param name="ruleId">Stable kebab-case rule id, for example <c>img-alt</c>. Not null or blank.</param>
        /// <param name="status">The outcome. <see cref="A11yStatus.None"/> is rejected.</param>
        /// <param name="impact">How much it matters. <see cref="A11yImpact.None"/> is rejected.</param>
        /// <param name="pageUrl">The absolute URL of the page. Not null or blank.</param>
        /// <param name="path">
        /// The selector path of the element, for example <c>html &gt; body &gt; img:nth-of-type(1)</c>. Not null or blank.
        /// </param>
        /// <param name="snippet">
        /// The element's HTML. It is HTML-escaped, then cut to <see cref="MaxSnippetLength"/> characters with no ellipsis
        /// added, so a report cannot inject markup. Not null or blank.
        /// </param>
        /// <param name="details">
        /// The message, 1-based line and column, source, and optional element text and heading text.
        /// </param>
        /// <exception cref="ArgumentException">
        /// A string is null or blank, the status, impact or source is None, or the line or column is below 1.
        /// </exception>
        public A11yFinding(string ruleId, A11yStatus status, A11yImpact impact, string pageUrl, string path, string snippet, params object?[] details)
        {
            RequireText(ruleId, "A finding needs a rule id.");
            RequireStatus(status);
            RequireImpact(impact);
            RequireText(pageUrl, "A finding needs a page URL.");
            RequireText(path, "A finding needs the selector path of the element.");
            RequireText(snippet, "A finding needs an HTML snippet.");
            ReadDetails(details, out string message, out int lineValue, out int columnValue, out A11ySource sourceValue, out string? elementText, out string? headingText);

            string escaped = WebUtility.HtmlEncode(snippet);
            if (escaped.Length > MaxSnippetLength)
            {
                escaped = escaped.Substring(0, MaxSnippetLength);
            }

            RuleId = ruleId;
            this.status = status;
            this.impact = impact;
            PageUrl = pageUrl;
            Path = path;
            Snippet = escaped;
            Message = message;
            this.line = lineValue;
            this.column = columnValue;
            this.source = sourceValue;
            ElementText = string.IsNullOrWhiteSpace(elementText) ? null : elementText;
            HeadingText = string.IsNullOrWhiteSpace(headingText) ? null : headingText;
        }

        /// <summary>The 1-based source column of the element's start tag.</summary>
        public int column { get; }

        /// <summary>The element's own visible text, or null when it has none. The report reads it first for its place.</summary>
        public string? ElementText { get; }

        /// <summary>The text of the nearest heading before the element, or null when there is none.</summary>
        public string? HeadingText { get; }

        /// <summary>How much the finding blocks a person.</summary>
        public A11yImpact impact { get; }

        /// <summary>The 1-based source line of the element's start tag.</summary>
        public int line { get; }

        /// <summary>Plain-language explanation and fix.</summary>
        public string Message { get; }

        /// <summary>The absolute URL of the page.</summary>
        public string PageUrl { get; }

        /// <summary>The selector path of the element, from <c>html</c> down.</summary>
        public string Path { get; }

        /// <summary>Stable kebab-case rule id, for example <c>img-alt</c>.</summary>
        public string RuleId { get; }

        /// <summary>The escaped, length-capped HTML snippet of the element.</summary>
        public string Snippet { get; }

        /// <summary>Where the finding came from.</summary>
        public A11ySource source { get; }

        /// <summary>Whether the rule failed or needs review.</summary>
        public A11yStatus status { get; }

        /// <summary>Renders the finding as <c>[impact] ruleId: message (path)</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            return "[" + impact + "] " + RuleId + ": " + Message + " (" + Path + ")";
        }

        private static void ReadDetails(object?[] details, out string message, out int lineValue, out int columnValue, out A11ySource sourceValue, out string? elementText, out string? headingText)
        {
            if (details == null || details.Length < 4 || details.Length > 6)
            {
                throw new ArgumentException("A finding needs a message, line, column, source and optional texts.", nameof(details));
            }
            message = RequireText(details[0] as string, "A finding needs a message.");
            lineValue = RequirePosition(ReadInt(details[1]), "A finding line is 1-based.");
            columnValue = RequirePosition(ReadInt(details[2]), "A finding column is 1-based.");
            sourceValue = ReadSource(details[3]);
            RequireSource(sourceValue);
            elementText = details.Length > 4 ? details[4] as string : null;
            headingText = details.Length > 5 ? details[5] as string : null;
        }

        private static int ReadInt(object? value)
        {
            if (value is int number)
            {
                return number;
            }
            throw new ArgumentException("A finding line and column must be numbers.");
        }

        private static A11ySource ReadSource(object? value)
        {
            if (value is A11ySource source)
            {
                return source;
            }
            throw new ArgumentException("A finding needs a source.");
        }

        private static void RequireImpact(A11yImpact impact)
        {
            if (impact == A11yImpact.None)
            {
                throw new ArgumentException("A finding needs an impact.", nameof(impact));
            }
        }

        private static int RequirePosition(int value, string message)
        {
            if (value < 1)
            {
                throw new ArgumentException(message, nameof(value));
            }
            return value;
        }

        private static void RequireSource(A11ySource source)
        {
            if (source == A11ySource.None)
            {
                throw new ArgumentException("A finding needs a source.", nameof(source));
            }
        }

        private static void RequireStatus(A11yStatus status)
        {
            if (status == A11yStatus.None)
            {
                throw new ArgumentException("A finding needs a status of Failed or NeedsReview.", nameof(status));
            }
        }

        private static string RequireText(string? value, string message)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(message, nameof(value));
            }
            return value;
        }
}
}
