// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Net;
using System.Text;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// Renders one <see cref="A11yReport"/> as HTML, Markdown or plain text. It only formats: every sentence comes from
    /// the report, so the three formats always carry the same content. The HTML is self-contained and accessible, with
    /// one language, landmarks, a skip link, headings in order, no scripts and no external resource.
    /// </summary>
    public static class A11yReportRenderer
    {
        /// <summary>The label before a finding's technical line.</summary>
        internal const string DeveloperLabel = "For your developer: ";

        /// <summary>The footer line of the HTML report.</summary>
        internal const string Footer = "Report made by Anointed Automation. Jesus is King.";

        /// <summary>The label before a finding's fix steps.</summary>
        internal const string HowToFixLabel = "How to fix: ";
        /// <summary>The title of the report in every format.</summary>
        internal const string Title = "Accessibility report";

        /// <summary>The label before the person a finding affects.</summary>
        internal const string WhoLabel = "Who it affects: ";

        /// <summary>Renders the report as a self-contained, accessible HTML document.</summary>
        /// <param name="report">The report to render. Not null.</param>
        /// <returns>The whole document, from the doctype to the closing <c>html</c> tag.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="report"/> is null.</exception>
        public static string ToHtml(A11yReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            StringBuilder html = new StringBuilder(8192);
            Line(html, "<!DOCTYPE html>");
            Line(html, "<html lang=\"en\">");
            Line(html, "<head>");
            Line(html, "<meta charset=\"utf-8\">");
            Line(html, "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
            Line(html, "<title>" + Encode(Title + " for " + report.SiteUrl) + "</title>");
            Line(html, "<style>");
            Line(html, "body{font-family:system-ui,-apple-system,\"Segoe UI\",Arial,sans-serif;color:#1a1a1a;background:#ffffff;line-height:1.6;margin:0;padding:1.5rem}");
            Line(html, "header,main,footer{max-width:52rem;margin:0 auto}");
            Line(html, "h1,h2,h3{line-height:1.3;margin:1.5rem 0 0.5rem}");
            Line(html, "p,li{margin:0 0 0.75rem}");
            Line(html, "li{margin-bottom:1.25rem}");
            Line(html, "a{color:#0645ad;text-decoration:underline}");
            Line(html, ".skip-link{display:inline-block;background:#1a1a1a;color:#ffffff;padding:0.5rem 1rem}");
            Line(html, ".dev{font-size:0.9rem}");
            Line(html, "ul,ol{padding-left:1.5rem}");
            Line(html, "</style>");
            Line(html, "</head>");
            Line(html, "<body>");
            Line(html, "<a class=\"skip-link\" href=\"#main\">Skip to the report</a>");
            Line(html, "<header>");
            Line(html, "<h1>" + Encode(Title) + "</h1>");
            Line(html, "<p>Site: " + Encode(report.SiteUrl) + "</p>");
            Line(html, "<p>Checked on " + DateText(report) + ".</p>");
            Line(html, "</header>");
            Line(html, "<main id=\"main\">");

            Line(html, "<h2>What we found</h2>");
            Line(html, "<p>" + Encode(report.Verdict) + "</p>");

            Line(html, "<h2>How much it matters</h2>");
            Line(html, "<ul>");
            RenderCountsHtml(html, report);
            Line(html, "</ul>");

            RenderTopFixesHtml(html, report);
            RenderPagesHtml(html, report);
            RenderCleanPagesHtml(html, report);
            RenderCannotCheckHtml(html, report);

            Line(html, "</main>");
            Line(html, "<footer>");
            Line(html, "<p>" + Encode(Footer) + "</p>");
            Line(html, "</footer>");
            Line(html, "</body>");
            Line(html, "</html>");
            return html.ToString();
        }

        /// <summary>Renders the report as Markdown.</summary>
        /// <param name="report">The report to render. Not null.</param>
        /// <returns>The Markdown document.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="report"/> is null.</exception>
        public static string ToMarkdown(A11yReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            StringBuilder markdown = new StringBuilder(8192);
            Line(markdown, "# " + Title);
            Line(markdown, string.Empty);
            Line(markdown, "Site: " + Escape(report.SiteUrl));
            Line(markdown, "Checked on: " + DateText(report));
            Line(markdown, string.Empty);

            Line(markdown, "## What we found");
            Line(markdown, string.Empty);
            Line(markdown, Escape(report.Verdict));
            Line(markdown, string.Empty);

            Line(markdown, "## How much it matters");
            Line(markdown, string.Empty);
            RenderCountsMarkdown(markdown, report);
            Line(markdown, string.Empty);

            RenderTopFixesMarkdown(markdown, report);
            RenderPagesMarkdown(markdown, report);
            RenderCleanPagesMarkdown(markdown, report);
            RenderCannotCheckMarkdown(markdown, report);

            return markdown.ToString();
        }

        /// <summary>Renders the report as plain text, for a terminal or an email.</summary>
        /// <param name="report">The report to render. Not null.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="report"/> is null.</exception>
        public static string ToText(A11yReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            StringBuilder text = new StringBuilder(8192);
            Line(text, Title.ToUpperInvariant());
            Line(text, "====================");
            Line(text, "Site: " + report.SiteUrl);
            Line(text, "Checked on: " + DateText(report));
            Line(text, string.Empty);

            Line(text, "WHAT WE FOUND");
            Line(text, "-------------");
            Line(text, report.Verdict);
            Line(text, string.Empty);

            Line(text, "HOW MUCH IT MATTERS");
            Line(text, "-------------------");
            RenderCountsText(text, report);
            Line(text, string.Empty);

            RenderTopFixesText(text, report);
            RenderPagesText(text, report);
            RenderCleanPagesText(text, report);
            RenderCannotCheckText(text, report);

            return text.ToString();
        }

        /// <summary>Writes the one line that lists the pages with no findings.</summary>
        /// <param name="report">The report.</param>
        /// <returns>The sentence, with the URLs joined by a comma.</returns>
        private static string CleanPagesLine(A11yReport report)
        {
            StringBuilder line = new StringBuilder(A11yReportBuilder.CleanPagesPrefix);
            for (int i = 0; i < report.CleanPages.Count; i++)
            {
                if (i > 0)
                {
                    line.Append(", ");
                }
                line.Append(report.CleanPages[i]);
            }
            line.Append('.');
            return line.ToString();
        }

        /// <summary>Writes the injected date in the ISO form, so no culture changes the report.</summary>
        /// <param name="report">The report.</param>
        /// <returns>The date, for example <c>2026-12-10</c>.</returns>
        private static string DateText(A11yReport report)
        {
            return report.generatedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>Escapes text for HTML.</summary>
        /// <param name="text">The text to escape. Not null.</param>
        /// <returns>The escaped text.</returns>
        private static string Encode(string text)
        {
            return WebUtility.HtmlEncode(text);
        }

        /// <summary>
        /// Escapes the Markdown characters a snippet or a page URL can carry, so user text can never break the markup:
        /// a backslash, the emphasis and list characters, brackets, angle brackets and the table bar.
        /// </summary>
        /// <param name="text">The text to escape. Not null.</param>
        /// <returns>The escaped text.</returns>
        private static string Escape(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            StringBuilder escaped = new StringBuilder(text.Length + 8);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (IsMarkdownSpecial(c))
                {
                    escaped.Append('\\');
                }
                escaped.Append(c);
            }

            return escaped.ToString();
        }

        /// <summary>Tells whether a character is a Markdown special character that must be escaped.</summary>
        /// <param name="c">The character to test.</param>
        /// <returns>True when the character must be escaped in Markdown output.</returns>
        private static bool IsMarkdownSpecial(char c)
        {
            return c == '\\' || c == '*' || c == '_' || c == '[' || c == ']' || c == '<' || c == '>' || c == '|';
        }

        /// <summary>Appends one line and its newline, so the output is the same on every operating system.</summary>
        /// <param name="builder">The builder to append to.</param>
        /// <param name="text">The line, or an empty string for a blank line.</param>
        private static void Line(StringBuilder builder, string text)
        {
            builder.Append(text);
            builder.Append('\n');
        }

        /// <summary>Writes a count of places in words a person reads.</summary>
        /// <param name="places">The count.</param>
        /// <returns><c>1 place</c> or <c>3 places</c>.</returns>
        private static string Places(int places)
        {
            return places == 1 ? "1 place" : places + " places";
        }

        /// <summary>Writes the HTML impact counts.</summary>
        /// <param name="html">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderCountsHtml(StringBuilder html, A11yReport report)
        {
            for (int i = 0; i < report.Counts.Count; i++)
            {
                Line(html, "<li>" + Encode(report.Counts[i].Word) + ": " + report.Counts[i].count + "</li>");
            }
        }

        /// <summary>Writes the Markdown impact counts.</summary>
        /// <param name="markdown">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderCountsMarkdown(StringBuilder markdown, A11yReport report)
        {
            for (int i = 0; i < report.Counts.Count; i++)
            {
                Line(markdown, "- " + Escape(report.Counts[i].Word) + ": " + report.Counts[i].count);
            }
        }

        /// <summary>Writes the plain-text impact counts.</summary>
        /// <param name="text">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderCountsText(StringBuilder text, A11yReport report)
        {
            for (int i = 0; i < report.Counts.Count; i++)
            {
                Line(text, report.Counts[i].Word + ": " + report.Counts[i].count);
            }
        }

        /// <summary>Writes the HTML fix-this-first list.</summary>
        /// <param name="html">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderTopFixesHtml(StringBuilder html, A11yReport report)
        {
            if (report.TopFixes.Count > 0)
            {
                Line(html, "<h2>Fix these first</h2>");
                Line(html, "<ol>");
                for (int i = 0; i < report.TopFixes.Count; i++)
                {
                    A11yReport.TopFix fix = report.TopFixes[i];
                    Line(html, "<li><strong>" + Encode(fix.WhatIsWrong) + "</strong> " + Places(fix.occurrences)
                        + ". " + Encode(fix.HowToFix) + "</li>");
                }
                Line(html, "</ol>");
            }
        }

        /// <summary>Writes the Markdown fix-this-first list.</summary>
        /// <param name="markdown">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderTopFixesMarkdown(StringBuilder markdown, A11yReport report)
        {
            if (report.TopFixes.Count > 0)
            {
                Line(markdown, "## Fix these first");
                Line(markdown, string.Empty);
                for (int i = 0; i < report.TopFixes.Count; i++)
                {
                    A11yReport.TopFix fix = report.TopFixes[i];
                    Line(markdown, (i + 1) + ". **" + Escape(fix.WhatIsWrong) + "** " + Places(fix.occurrences)
                        + ". " + Escape(fix.HowToFix));
                }
                Line(markdown, string.Empty);
            }
        }

        /// <summary>Writes the plain-text fix-this-first list.</summary>
        /// <param name="text">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderTopFixesText(StringBuilder text, A11yReport report)
        {
            if (report.TopFixes.Count > 0)
            {
                Line(text, "FIX THESE FIRST");
                Line(text, "---------------");
                for (int i = 0; i < report.TopFixes.Count; i++)
                {
                    A11yReport.TopFix fix = report.TopFixes[i];
                    Line(text, (i + 1) + ". " + fix.WhatIsWrong + " " + Places(fix.occurrences) + ".");
                    Line(text, "   " + fix.HowToFix);
                }
                Line(text, string.Empty);
            }
        }

        /// <summary>Writes the HTML page-by-page section.</summary>
        /// <param name="html">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderPagesHtml(StringBuilder html, A11yReport report)
        {
            if (report.Pages.Count > 0)
            {
                Line(html, "<h2>Page by page</h2>");
                for (int i = 0; i < report.Pages.Count; i++)
                {
                    A11yReport.PageSection page = report.Pages[i];
                    Line(html, "<h3>" + Encode(page.Url) + "</h3>");
                    if (page.Items.Count == 0)
                    {
                        Line(html, "<p>" + Encode(A11yReportBuilder.NeedsReviewOnlyPage) + "</p>");
                        continue;
                    }
                    Line(html, "<ul>");
                    for (int item = 0; item < page.Items.Count; item++)
                    {
                        A11yReport.ReportItem entry = page.Items[item];
                        Line(html, "<li>");
                        Line(html, "<p>" + Encode(entry.WhatIsWrong) + "</p>");
                        Line(html, "<p>" + Encode(entry.Where) + "</p>");
                        Line(html, "<p>" + Encode(WhoLabel + entry.WhoItAffects) + "</p>");
                        Line(html, "<p>" + Encode(HowToFixLabel + entry.HowToFix) + "</p>");
                        Line(html, "<p class=\"dev\">" + Encode(DeveloperLabel + entry.DeveloperLine) + "</p>");
                        Line(html, "</li>");
                    }
                    Line(html, "</ul>");
                }
            }
        }

        /// <summary>Writes the Markdown page-by-page section.</summary>
        /// <param name="markdown">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderPagesMarkdown(StringBuilder markdown, A11yReport report)
        {
            if (report.Pages.Count > 0)
            {
                Line(markdown, "## Page by page");
                Line(markdown, string.Empty);
                for (int i = 0; i < report.Pages.Count; i++)
                {
                    A11yReport.PageSection page = report.Pages[i];
                    Line(markdown, "### " + Escape(page.Url));
                    Line(markdown, string.Empty);
                    if (page.Items.Count == 0)
                    {
                        Line(markdown, Escape(A11yReportBuilder.NeedsReviewOnlyPage));
                        Line(markdown, string.Empty);
                        continue;
                    }
                    for (int item = 0; item < page.Items.Count; item++)
                    {
                        A11yReport.ReportItem entry = page.Items[item];
                        Line(markdown, "- " + Escape(entry.WhatIsWrong));
                        Line(markdown, "  " + Escape(entry.Where));
                        Line(markdown, "  " + Escape(WhoLabel + entry.WhoItAffects));
                        Line(markdown, "  " + Escape(HowToFixLabel + entry.HowToFix));
                        Line(markdown, "  " + Escape(DeveloperLabel + entry.DeveloperLine));
                        Line(markdown, string.Empty);
                    }
                }
            }
        }

        /// <summary>Writes the plain-text page-by-page section.</summary>
        /// <param name="text">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderPagesText(StringBuilder text, A11yReport report)
        {
            if (report.Pages.Count > 0)
            {
                Line(text, "PAGE BY PAGE");
                Line(text, "------------");
                for (int i = 0; i < report.Pages.Count; i++)
                {
                    A11yReport.PageSection page = report.Pages[i];
                    Line(text, page.Url);
                    if (page.Items.Count == 0)
                    {
                        Line(text, "  " + A11yReportBuilder.NeedsReviewOnlyPage);
                        Line(text, string.Empty);
                        continue;
                    }
                    for (int item = 0; item < page.Items.Count; item++)
                    {
                        A11yReport.ReportItem entry = page.Items[item];
                        Line(text, "- " + entry.WhatIsWrong);
                        Line(text, "  " + entry.Where);
                        Line(text, "  " + WhoLabel + entry.WhoItAffects);
                        Line(text, "  " + HowToFixLabel + entry.HowToFix);
                        Line(text, "  " + DeveloperLabel + entry.DeveloperLine);
                    }
                    Line(text, string.Empty);
                }
            }
        }

        /// <summary>Writes the HTML clean-pages line.</summary>
        /// <param name="html">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderCleanPagesHtml(StringBuilder html, A11yReport report)
        {
            if (report.CleanPages.Count > 0)
            {
                Line(html, "<h2>Pages with no problems</h2>");
                Line(html, "<p>" + Encode(CleanPagesLine(report)) + "</p>");
            }
        }

        /// <summary>Writes the Markdown clean-pages line.</summary>
        /// <param name="markdown">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderCleanPagesMarkdown(StringBuilder markdown, A11yReport report)
        {
            if (report.CleanPages.Count > 0)
            {
                Line(markdown, "## Pages with no problems");
                Line(markdown, string.Empty);
                Line(markdown, Escape(CleanPagesLine(report)));
                Line(markdown, string.Empty);
            }
        }

        /// <summary>Writes the plain-text clean-pages line.</summary>
        /// <param name="text">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderCleanPagesText(StringBuilder text, A11yReport report)
        {
            if (report.CleanPages.Count > 0)
            {
                Line(text, "PAGES WITH NO PROBLEMS");
                Line(text, "----------------------");
                Line(text, CleanPagesLine(report));
                Line(text, string.Empty);
            }
        }

        /// <summary>Writes the HTML cannot-check list.</summary>
        /// <param name="html">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderCannotCheckHtml(StringBuilder html, A11yReport report)
        {
            if (report.CannotCheck.Count > 0)
            {
                Line(html, "<h2>What this tool cannot check</h2>");
                Line(html, "<ul>");
                for (int i = 0; i < report.CannotCheck.Count; i++)
                {
                    Line(html, "<li>" + Encode(report.CannotCheck[i].Text) + "</li>");
                }
                Line(html, "</ul>");
            }
        }

        /// <summary>Writes the Markdown cannot-check list.</summary>
        /// <param name="markdown">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderCannotCheckMarkdown(StringBuilder markdown, A11yReport report)
        {
            if (report.CannotCheck.Count > 0)
            {
                Line(markdown, "## What this tool cannot check");
                Line(markdown, string.Empty);
                for (int i = 0; i < report.CannotCheck.Count; i++)
                {
                    Line(markdown, "- " + Escape(report.CannotCheck[i].Text));
                }
            }
        }

        /// <summary>Writes the plain-text cannot-check list.</summary>
        /// <param name="text">The builder to append to.</param>
        /// <param name="report">The report.</param>
        private static void RenderCannotCheckText(StringBuilder text, A11yReport report)
        {
            if (report.CannotCheck.Count > 0)
            {
                Line(text, "WHAT THIS TOOL CANNOT CHECK");
                Line(text, "---------------------------");
                for (int i = 0; i < report.CannotCheck.Count; i++)
                {
                    Line(text, "- " + report.CannotCheck[i].Text);
                }
            }
        }
    }
}
