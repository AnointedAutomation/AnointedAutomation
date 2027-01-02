// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The coverage table of the WCAG 2.2 A and AA success criteria: for each criterion, how far the kit checks it from
    /// static HTML, the rules that test it and the reason. The package README carries the same table, rendered by
    /// <see cref="ToMarkdown"/>, and a test fails when the two differ.
    /// </summary>
    /// <remarks>
    /// The list is the W3C quick reference with 4.1.1 left out, because WCAG 2.2 removed it: 31 level A and 24 level AA
    /// criteria. A <c>partly</c> row means a rule tests part of the criterion or asks a person to confirm, never that the
    /// kit decides the whole criterion.
    /// </remarks>
    public static class WcagCoverage
    {

        private const string AaDuplicateLiteral1 = "form-control-label";
        private const string AaDuplicateLiteral2 = "Needs a browser.";
        /// <summary>The table row by row, in criterion order.</summary>
        private static readonly WcagCoverageRow[] RowList = new WcagCoverageRow[]
        {
            Checked(
                "1.1.1",
                "Non-text Content",
                A11yLevel.A,
                "img-alt", "input-image-alt", "svg-name", "area-alt", "object-alt"),
            Manual("1.2.1", "Audio-only and Video-only (Prerecorded)", A11yLevel.A, "Needs the media and a person to hear it."),
            Manual("1.2.2", "Captions (Prerecorded)", A11yLevel.A, "Needs the media and a person to check the captions."),
            Manual("1.2.3", "Audio Description or Media Alternative (Prerecorded)", A11yLevel.A, "Needs the media and a person."),
            Manual("1.2.4", "Captions (Live)", A11yLevel.AA, "Needs a live stream."),
            Manual("1.2.5", "Audio Description (Prerecorded)", A11yLevel.AA, "Needs the media and a person."),
            Partly(
                "1.3.1",
                "Info and Relationships",
                A11yLevel.A,
                "The structure of headings, landmarks, lists, tables and labels is read from the HTML; region and table-caption ask a person.",
                "heading-order", "page-has-heading-one", "empty-heading", "landmark-one-main", "landmark-unique", "region",
                "list", "listitem", "td-headers-attr", "th-has-data-cells", "table-caption", "scope-attr-valid", AaDuplicateLiteral1),
            Manual("1.3.2", "Meaningful Sequence", A11yLevel.A, "The reading order needs a person."),
            Manual("1.3.3", "Sensory Characteristics", A11yLevel.A, "The wording of the instructions needs a person."),
            Manual("1.3.4", "Orientation", A11yLevel.AA, "Needs the stylesheet and a browser."),
            Partly(
                "1.3.5",
                "Identify Input Purpose",
                A11yLevel.AA,
                "An autocomplete value that is not an HTML field name is a failure; the purpose of a field with no autocomplete needs a person.",
                "autocomplete-valid"),
            Partly(
                "1.4.1",
                "Use of Color",
                A11yLevel.A,
                "A link inside text with no underline is flagged; the rendered colors need a browser.",
                "link-in-text-block"),
            Manual("1.4.2", "Audio Control", A11yLevel.A, "Needs the audio and a person."),
            Manual("1.4.3", "Contrast (Minimum)", A11yLevel.AA, "Needs the rendered colors, so a browser or axe-core."),
            Partly(
                "1.4.4",
                "Resize Text",
                A11yLevel.AA,
                "A viewport that blocks zoom is a failure; real text resize needs a browser.",
                "meta-viewport"),
            Manual("1.4.5", "Images of Text", A11yLevel.AA, "Needs a person to look at the page."),
            Manual("1.4.10", "Reflow", A11yLevel.AA, "Needs a browser at a narrow width."),
            Manual("1.4.11", "Non-text Contrast", A11yLevel.AA, "Needs the rendered colors."),
            Manual("1.4.12", "Text Spacing", A11yLevel.AA, "Needs a browser and the injected stylesheet."),
            Manual("1.4.13", "Content on Hover or Focus", A11yLevel.AA, "Needs a pointer or a key press."),
            Manual("2.1.1", "Keyboard", A11yLevel.A, "Needs a key press and a person."),
            Manual("2.1.2", "No Keyboard Trap", A11yLevel.A, "Needs the running page."),
            Manual("2.1.4", "Character Key Shortcuts", A11yLevel.A, "Needs a key press."),
            Checked("2.2.1", "Timing Adjustable", A11yLevel.A, "meta-refresh"),
            Checked("2.2.2", "Pause, Stop, Hide", A11yLevel.A, "blink", "marquee"),
            Manual("2.3.1", "Three Flashes or Below Threshold", A11yLevel.A, "Needs a person to watch the page."),
            Checked("2.4.1", "Bypass Blocks", A11yLevel.A, "bypass", "skip-link-target"),
            Checked("2.4.2", "Page Titled", A11yLevel.A, "page-title"),
            Checked("2.4.3", "Focus Order", A11yLevel.A, "tabindex"),
            Checked("2.4.4", "Link Purpose (In Context)", A11yLevel.A, "link-name", "empty-link"),
            Manual("2.4.5", "Multiple Ways", A11yLevel.AA, "Needs the whole site and a person."),
            Partly(
                "2.4.6",
                "Headings and Labels",
                A11yLevel.AA,
                "A page with no h1 and an empty heading are failures; whether the words describe the content needs a person.",
                "page-has-heading-one",
                "empty-heading"),
            Manual("2.4.7", "Focus Visible", A11yLevel.AA, AaDuplicateLiteral2),
            Partly(
                "2.4.11",
                "Focus Not Obscured (Minimum)",
                A11yLevel.AA,
                "A fixed or sticky bar is flagged; whether it covers the focus needs a browser.",
                "focus-not-obscured"),
            Manual("2.5.1", "Pointer Gestures", A11yLevel.A, "Needs a pointer and a person."),
            Manual("2.5.2", "Pointer Cancellation", A11yLevel.A, "Needs a pointer."),
            Partly(
                "2.5.3",
                "Label in Name",
                A11yLevel.A,
                "A name that does not hold the words the control shows is a failure; a name built from an image needs a person.",
                "label-content-name-mismatch"),
            Manual("2.5.4", "Motion Actuation", A11yLevel.A, "Needs a device that moves."),
            Partly(
                "2.5.7",
                "Dragging Movements",
                A11yLevel.AA,
                "A draggable element is flagged; whether an alternative control exists needs a person.",
                "dragging-movements"),
            Partly(
                "2.5.8",
                "Target Size (Minimum)",
                A11yLevel.AA,
                "An inline size below 24 by 24 pixels is a failure; the rendered size needs a browser.",
                "target-size"),
            Checked("3.1.1", "Language of Page", A11yLevel.A, "html-lang", "html-lang-valid"),
            Partly(
                "3.1.2",
                "Language of Parts",
                A11yLevel.AA,
                "A lang value that is not a BCP 47 tag is a failure; whether the right language is set needs a person.",
                "html-lang-valid"),
            Manual("3.2.1", "On Focus", A11yLevel.A, AaDuplicateLiteral2),
            Manual("3.2.2", "On Input", A11yLevel.A, AaDuplicateLiteral2),
            Manual("3.2.3", "Consistent Navigation", A11yLevel.AA, "Needs a person to compare the pages."),
            Manual("3.2.4", "Consistent Identification", A11yLevel.AA, "Needs a person to compare the pages."),
            Checked("3.2.6", "Consistent Help", A11yLevel.A, "consistent-help"),
            Manual("3.3.1", "Error Identification", A11yLevel.A, "Needs a failed submit."),
            Partly(
                "3.3.2",
                "Labels or Instructions",
                A11yLevel.A,
                "A field with no label is a failure; whether the label explains the input needs a person.",
                AaDuplicateLiteral1),
            Manual("3.3.3", "Error Suggestion", A11yLevel.AA, "Needs a failed submit."),
            Manual("3.3.4", "Error Prevention (Legal, Financial, Data)", A11yLevel.AA, "Needs a real submission."),
            Partly(
                "3.3.7",
                "Redundant Entry",
                A11yLevel.A,
                "Two fields that ask for the same detail are flagged; the whole flow needs a person.",
                "redundant-entry"),
            Partly(
                "3.3.8",
                "Accessible Authentication (Minimum)",
                A11yLevel.AA,
                "autocomplete=\"off\" and a blocked paste are failures; other sign-in methods need a person.",
                "accessible-authentication"),
            Checked(
                "4.1.2",
                "Name, Role, Value",
                A11yLevel.A,
                "frame-title", "button-name", "link-name", AaDuplicateLiteral1, "duplicate-id",
                "aria-valid-attr", "aria-valid-attr-value", "aria-required-attr", "aria-allowed-role",
                "aria-hidden-focusable"),
            Manual("4.1.3", "Status Messages", A11yLevel.AA, "Needs the running page and a screen reader.")
        };

        /// <summary>The coverage table row by row, in criterion order.</summary>
        public static IReadOnlyList<WcagCoverageRow> Rows { get { return Array.AsReadOnly(RowList); } }

        /// <summary>Renders the table the package README carries, between its coverage markers.</summary>
        /// <returns>The Markdown table, without a final newline.</returns>
        public static string ToMarkdown()
        {
            StringBuilder table = new StringBuilder();
            table.Append("| Criterion | Level | Status | Rules | Reason |\n");
            table.Append("| --- | --- | --- | --- | --- |\n");
            for (int i = 0; i < RowList.Length; i++)
            {
                WcagCoverageRow row = RowList[i];
                table.Append("| ").Append(row.Criterion)
                    .Append(" | ").Append(row.LevelText())
                    .Append(" | ").Append(row.StatusText())
                    .Append(" | ").Append(string.Join(", ", row.RuleIds))
                    .Append(" | ").Append(row.Reason)
                    .Append(" |\n");
            }

            return table.ToString().TrimEnd('\n');
        }

        /// <summary>Builds a checked row.</summary>
        /// <param name="criterion">The success criterion.</param>
        /// <param name="title">The W3C title.</param>
        /// <param name="level">The conformance level.</param>
        /// <param name="ruleIds">The rules that decide the criterion from the HTML.</param>
        /// <returns>The row.</returns>
        private static WcagCoverageRow Checked(string criterion, string title, A11yLevel level, params string[] ruleIds)
        {
            return new WcagCoverageRow(
                criterion,
                title,
                level,
                WcagCoverageStatus.Checked,
                ruleIds,
                "A native rule decides the whole criterion from the HTML.");
        }

        /// <summary>Builds a manual row.</summary>
        /// <param name="criterion">The success criterion.</param>
        /// <param name="title">The W3C title.</param>
        /// <param name="level">The conformance level.</param>
        /// <param name="reason">What a person or a browser must do.</param>
        /// <returns>The row.</returns>
        private static WcagCoverageRow Manual(string criterion, string title, A11yLevel level, string reason)
        {
            return new WcagCoverageRow(
                criterion,
                title,
                level,
                WcagCoverageStatus.NeedsManualReview,
                new string[0],
                reason);
        }

        /// <summary>Builds a partly checked row.</summary>
        /// <param name="criterion">The success criterion.</param>
        /// <param name="title">The W3C title.</param>
        /// <param name="level">The conformance level.</param>
        /// <param name="reason">What the rules decide and what needs a person.</param>
        /// <param name="ruleIds">The rules that test part of the criterion.</param>
        /// <returns>The row.</returns>
        private static WcagCoverageRow Partly(
            string criterion,
            string title,
            A11yLevel level,
            string reason,
            params string[] ruleIds)
        {
            return new WcagCoverageRow(criterion, title, level, WcagCoverageStatus.PartlyChecked, ruleIds, reason);
        }
    }
}
