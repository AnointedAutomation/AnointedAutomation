// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.AiUseGuard.Policy
{
    /// <summary>
    /// Writes an organization's AI-use policy as Markdown from <see cref="PolicyOptions"/> and a
    /// <see cref="PolicyText"/> table: the purpose, the scope and the data classes a prompt may hold, the approved
    /// tools, the data that never goes into a prompt with the categories the guard masks, human review, disclosure,
    /// incident response, training and the review and owner. It is a pure function with no clock and no IO, so the same
    /// options and text always give the same document, byte for byte, and it never leaves an unresolved token for the caller to fill.
    /// </summary>
    /// <remarks>
    /// The title, the effective and owner line and the nine section headings are fixed, one blank line between blocks,
    /// <c>\n</c> line endings and one <c>\n</c> at the end. A list keeps the order the caller gave. The last line always
    /// says the document is a starting template and not legal advice. When no data class is allowed, "Scope" says
    /// <c>No data class is approved for prompts.</c> instead of ending its lead-in with an empty list.
    /// </remarks>
    public static class PolicyTemplateGenerator
    {
        private const string TokenClose = "}}";
        private const string TokenOpen = "{{";

        /// <summary>Writes the policy.</summary>
        /// <param name="options">The organization's values. Not null.</param>
        /// <param name="text">The wording of every section. Not null; <see cref="PolicyText.English"/> for English.</param>
        /// <returns>The whole policy as Markdown, with no unresolved token.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> or <paramref name="text"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The text left a <c>{{token}}</c> without a value.</exception>
        public static string Generate(PolicyOptions options, PolicyText text)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            Dictionary<string, string> values = Values(options);
            StringBuilder markdown = new StringBuilder(4096);
            Line(markdown, Fill("# AI Use Policy: {{organizationName}}", values));
            Line(markdown, string.Empty);
            Line(markdown, Fill("Effective {{effectiveDate}}. Owner: {{ownerRole}}.", values));
            Line(markdown, string.Empty);

            Section(markdown, "Purpose", text.Purpose, values);
            Section(markdown, "Scope", text.Scope, values);
            Section(markdown, "Approved tools", text.ApprovedTools, values);
            Section(markdown, "Data we never enter", text.DataWeNeverEnter, values);
            Section(markdown, "Human review of AI output", text.HumanReview, values);
            Section(markdown, "Disclosure", text.Disclosure, values);
            Section(markdown, "Incident response", text.IncidentResponse, values);
            Section(markdown, "Training", text.Training, values);
            Section(markdown, "Review and ownership", text.ReviewAndOwnership, values);
            Block(markdown, Fill(text.Footer, values));

            string document = markdown.ToString();
            RejectToken(document);
            return document;
        }

        /// <summary>Writes the allowed data classes, or the sentence that no class is approved.</summary>
        /// <param name="dataClasses">Every data class.</param>
        /// <returns>The bullets, or the no-allowed-class sentence.</returns>
        private static string Allowed(IReadOnlyList<DataClass> dataClasses)
        {
            string bullets = Classes(dataClasses, DataClassRule.Allowed);
            if (bullets.Length == 0)
            {
                return "No data class is approved for prompts.";
            }

            return bullets;
        }

        /// <summary>Writes a block and its line ending, so a body without a final newline still ends the block.</summary>
        /// <param name="builder">The document.</param>
        /// <param name="block">The text of the block.</param>
        private static void Block(StringBuilder builder, string block)
        {
            builder.Append(block);
            if (block.Length == 0 || block[block.Length - 1] != '\n')
            {
                builder.Append('\n');
            }
        }

        /// <summary>Writes a list of names as Markdown bullets, in the order given.</summary>
        /// <param name="values">The names. Not empty.</param>
        /// <returns>The bullets, one per line.</returns>
        private static string Bullets(IReadOnlyList<string> values)
        {
            StringBuilder text = new StringBuilder(values.Count * 40);
            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0)
                {
                    text.Append('\n');
                }

                text.Append("- ");
                text.Append(values[i]);
            }

            return text.ToString();
        }

        /// <summary>Writes the data classes with one rule as bullets, in the order given.</summary>
        /// <param name="dataClasses">Every data class.</param>
        /// <param name="rule">The rule to keep.</param>
        /// <returns>The bullets, one per line.</returns>
        private static string Classes(IReadOnlyList<DataClass> dataClasses, DataClassRule rule)
        {
            StringBuilder text = new StringBuilder(dataClasses.Count * 60);
            bool first = true;
            for (int i = 0; i < dataClasses.Count; i++)
            {
                DataClass item = dataClasses[i];
                if (item.Rule != rule)
                {
                    continue;
                }

                if (!first)
                {
                    text.Append('\n');
                }

                text.Append("- ");
                text.Append(item.Name);
                text.Append(": ");
                text.Append(item.Description);
                first = false;
            }

            return text.ToString();
        }

        /// <summary>Fills every token in one template.</summary>
        /// <param name="template">The template.</param>
        /// <param name="values">The token values.</param>
        /// <returns>The filled text.</returns>
        private static string Fill(string template, Dictionary<string, string> values)
        {
            string filled = template;
            foreach (KeyValuePair<string, string> value in values)
            {
                filled = filled.Replace(value.Key, value.Value, StringComparison.Ordinal);
            }

            return filled;
        }

        /// <summary>Writes the guarded categories, or the sentence that no guard is configured.</summary>
        /// <param name="categories">The categories. May be empty.</param>
        /// <returns>The bullets, or the no-guard sentence.</returns>
        private static string Guarded(IReadOnlyList<string> categories)
        {
            if (categories.Count == 0)
            {
                return "No automatic guard is configured.";
            }

            return Bullets(categories);
        }

        /// <summary>Writes one Markdown line and its newline.</summary>
        /// <param name="builder">The document.</param>
        /// <param name="text">The line, or an empty string for a blank line.</param>
        private static void Line(StringBuilder builder, string text)
        {
            builder.Append(text);
            builder.Append('\n');
        }

        /// <summary>Fails the call when a token had no value, so a draft never carries <c>{{name}}</c> to a reader.</summary>
        /// <param name="document">The finished document.</param>
        /// <exception cref="InvalidOperationException">The document holds an unfilled token.</exception>
        private static void RejectToken(string document)
        {
            int start = document.IndexOf(TokenOpen, StringComparison.Ordinal);
            if (start < 0)
            {
                return;
            }

            int close = document.IndexOf(TokenClose, start, StringComparison.Ordinal);
            string token;
            if (close < 0)
            {
                token = document.Substring(start);
            }
            else
            {
                token = document.Substring(start, close + TokenClose.Length - start);
            }

            throw new InvalidOperationException(
                "The policy text left the token '" + token + "' without a value; every token needs a value from the options.");
        }

        /// <summary>Writes one section: its heading, a blank line, the filled body and a blank line.</summary>
        /// <param name="builder">The document.</param>
        /// <param name="heading">The heading after "## ".</param>
        /// <param name="template">The body template.</param>
        /// <param name="values">The token values.</param>
        private static void Section(StringBuilder builder, string heading, string template, Dictionary<string, string> values)
        {
            Line(builder, "## " + heading);
            Line(builder, string.Empty);
            Block(builder, Fill(template, values));
            Line(builder, string.Empty);
        }

        /// <summary>Builds the value of every token from the options.</summary>
        /// <param name="options">The organization's values.</param>
        /// <returns>The token-to-value map.</returns>
        private static Dictionary<string, string> Values(PolicyOptions options)
        {
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            values.Add("{{organizationName}}", options.OrganizationName);
            values.Add("{{effectiveDate}}", options.effectiveDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            values.Add("{{ownerRole}}", options.OwnerRole);
            values.Add("{{contactRole}}", options.ContactRole);
            values.Add("{{reviewIntervalMonths}}", options.reviewIntervalMonths.ToString(CultureInfo.InvariantCulture));
            values.Add("{{approvedTools}}", Bullets(options.ApprovedTools));
            values.Add("{{allowedClasses}}", Allowed(options.DataClasses));
            values.Add("{{forbiddenClasses}}", Classes(options.DataClasses, DataClassRule.Forbidden));
            values.Add("{{guardedCategories}}", Guarded(options.GuardedCategories));
            return values;
        }
    }
}
