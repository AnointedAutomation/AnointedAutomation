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
        /// <param name="rest">
        /// The message, line, column, source and optional element and heading text: message, line, column, source,
        /// elementText and headingText in that order.
        /// </param>
        /// <exception cref="ArgumentException">
        /// A string is null or blank, the status, impact or source is None, or the line or column is below 1.
        /// </exception>
        public A11yFinding(
            string ruleId,
            A11yStatus status,
            A11yImpact impact,
            string pageUrl,
            string path,
            string snippet,
            params object?[] rest)
        {
            RequireText(ruleId, "A finding needs a rule id.", nameof(ruleId));
            if (status == A11yStatus.None)
            {
                throw new ArgumentException("A finding needs a status of Failed or NeedsReview.", nameof(status));
            }
            if (impact == A11yImpact.None)
            {
                throw new ArgumentException("A finding needs an impact.", nameof(impact));
            }
            RequireText(pageUrl, "A finding needs a page URL.", nameof(pageUrl));
            RequireText(path, "A finding needs the selector path of the element.", nameof(path));
            RequireText(snippet, "A finding needs an HTML snippet.", nameof(snippet));

            (string message, int restLine, int restColumn, A11ySource restSource, string? elementText, string? headingText) = ParseRest(rest);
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
            this.line = restLine;
            this.column = restColumn;
            this.source = restSource;
            ElementText = elementText;
            HeadingText = headingText;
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

        private static (string Message, int Line, int Column, A11ySource Source, string? ElementText, string? HeadingText) ParseRest(object?[] rest)
        {
            if (rest == null || rest.Length < 4 || rest.Length > 6)
            {
                throw new ArgumentException("A finding needs message, line, column and source, with optional element and heading text.", nameof(rest));
            }

            string message = RestRequiredText(rest[0], "A finding needs a message.", "message");
            int line = RestPositiveInt(rest[1], "A finding line is 1-based.", "line");
            int column = RestPositiveInt(rest[2], "A finding column is 1-based.", "column");
            A11ySource source = RestSource(rest[3]);
            string? elementText = rest.Length > 4 ? RestOptionalText(rest[4], "elementText") : null;
            string? headingText = rest.Length > 5 ? RestOptionalText(rest[5], "headingText") : null;
            return (message, line, column, source, elementText, headingText);
        }

        private static void RequireText(string? value, string message, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(message, parameterName);
            }
        }

        private static string? RestOptionalText(object? value, string parameterName)
        {
            if (value == null)
            {
                return null;
            }
            if (value is not string text)
            {
                throw new ArgumentException("A finding optional text must be a string or null.", parameterName);
            }
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }

        private static int RestPositiveInt(object? value, string message, string parameterName)
        {
            if (value is not int number || number < 1)
            {
                throw new ArgumentException(message, parameterName);
            }
            return number;
        }

        private static string RestRequiredText(object? value, string message, string parameterName)
        {
            if (value is not string text)
            {
                throw new ArgumentException(message, parameterName);
            }
            RequireText(text, message, parameterName);
            return text;
        }

        private static A11ySource RestSource(object? source)
        {
            if (source is not A11ySource parsed || parsed == A11ySource.None)
            {
                throw new ArgumentException("A finding needs a source.", nameof(source));
            }
            return parsed;
        }
    }
}
