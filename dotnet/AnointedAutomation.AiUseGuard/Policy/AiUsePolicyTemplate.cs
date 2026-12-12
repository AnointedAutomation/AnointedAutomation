// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.AiUseGuard.Policy
{
    /// <summary>
    /// Writes an organization's AI-use policy as Markdown: why the policy exists, who it covers, what AI may be used for,
    /// the data that never goes into a prompt, the approved tools, what to do before pasting, what to do after a
    /// mistake, when it is reviewed and the acknowledgement. The same options always give the same text, and the only
    /// date is the effective date the caller supplies. It is a starting draft, not legal advice.
    /// </summary>
    public static class AiUsePolicyTemplate
    {
        /// <summary>Writes the policy.</summary>
        /// <param name="options">The organization's values. Not null.</param>
        /// <returns>The whole policy as Markdown, one line ending per line.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public static string Generate(AiUsePolicyOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            StringBuilder markdown = new StringBuilder(4096);
            Line(markdown, "# AI use policy for " + options.OrganizationName);
            Line(markdown, string.Empty);
            Line(markdown, "_Effective " + Date(options.effectiveDate) + ". The next review is due "
                + Date(options.effectiveDate.AddMonths(options.reviewMonths)) + "._");
            Line(markdown, string.Empty);
            Line(markdown, "This is a starting template, not legal advice. Replace the notes in square brackets with your own");
            Line(markdown, "words, and ask your counsel before you adopt it.");
            Line(markdown, string.Empty);

            Line(markdown, "## 1. Why we have this policy");
            Line(markdown, string.Empty);
            Line(markdown, "AI tools can save a small team hours. They can also send a person's private details to a company we");
            Line(markdown, "do not control. This policy says where we may use AI, what we never put into it, and who to tell when");
            Line(markdown, "something goes wrong.");
            Line(markdown, string.Empty);

            Line(markdown, "## 2. Who this covers");
            Line(markdown, string.Empty);
            Line(markdown, "Every staff member, volunteer and contractor who uses an AI tool for the work of "
                + options.OrganizationName + ".");
            Line(markdown, "The policy owner is " + options.PolicyOwner + ".");
            Line(markdown, string.Empty);

            Line(markdown, "## 3. What we may use AI for");
            Line(markdown, string.Empty);
            Line(markdown, "Use AI to draft, summarize and reword your own work, to plan an event, or to explain a public document.");
            Line(markdown, "Read every draft before you use it. You are responsible for what you send.");
            Line(markdown, string.Empty);

            Line(markdown, "## 4. What we never put into an AI tool");
            Line(markdown, string.Empty);
            Line(markdown, "Do not type or paste any of these into a prompt:");
            Line(markdown, string.Empty);
            Line(markdown, "- A person's full name together with their contact details or giving history.");
            Line(markdown, "- A US Social Security number, a bank account or a card number.");
            Line(markdown, "- Pastoral or counseling notes, prayer requests or a person's health information.");
            List<string> prohibited = Merge(DefaultProhibitedData(), options.ProhibitedData);
            for (int i = 0; i < prohibited.Count; i++)
            {
                Line(markdown, "- " + prohibited[i]);
            }
            Line(markdown, string.Empty);
            Line(markdown, "When you need help with a real example, remove the name and the details first, or use the redaction");
            Line(markdown, "guard of this kit before the text leaves the building.");
            Line(markdown, string.Empty);

            Line(markdown, "## 5. Approved tools");
            Line(markdown, string.Empty);
            if (options.ApprovedTools.Count == 0)
            {
                Line(markdown, "No AI tool is approved yet. Name each approved tool, who approved it and the account the");
                Line(markdown, "organization uses, so work never runs through a personal account.");
            }
            else
            {
                for (int i = 0; i < options.ApprovedTools.Count; i++)
                {
                    Line(markdown, "- " + options.ApprovedTools[i]);
                }
            }
            Line(markdown, string.Empty);

            Line(markdown, "## 6. Before you paste");
            Line(markdown, string.Empty);
            Line(markdown, "1. Ask whether the task needs the real details at all. Usually it does not.");
            Line(markdown, "2. Remove names, addresses, phone numbers and anything from section 4.");
            Line(markdown, "3. Run the text through the redaction guard when your tool has one.");
            Line(markdown, "4. Read the masked text. A pattern can miss a value, so your eyes are the last check.");
            Line(markdown, string.Empty);

            Line(markdown, "## 7. If something goes wrong");
            Line(markdown, string.Empty);
            Line(markdown, "Tell " + options.PolicyOwner + " at " + options.ContactEmail + " the same day. Do not delete the");
            Line(markdown, "conversation. The owner records what was shared, tells the people affected when their data was in it, and");
            Line(markdown, "decides whether the tool stays approved.");
            Line(markdown, string.Empty);

            Line(markdown, "## 8. Review");
            Line(markdown, string.Empty);
            Line(markdown, "We review this policy every " + options.reviewMonths + " months, or sooner when a tool or a law changes.");
            Line(markdown, "The next review is due " + Date(options.effectiveDate.AddMonths(options.reviewMonths)) + ".");
            Line(markdown, string.Empty);

            Line(markdown, "## 9. Acknowledgement");
            Line(markdown, string.Empty);
            Line(markdown, "I have read this policy and I will follow it.");
            Line(markdown, string.Empty);
            Line(markdown, "Name: ______________________________");
            Line(markdown, string.Empty);
            Line(markdown, "Date: ______________________________");
            return markdown.ToString();
        }

        /// <summary>The data every organization forbids in a prompt, beyond the three fixed rules of section 4.</summary>
        /// <returns>The default entries.</returns>
        private static IReadOnlyList<string> DefaultProhibitedData()
        {
            return Array.AsReadOnly(new string[]
            {
                "A member directory, a donor list or a giving record.",
                "A password, an API key or a login link.",
                "A minor's name, photo or school."
            });
        }

        /// <summary>Adds the organization's entries to the defaults, without a duplicate.</summary>
        /// <param name="defaults">The fixed entries.</param>
        /// <param name="extra">The organization's entries.</param>
        /// <returns>The merged list, in order.</returns>
        private static List<string> Merge(IReadOnlyList<string> defaults, IReadOnlyList<string> extra)
        {
            List<string> merged = new List<string>(defaults.Count + extra.Count);
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < defaults.Count; i++)
            {
                if (seen.Add(defaults[i]))
                {
                    merged.Add(defaults[i]);
                }
            }
            for (int i = 0; i < extra.Count; i++)
            {
                if (seen.Add(extra[i]))
                {
                    merged.Add(extra[i]);
                }
            }

            return merged;
        }

        /// <summary>Writes a date as ISO, so no culture changes the policy.</summary>
        /// <param name="date">The date.</param>
        /// <returns>The date, for example <c>2026-12-10</c>.</returns>
        private static string Date(DateOnly date)
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>Appends one line and its newline, so the output is the same on every system.</summary>
        /// <param name="builder">The builder.</param>
        /// <param name="text">The line, or an empty string for a blank line.</param>
        private static void Line(StringBuilder builder, string text)
        {
            builder.Append(text);
            builder.Append('\n');
        }
    }
}
