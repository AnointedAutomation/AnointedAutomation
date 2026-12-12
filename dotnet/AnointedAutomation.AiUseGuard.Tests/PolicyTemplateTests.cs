// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AiUseGuard.Policy;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    public class PolicyTemplateTests
    {
        /// <summary>Proves the policy names the organization, the dates, the owner's contact and the "not legal advice" note.</summary>
        [Fact]
        public void Generate_ContainsTheOrganizationAndItsDates()
        {
            string markdown = AiUsePolicyTemplate.Generate(Options());

            Assert.Contains("# AI use policy for Grace Church", markdown);
            Assert.Contains("_Effective 2026-12-10. The next review is due 2027-12-10._", markdown);
            Assert.Contains("not legal advice", markdown);
            Assert.Contains("safety@grace.example", markdown);
            Assert.Contains("The lead pastor", markdown);
        }

        /// <summary>Proves the approved tools and the organization's own prohibited data appear as list entries.</summary>
        [Fact]
        public void Generate_UsesTheApprovedToolsAndProhibitedData()
        {
            string markdown = AiUsePolicyTemplate.Generate(Options());

            Assert.Contains("- Claude (staff account)", markdown);
            Assert.Contains("- Board meeting minutes", markdown);
            Assert.Contains("## 5. Approved tools", markdown);
            Assert.Contains("## 4. What we never put into an AI tool", markdown);
        }

        /// <summary>Proves the policy still has a clear instruction when no tool is approved.</summary>
        [Fact]
        public void Generate_SaysSoWhenNoToolIsApproved()
        {
            AiUsePolicyOptions options = new AiUsePolicyOptions(
                "Grace Church",
                "The lead pastor",
                "safety@grace.example",
                new DateOnly(2026, 12, 10),
                12,
                Array.Empty<string>(),
                Array.Empty<string>());

            string markdown = AiUsePolicyTemplate.Generate(options);

            Assert.Contains("No AI tool is approved yet.", markdown);
        }

        /// <summary>Proves the same options give the same policy byte for byte.</summary>
        [Fact]
        public void Generate_IsDeterministic()
        {
            string first = AiUsePolicyTemplate.Generate(Options());
            string second = AiUsePolicyTemplate.Generate(Options());

            Assert.Equal(first, second);
        }

        /// <summary>Proves the options reject a blank organization, owner or contact, and a review period outside 1 to 60 months.</summary>
        [Fact]
        public void Options_ValidateTheirInputs()
        {
            Assert.Throws<ArgumentException>(() => new AiUsePolicyOptions(
                " ", "owner", "a@b.c", new DateOnly(2026, 12, 10), 12, Array.Empty<string>(), Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => new AiUsePolicyOptions(
                "Church", " ", "a@b.c", new DateOnly(2026, 12, 10), 12, Array.Empty<string>(), Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => new AiUsePolicyOptions(
                "Church", "owner", " ", new DateOnly(2026, 12, 10), 12, Array.Empty<string>(), Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => new AiUsePolicyOptions(
                "Church", "owner", "a@b.c", new DateOnly(2026, 12, 10), 0, Array.Empty<string>(), Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => new AiUsePolicyOptions(
                "Church", "owner", "a@b.c", new DateOnly(2026, 12, 10), 61, Array.Empty<string>(), Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => new AiUsePolicyOptions(
                "Church", "owner", "a@b.c", new DateOnly(2026, 12, 10), 12, null!, Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => new AiUsePolicyOptions(
                "Church", "owner", "a@b.c", new DateOnly(2026, 12, 10), 12, new string[] { " " }, Array.Empty<string>()));
        }

        /// <summary>Proves the generator rejects a null option set instead of writing a partial policy.</summary>
        [Fact]
        public void Generate_RejectsNullOptions()
        {
            Assert.Throws<ArgumentNullException>(() => AiUsePolicyTemplate.Generate(null!));
        }

        private static AiUsePolicyOptions Options()
        {
            return new AiUsePolicyOptions(
                "Grace Church",
                "The lead pastor",
                "safety@grace.example",
                new DateOnly(2026, 12, 10),
                12,
                new string[] { "Claude (staff account)" },
                new string[] { "Board meeting minutes" });
        }
    }
}
