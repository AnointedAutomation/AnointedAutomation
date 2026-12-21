// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text;
using AnointedAutomation.AiUseGuard.Policy;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Policy
{
    /// <summary>
    /// Tests the policy generator: the golden file, the data-class sections, the forbidden list, the guarded categories,
    /// the unfilled-token error, the footer and the determinism of the output.
    /// </summary>
    public sealed class PolicyTemplateGeneratorTests
    {

        /// <summary>Proves a change to the data classes changes only the block between "Scope" and "Human review of AI output".</summary>
        [Fact]
        public void Generate_ChangeDataClasses_OnlyDataSectionsChange()
        {
            PolicyOptions first = new PolicyOptions(
                new PolicyIdentity
                {
                    OrganizationName = "Grace Church",
                    EffectiveDate = new DateOnly(2026, 12, 10),
                    OwnerRole = "Lead pastor",
                },
                new string[] { "Claude (staff account)" },
                new DataClass[]
                {
                    new DataClass("Public sermon notes", "Notes that are already on the public site.", DataClassRule.Allowed),
                    new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Forbidden)
                },
                12,
                "Privacy lead",
                new string[] { "email" });
            PolicyOptions second = new PolicyOptions(
                new PolicyIdentity
                {
                    OrganizationName = "Grace Church",
                    EffectiveDate = new DateOnly(2026, 12, 10),
                    OwnerRole = "Lead pastor",
                },
                new string[] { "Claude (staff account)" },
                new DataClass[]
                {
                    new DataClass("Public sermon notes", "Notes that are already on the public site.", DataClassRule.Allowed),
                    new DataClass("Donor giving record", "Giving amounts and bank details.", DataClassRule.Forbidden),
                    new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Allowed)
                },
                12,
                "Privacy lead",
                new string[] { "email" });

            string one = PolicyTemplateGenerator.Generate(first, PolicyText.English);
            string two = PolicyTemplateGenerator.Generate(second, PolicyText.English);

            Assert.NotEqual(one, two);
            Assert.Equal(WithoutDataSections(one), WithoutDataSections(two));
        }

        /// <summary>Proves a text table with a token the generator cannot fill fails the call and names the token.</summary>
        [Fact]
        public void Generate_CustomTextWithUnknownToken_ThrowsInvalidOperation()
        {
            PolicyText english = PolicyText.English;
            PolicyText custom = new PolicyText(
                new PolicyIntroduction
                {
                    Purpose = "The owner is {{reviewCadence}}.",
                    Scope = english.Scope,
                    ApprovedTools = english.ApprovedTools,
                    DataWeNeverEnter = english.DataWeNeverEnter,
                },
                english.HumanReview,
                english.Disclosure,
                english.IncidentResponse,
                english.Training,
                english.ReviewAndOwnership,
                english.Footer);

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => PolicyTemplateGenerator.Generate(Options(), custom));

            Assert.Contains("{{reviewCadence}}", error.Message);
        }
        /// <summary>Proves fixed options give the checked-in Markdown byte for byte, so a wording change shows in the diff.</summary>
        [Fact]
        public void Generate_FixedOptions_MatchesGoldenFileByteForByte()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Policy", "Golden", "policy.golden.md");
            string expected = File.ReadAllText(path);
            string actual = PolicyTemplateGenerator.Generate(Options(), PolicyText.English);

            Assert.Equal(expected, actual);
        }

        /// <summary>Proves a forbidden class is listed under "Data we never enter" with its description.</summary>
        [Fact]
        public void Generate_ForbiddenClass_AppearsUnderDataWeNeverEnter()
        {
            string markdown = PolicyTemplateGenerator.Generate(Options(), PolicyText.English);
            string section = Section(markdown, "## Data we never enter", "## Human review of AI output");

            Assert.Contains("- Pastoral notes: Counseling notes and prayer requests.", section);
            Assert.Contains("- Donor giving record: Giving amounts and bank details.", section);
            Assert.DoesNotContain("- Public sermon notes:", section);
        }

        /// <summary>Proves an empty guarded list writes the sentence that no guard is configured, so the section is never blank.</summary>
        [Fact]
        public void Generate_GuardedCategories_Empty_WritesNoGuardSentence()
        {
            PolicyOptions options = new PolicyOptions(
                new PolicyIdentity
                {
                    OrganizationName = "Grace Church",
                    EffectiveDate = new DateOnly(2026, 12, 10),
                    OwnerRole = "Lead pastor",
                },
                new string[] { "Claude (staff account)" },
                new DataClass[]
                {
                    new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Forbidden)
                },
                12,
                "Privacy lead",
                Array.Empty<string>());

            string markdown = PolicyTemplateGenerator.Generate(options, PolicyText.English);

            Assert.Contains("No automatic guard is configured.", markdown);
        }

        /// <summary>Proves every guarded category the caller passes is listed, in the order given, and the no-guard sentence is absent.</summary>
        [Fact]
        public void Generate_GuardedCategories_ListedExactly()
        {
            string markdown = PolicyTemplateGenerator.Generate(Options(), PolicyText.English);
            string section = Section(markdown, "## Data we never enter", "## Human review of AI output");

            Assert.Contains("- email\n- phone number\n- pastoral note", section);
            Assert.DoesNotContain("No automatic guard is configured.", section);
        }

        /// <summary>Proves a policy with no allowed class writes the fixed sentence, so "Scope" never ends on an empty list.</summary>
        [Fact]
        public void Generate_NoAllowedClass_WritesNoAllowedClassSentence()
        {
            PolicyOptions options = new PolicyOptions(
                new PolicyIdentity
                {
                    OrganizationName = "Grace Church",
                    EffectiveDate = new DateOnly(2026, 12, 10),
                    OwnerRole = "Lead pastor",
                },
                new string[] { "Claude (staff account)" },
                new DataClass[]
                {
                    new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Forbidden)
                },
                12,
                "Privacy lead",
                new string[] { "email" });

            string markdown = PolicyTemplateGenerator.Generate(options, PolicyText.English);
            string section = Section(markdown, "## Scope", "## Approved tools");

            Assert.Contains("may be entered into a prompt:\n\nNo data class is approved for prompts.", section);
            Assert.DoesNotContain("\n\n\n", section);
        }

        /// <summary>Proves the generator rejects a null option set or a null text table, so it never writes half a policy.</summary>
        [Fact]
        public void Generate_NullArguments_ThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => PolicyTemplateGenerator.Generate(null!, PolicyText.English));
            Assert.Throws<ArgumentNullException>(() => PolicyTemplateGenerator.Generate(Options(), null!));
        }

        /// <summary>Proves the document ends with the not-legal-advice footer and one line ending, as the issue asks.</summary>
        [Fact]
        public void Generate_Output_EndsWithNotLegalAdviceFooter()
        {
            string markdown = PolicyTemplateGenerator.Generate(Options(), PolicyText.English);

            Assert.EndsWith(
                "This document is a starting template and is not legal advice. Review it with your own counsel before adoption.\n",
                markdown);
            Assert.False(markdown.EndsWith("\n\n", StringComparison.Ordinal));
        }

        /// <summary>Proves the output contains no unresolved template markers, so a reader never sees a value the generator left out.</summary>
        [Fact]
        public void Generate_Output_HasNoUnresolvedPlaceholder()
        {
            string markdown = PolicyTemplateGenerator.Generate(Options(), PolicyText.English);

            Assert.DoesNotContain("{{", markdown);
            Assert.DoesNotContain("}}", markdown);
            Assert.DoesNotContain("TODO", markdown);
        }

        /// <summary>Proves the same options and text give the same document byte for byte, and that no two calls share state.</summary>
        [Fact]
        public void Generate_SameInput_IsDeterministic()
        {
            string first = PolicyTemplateGenerator.Generate(Options(), PolicyText.English);
            string second = PolicyTemplateGenerator.Generate(Options(), PolicyText.English);

            Assert.Equal(first, second);
        }

        /// <summary>The fixed options the golden file and most tests use.</summary>
        /// <returns>The options.</returns>
        private static PolicyOptions Options()
        {
            return new PolicyOptions(
                new PolicyIdentity
                {
                    OrganizationName = "Grace Church",
                    EffectiveDate = new DateOnly(2026, 12, 10),
                    OwnerRole = "Lead pastor",
                },
                new string[] { "Claude (staff account)", "ChatGPT (office account)" },
                new DataClass[]
                {
                    new DataClass("Public sermon notes", "Notes that are already on the public site.", DataClassRule.Allowed),
                    new DataClass("Event plan", "A plan for a public event.", DataClassRule.Allowed),
                    new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Forbidden),
                    new DataClass("Donor giving record", "Giving amounts and bank details.", DataClassRule.Forbidden)
                },
                12,
                "Privacy lead",
                new string[] { "email", "phone number", "pastoral note" });
        }

        /// <summary>Returns the lines of one section, from its heading up to the next heading, without the headings.</summary>
        /// <param name="markdown">The document.</param>
        /// <param name="heading">The heading that starts the section.</param>
        /// <param name="nextHeading">The heading that ends the section.</param>
        /// <returns>The section text.</returns>
        private static string Section(string markdown, string heading, string nextHeading)
        {
            int start = markdown.IndexOf(heading, StringComparison.Ordinal) + heading.Length;
            int end = markdown.IndexOf(nextHeading, start, StringComparison.Ordinal);
            return markdown.Substring(start, end - start);
        }

        /// <summary>Removes the Scope and Data-we-never-enter blocks, so two documents can be compared outside them.</summary>
        /// <param name="markdown">The document.</param>
        /// <returns>The document without those two blocks.</returns>
        private static string WithoutDataSections(string markdown)
        {
            string[] lines = markdown.Split('\n');
            StringBuilder kept = new StringBuilder(markdown.Length);
            bool inside = false;
            for (int i = 0; i < lines.Length; i++)
            {
                if (string.Equals(lines[i], "## Scope", StringComparison.Ordinal))
                {
                    inside = true;
                    continue;
                }
                if (string.Equals(lines[i], "## Human review of AI output", StringComparison.Ordinal))
                {
                    inside = false;
                }

                if (!inside)
                {
                    kept.Append(lines[i]);
                    kept.Append('\n');
                }
            }

            return kept.ToString();
        }
    }
}
