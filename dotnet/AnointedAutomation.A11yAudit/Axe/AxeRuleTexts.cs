// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit.Axe
{
    /// <summary>
    /// Our own plain-language text and default impact for the axe-core rule ids a rendered-only check reports, so a
    /// reader gets a sentence this project wrote instead of axe's words. It holds no axe-core code or rule text: an id
    /// this table does not know falls back to the help string axe wrote, credited to axe-core.
    /// </summary>
    internal static class AxeRuleTexts
    {
        /// <summary>The rule text and default impact of one known axe id.</summary>
        private sealed class Entry
        {
            /// <summary>Creates an entry.</summary>
            /// <param name="help">Our plain-language explanation and fix.</param>
            /// <param name="impact">The impact to use when axe gives none.</param>
            internal Entry(string help, A11yImpact impact)
            {
                Help = help;
                Impact = impact;
            }

            /// <summary>Our plain-language explanation and fix.</summary>
            internal string Help { get; }

            /// <summary>The impact to use when axe gives none.</summary>
            internal A11yImpact Impact { get; }
        }

        /// <summary>The known axe ids, each with our text and the impact axe usually gives it.</summary>
        private static readonly Dictionary<string, Entry> Rows = new Dictionary<string, Entry>(System.StringComparer.Ordinal)
        {
            { "color-contrast", new Entry("The text and its background are too close in color, so many people cannot read it. Make the colors further apart.", A11yImpact.Serious) },
            { "focus-order-semantics", new Entry("This element takes focus in an order a person cannot follow. Put the page in a reading order a keyboard follows.", A11yImpact.Minor) },
            { "scrollable-region-focusable", new Entry("A scrolling area cannot be reached or scrolled with a keyboard. Make the area focusable and let the arrow keys scroll it.", A11yImpact.Serious) },
            { "nested-interactive", new Entry("One interactive element sits inside another, so a person cannot use both. Make one element do the job.", A11yImpact.Serious) },
            { "target-size", new Entry("A control is too small to tap or click reliably. Make the target at least 24 by 24 pixels.", A11yImpact.Serious) },
            { "frame-focusable-content", new Entry("Content inside a frame cannot take focus, so a keyboard cannot reach it. Remove the frame or let its content take focus.", A11yImpact.Serious) },
            { "aria-dialog-name", new Entry("A dialog has no name, so a screen reader cannot say what it is. Give the dialog a label.", A11yImpact.Serious) },
            { "video-caption", new Entry("A video has no captions, so a deaf person misses its sound. Add captions to the video.", A11yImpact.Critical) },
            { "audio-caption", new Entry("An audio file has no transcript, so a deaf person misses it. Add a transcript next to the player.", A11yImpact.Critical) },
            { "css-orientation-lock", new Entry("The page blocks one screen orientation, so a person who cannot turn the device cannot read it. Let the page work in both orientations.", A11yImpact.Serious) },
            { "avoid-inline-spacing", new Entry("The page sets text spacing so that a person cannot change it. Remove the inline text spacing that blocks the setting.", A11yImpact.Serious) },
            { "link-in-text-block", new Entry("A link inside a paragraph is not underlined, so a person cannot tell it from the words around it. Underline the link or make it clearly different.", A11yImpact.Serious) }
        };

        /// <summary>Reads our text for an axe id.</summary>
        /// <param name="id">The axe rule id.</param>
        /// <param name="help">Our text, or an empty string when the id is unknown.</param>
        /// <returns>True when the table knows the id.</returns>
        internal static bool TryGetHelp(string id, out string help)
        {
            Entry? entry;
            if (Rows.TryGetValue(id, out entry) && entry != null)
            {
                help = entry.Help;
                return true;
            }

            help = string.Empty;
            return false;
        }

        /// <summary>Reads the default impact of an axe id.</summary>
        /// <param name="id">The axe rule id.</param>
        /// <param name="impact">The default impact, or <see cref="A11yImpact.None"/> when the id is unknown.</param>
        /// <returns>True when the table knows the id.</returns>
        internal static bool TryGetImpact(string id, out A11yImpact impact)
        {
            Entry? entry;
            if (Rows.TryGetValue(id, out entry) && entry != null)
            {
                impact = entry.Impact;
                return true;
            }

            impact = A11yImpact.None;
            return false;
        }
    }
}
