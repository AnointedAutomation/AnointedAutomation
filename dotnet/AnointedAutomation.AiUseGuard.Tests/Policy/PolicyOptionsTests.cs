// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AiUseGuard.Policy;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Policy
{
    /// <summary>
    /// Tests the option checks of the policy generator: a blank role, no forbidden class, a bad review interval, an
    /// undecided rule, a repeated class name and every null or blank list, so a draft never goes out with a guessed value.
    /// </summary>
    public sealed class PolicyOptionsTests
    {
        /// <summary>Proves options without an organization name are refused, so the title is never blank.</summary>
        [Fact]
        public void Constructor_BlankOrganization_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => Build(organizationName: " "));

            Assert.Contains("organizationName", error.ParamName);
        }

        /// <summary>Proves options need at least one forbidden data class, so the "Data we never enter" section is never empty.</summary>
        [Fact]
        public void Constructor_NoForbiddenClass_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => Build(
                dataClasses: new DataClass[]
                {
                    new DataClass("Public sermon notes", "Notes that are already on the public site.", DataClassRule.Allowed)
                }));

            Assert.Equal("dataClasses", error.ParamName);
        }

        /// <summary>Proves a review interval of 0, above 36 or below 1 is refused, so the cadence is a real one.</summary>
        [Fact]
        public void Constructor_ReviewIntervalZero_Throws()
        {
            Assert.Throws<ArgumentException>(() => Build(reviewIntervalMonths: 0));
            Assert.Throws<ArgumentException>(() => Build(reviewIntervalMonths: 37));
            Assert.Throws<ArgumentException>(() => Build(reviewIntervalMonths: -1));
        }

        /// <summary>Proves an undecided data class is refused, so no class is left without a rule in the policy.</summary>
        [Fact]
        public void Constructor_UnknownRule_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => Build(
                dataClasses: new DataClass[]
                {
                    new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Unknown),
                    new DataClass("Donor giving record", "Giving amounts and bank details.", DataClassRule.Forbidden)
                }));

            Assert.Equal("dataClasses", error.ParamName);
        }

        /// <summary>Proves a repeated data class name is refused, without a difference in case, so one class is listed once.</summary>
        [Fact]
        public void Constructor_DuplicateClassName_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => Build(
                dataClasses: new DataClass[]
                {
                    new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Forbidden),
                    new DataClass("pastoral NOTES", "The same class, written another way.", DataClassRule.Allowed)
                }));

            Assert.Equal("dataClasses", error.ParamName);
        }

        /// <summary>Proves a blank role, a null or empty list and a blank list entry are refused, each naming its parameter.</summary>
        [Fact]
        public void Constructor_OtherInvalidValues_Throw()
        {
            Assert.Equal("ownerRole", Assert.Throws<ArgumentException>(() => Build(ownerRole: " ")).ParamName);
            Assert.Equal("contactRole", Assert.Throws<ArgumentException>(() => Build(contactRole: " ")).ParamName);
            Assert.Equal(
                "approvedTools",
                Assert.Throws<ArgumentException>(() => Build(approvedTools: Array.Empty<string>())).ParamName);
            Assert.Equal(
                "approvedTools",
                Assert.Throws<ArgumentException>(() => Build(approvedTools: new string[] { " " })).ParamName);
            Assert.Equal(
                "guardedCategories",
                Assert.Throws<ArgumentException>(() => Build(guardedCategories: new string[] { " " })).ParamName);
            Assert.Equal(
                "approvedTools",
                Assert.Throws<ArgumentException>(() => new PolicyOptions(
                    "Grace Church",
                    new DateOnly(2026, 12, 10),
                    "The lead pastor",
                    null!,
                    DefaultDataClasses(),
                    12,
                    "The privacy lead",
                    DefaultCategories())).ParamName);
            Assert.Equal(
                "guardedCategories",
                Assert.Throws<ArgumentException>(() => new PolicyOptions(
                    "Grace Church",
                    new DateOnly(2026, 12, 10),
                    "The lead pastor",
                    DefaultTools(),
                    DefaultDataClasses(),
                    12,
                    "The privacy lead",
                    null!)).ParamName);
            Assert.Equal(
                "dataClasses",
                Assert.Throws<ArgumentException>(() => new PolicyOptions(
                    "Grace Church",
                    new DateOnly(2026, 12, 10),
                    "The lead pastor",
                    DefaultTools(),
                    null!,
                    12,
                    "The privacy lead",
                    DefaultCategories())).ParamName);
            Assert.Equal(
                "dataClasses",
                Assert.Throws<ArgumentException>(() => Build(dataClasses: new DataClass[0])).ParamName);
            Assert.Equal(
                "dataClasses",
                Assert.Throws<ArgumentException>(() => Build(dataClasses: new DataClass[] { null! })).ParamName);
        }

        /// <summary>Proves a data class needs a name and a description, so a bullet always tells the reader which data it covers.</summary>
        [Fact]
        public void DataClass_BlankNameOrDescription_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new DataClass(" ", "Counseling notes and prayer requests.", DataClassRule.Forbidden));
            Assert.Throws<ArgumentException>(
                () => new DataClass("Pastoral notes", " ", DataClassRule.Forbidden));
        }

        /// <summary>Proves a text table with a blank template is refused, so a section is never sent empty.</summary>
        [Fact]
        public void PolicyText_BlankTemplate_Throws()
        {
            PolicyText english = PolicyText.English;

            ArgumentException error = Assert.Throws<ArgumentException>(() => new PolicyText(
                " ",
                english.Scope,
                english.ApprovedTools,
                english.DataWeNeverEnter,
                english.HumanReview,
                english.Disclosure,
                english.IncidentResponse,
                english.Training,
                english.ReviewAndOwnership,
                english.Footer));

            Assert.Equal("purpose", error.ParamName);
        }

        /// <summary>Builds options with every value valid unless the test replaces one.</summary>
        /// <param name="organizationName">The organization.</param>
        /// <param name="ownerRole">The owner.</param>
        /// <param name="contactRole">The contact role.</param>
        /// <param name="approvedTools">The approved tools.</param>
        /// <param name="dataClasses">The data classes.</param>
        /// <param name="reviewIntervalMonths">The review interval.</param>
        /// <param name="guardedCategories">The guarded categories.</param>
        /// <returns>The options.</returns>
        private static PolicyOptions Build(
            string organizationName = "Grace Church",
            string ownerRole = "The lead pastor",
            string contactRole = "The privacy lead",
            string[] approvedTools = null!,
            DataClass[] dataClasses = null!,
            int reviewIntervalMonths = 12,
            string[] guardedCategories = null!)
        {
            return new PolicyOptions(
                organizationName,
                new DateOnly(2026, 12, 10),
                ownerRole,
                approvedTools == null ? DefaultTools() : approvedTools,
                dataClasses == null ? DefaultDataClasses() : dataClasses,
                reviewIntervalMonths,
                contactRole,
                guardedCategories == null ? DefaultCategories() : guardedCategories);
        }

        private static string[] DefaultTools()
        {
            return new string[] { "Claude (staff account)" };
        }

        private static DataClass[] DefaultDataClasses()
        {
            return new DataClass[]
            {
                new DataClass("Pastoral notes", "Counseling notes and prayer requests.", DataClassRule.Forbidden)
            };
        }

        private static string[] DefaultCategories()
        {
            return new string[] { "email" };
        }
    }
}
