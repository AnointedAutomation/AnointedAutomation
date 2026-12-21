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

        /// <summary>Creates a finding with a source location and no surrounding text.</summary>
        public A11yFinding(string ruleId, (A11yStatus Status, A11yImpact Impact, A11ySource Source) classification,
            string pageUrl, string path, string snippet, string message, (int Line, int Column) location)
            : this(ruleId, classification.Status, classification.Impact, pageUrl, path, snippet, message,
                location.Line, location.Column, classification.Source)
        {
        }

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
        /// <param name="message">Plain-language explanation and fix. Not null or blank.</param>
        /// <param name="line">The 1-based source line of the element's start tag. At least 1.</param>
        /// <param name="column">The 1-based source column of the element's start tag. At least 1.</param>
        /// <param name="source">Where the finding came from. <see cref="A11ySource.None"/> is rejected.</param>
        /// <param name="elementText">
        /// The element's own visible text, from <c>TextContent()</c>. Blank or null when the element has no text, for
        /// example an image.
        /// </param>
        /// <param name="headingText">
        /// The text of the nearest heading before the element, so a report can say where a wordless element sits. Blank or
        /// null when the page has no such heading.
        /// </param>
        /// <exception cref="ArgumentException">
        /// A string is null or blank, the status, impact or source is None, or the line or column is below 1.
        /// </exception>
        [System.Text.Json.Serialization.JsonConstructor]
        public A11yFinding(
            string ruleId,
            A11yStatus status,
            A11yImpact impact,
            string pageUrl,
            string path,
            string snippet,
            string message,
            int line,
            int column,
            A11ySource source,
            string? elementText = null,
            string? headingText = null)
        {
            if (string.IsNullOrWhiteSpace(ruleId))
            {
                throw new ArgumentException("A finding needs a rule id.", nameof(ruleId));
            }
            if (status == A11yStatus.None)
            {
                throw new ArgumentException("A finding needs a status of Failed or NeedsReview.", nameof(status));
            }
            if (impact == A11yImpact.None)
            {
                throw new ArgumentException("A finding needs an impact.", nameof(impact));
            }
            if (string.IsNullOrWhiteSpace(pageUrl))
            {
                throw new ArgumentException("A finding needs a page URL.", nameof(pageUrl));
            }
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A finding needs the selector path of the element.", nameof(path));
            }
            if (string.IsNullOrWhiteSpace(snippet))
            {
                throw new ArgumentException("A finding needs an HTML snippet.", nameof(snippet));
            }
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("A finding needs a message.", nameof(message));
            }
            ValidateLocation(line, column, source);

            string escaped = EscapeSnippet(snippet);

            RuleId = ruleId;
            this.status = status;
            this.impact = impact;
            PageUrl = pageUrl;
            Path = path;
            Snippet = escaped;
            Message = message;
            this.line = line;
            this.column = column;
            this.source = source;
            ElementText = string.IsNullOrWhiteSpace(elementText) ? null : elementText;
            HeadingText = string.IsNullOrWhiteSpace(headingText) ? null : headingText;
        }

        /// <summary>The 1-based source column of the element's start tag.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public int column { get; }

        /// <summary>The element's own visible text, or null when it has none. The report reads it first for its place.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public string? ElementText { get; }

        /// <summary>The text of the nearest heading before the element, or null when there is none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public string? HeadingText { get; }

        /// <summary>How much the finding blocks a person.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public A11yImpact impact { get; }

        /// <summary>The 1-based source line of the element's start tag.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public int line { get; }

        /// <summary>Plain-language explanation and fix.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string Message { get; }

        /// <summary>The absolute URL of the page.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string PageUrl { get; }

        /// <summary>The selector path of the element, from <c>html</c> down.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Path { get; }

        /// <summary>Stable kebab-case rule id, for example <c>img-alt</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string RuleId { get; }

        /// <summary>The escaped, length-capped HTML snippet of the element.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string Snippet { get; }

        /// <summary>Where the finding came from.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public A11ySource source { get; }

        /// <summary>Whether the rule failed or needs review.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public A11yStatus status { get; }

        /// <summary>Renders the finding as <c>[impact] ruleId: message (path)</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            return "[" + impact + "] " + RuleId + ": " + Message + " (" + Path + ")";
        }

        private static string EscapeSnippet(string snippet)
        {
            string escaped = WebUtility.HtmlEncode(snippet);
            if (escaped.Length > MaxSnippetLength)
            {
                escaped = escaped.Substring(0, MaxSnippetLength);
            }
            return escaped;
        }

        private static void ValidateLocation(int line, int column, A11ySource source)
        {
            if (line < 1)
            {
                throw new ArgumentException("A finding line is 1-based.", nameof(line));
            }
            if (column < 1)
            {
                throw new ArgumentException("A finding column is 1-based.", nameof(column));
            }
            if (source == A11ySource.None)
            {
                throw new ArgumentException("A finding needs a source.", nameof(source));
            }
        }
    }
}
