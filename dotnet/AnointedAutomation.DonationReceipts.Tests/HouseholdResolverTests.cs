// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.DonationReceipts;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>Covers #829: donors are de-duplicated into households deterministically, and keep-apart pairs hold.</summary>
    public class HouseholdResolverTests
    {

        /// <summary>
        /// Proves a doNotMerge pair also stays apart when a third donor shares an email with each of them: the join
        /// through that donor is refused, so the pair is never put in one household indirectly.
        /// </summary>
        [Fact]
        public void Resolve_DoNotMergeChain_StaysSplit()
        {
            Donor first = Donor("donor-a", "Example", Address("1 Example Way", "00000"), Emails("a@example.com"), null);
            Donor second = Donor("donor-b", "Example", Address("2 Other Way", "11111"), Emails("b@example.com"), null);
            Donor bridge = Donor("donor-c", "Example", Address("3 Third Way", "33333"), Emails("a@example.com", "b@example.com"), null);

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { first, second, bridge },
                Options(false, true, false, Pairs(("donor-a", "donor-b"))));

            Assert.Equal(2, result.Households.Count);

            Household withFirst = result.Households[0];
            Assert.Equal("hh-donor-a", withFirst.Id);
            Assert.Equal(2, withFirst.Members.Count);
            Assert.Equal("donor-a", withFirst.Members[0].Donor.Id);
            Assert.Equal("donor-c", withFirst.Members[1].Donor.Id);

            Household withSecond = result.Households[1];
            Assert.Equal("hh-donor-b", withSecond.Id);
            Assert.Equal("donor-b", Assert.Single(withSecond.Members).Donor.Id);

            Assert.Equal(2, result.Findings.Count);
            Assert.Equal("household.do-not-merge-honored", result.Findings[0].Code);
            Assert.Equal(ReceiptSeverity.Info, result.Findings[0].Severity);
            Assert.Equal("household.shared-email", result.Findings[1].Code);
            Assert.Equal(ReceiptSeverity.Warning, result.Findings[1].Severity);
            Assert.Equal("hh-donor-a", result.Findings[1].SubjectId);
        }

        /// <summary>
        /// Proves a doNotMerge pair stays split even though the two donors share an email, and the resolver records an
        /// Info finding so staff can see the override was applied.
        /// </summary>
        [Fact]
        public void Resolve_DoNotMergePair_StaysSplit()
        {
            Donor first = Donor("donor-a", "Example", Address("1 Example Way", "00000"), Emails("shared@example.com"), null);
            Donor second = Donor("donor-b", "Example", Address("2 Other Way", "11111"), Emails("shared@example.com"), null);

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { first, second },
                Options(false, true, false, Pairs(("donor-a", "donor-b"))));

            Assert.Equal(2, result.Households.Count);
            ReceiptFinding finding = Assert.Single(result.Findings);
            Assert.Equal("household.do-not-merge-honored", finding.Code);
            Assert.Equal(ReceiptSeverity.Info, finding.Severity);
        }

        /// <summary>
        /// Proves a repeated donor id is rejected by name, so the resolver never silently drops or double-counts a
        /// donor.
        /// </summary>
        [Fact]
        public void Resolve_DuplicateId_Throws()
        {
            Donor first = Donor("donor-a", "Example", Address("1 Example Way", "00000"), Emails("a@example.com"), null);
            Donor second = Donor("donor-a", "Sample", Address("2 Other Way", "11111"), Emails("b@example.com"), null);

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => HouseholdResolver.Resolve(
                    new Donor[] { first, second },
                    Options(false, true, false, Pairs())));

            Assert.Equal("Donor id donor-a appears more than once.", error.Message);
        }

        /// <summary>
        /// Proves the default address option keeps two donors at the same address apart, because a shared address can
        /// belong to unrelated people.
        /// </summary>
        [Fact]
        public void Resolve_GroupByAddressOff_NeverGroupsByAddress()
        {
            PostalAddress address = Address("1 Example Way", "00000");
            Donor first = Donor("donor-a", "Example", address, Emails("a@example.com"), null);
            Donor second = Donor("donor-b", "Example", address, Emails("b@example.com"), null);

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { first, second },
                Options(false, false, false, Pairs()));

            Assert.Equal(2, result.Households.Count);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// Proves the address option still requires the same family name: a shared address never merges two different
        /// families.
        /// </summary>
        [Fact]
        public void Resolve_GroupByAddressOn_DifferentFamily_DoesNotGroup()
        {
            PostalAddress address = Address("1 Example Way", "00000");
            Donor first = Donor("donor-a", "Example", address, Emails("a@example.com"), null);
            Donor second = Donor("donor-b", "Sample", address, Emails("b@example.com"), null);

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { first, second },
                Options(true, false, false, Pairs()));

            Assert.Equal(2, result.Households.Count);
        }

        /// <summary>
        /// Proves the address option compares normalized values, so case and runs of whitespace do not split a
        /// household.
        /// </summary>
        [Fact]
        public void Resolve_GroupByAddressOn_NormalizesAddress()
        {
            Donor first = Donor("donor-a", "Example", Address("1 Example Way", "00000"), Emails(), null);
            Donor second = Donor("donor-b", "example", Address(" 1   EXAMPLE   way ", "00000"), Emails(), null);

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { first, second },
                Options(true, false, false, Pairs()));

            Assert.Single(result.Households);
        }

        /// <summary>
        /// Proves that with the address option on, the same normalized address and the same family name form one
        /// household and the join is reported as an address join.
        /// </summary>
        [Fact]
        public void Resolve_GroupByAddressOn_SameAddressSameFamily_Groups()
        {
            PostalAddress address = Address("1 Example Way", "00000");
            Donor first = Donor("donor-a", "Example", address, Emails("a@example.com"), null);
            Donor second = Donor("donor-b", "Example", address, Emails("b@example.com"), null);

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { first, second },
                Options(true, false, false, Pairs()));

            Household household = Assert.Single(result.Households);
            Assert.Equal("hh-donor-a", household.Id);
            Assert.Equal(HouseholdJoinReason.AddressAndFamilyName, household.Members[1].Reason);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// Proves an explicit household id groups donors even when nothing else matches, keeps the caller's household
        /// id and reports how each member joined.
        /// </summary>
        [Fact]
        public void Resolve_HouseholdId_GroupsAndKeepsId()
        {
            Donor first = Donor("donor-a", "Example", Address("1 Example Way", "00000"), Emails("a@example.com"), "family-1");
            Donor second = Donor("donor-b", "Sample", Address("7 Somewhere Else", "22222"), Emails("b@example.com"), "family-1");

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { second, first },
                Options(false, false, false, Pairs()));

            Household household = Assert.Single(result.Households);
            Assert.Equal("family-1", household.Id);
            Assert.Equal("donor-a", household.Primary.Id);
            Assert.Equal("donor-a", household.Members[0].Donor.Id);
            Assert.Equal(HouseholdJoinReason.Primary, household.Members[0].Reason);
            Assert.Equal(HouseholdJoinReason.HouseholdId, household.Members[1].Reason);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// Proves no households and no findings come back for no donors, so an empty batch is not an error.
        /// </summary>
        [Fact]
        public void Resolve_NoDonors_ReturnsEmpty()
        {
            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[0],
                Options(true, true, false, Pairs()));

            Assert.Empty(result.Households);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// Proves that with the plus-tag option off the two addresses stay separate, because the default never guesses
        /// that a tag is disposable.
        /// </summary>
        [Fact]
        public void Resolve_PlusTagOff_DoesNotMatch()
        {
            Donor plain = Donor("donor-a", "Example", Address("1 Example Way", "00000"), Emails("a@example.com"), null);
            Donor tagged = Donor("donor-b", "Example", Address("2 Other Way", "11111"), Emails("a+x@example.com"), null);

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { plain, tagged },
                Options(false, true, false, Pairs()));

            Assert.Equal(2, result.Households.Count);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// Proves the plus-tag option makes <c>a+x@example.com</c> match <c>A@example.com</c>, so one person's tagged
        /// address is not a second donor.
        /// </summary>
        [Fact]
        public void Resolve_PlusTagOn_Matches()
        {
            Donor plain = Donor("donor-a", "Example", Address("1 Example Way", "00000"), Emails("a@example.com"), null);
            Donor tagged = Donor("donor-b", "Example", Address("2 Other Way", "11111"), Emails("a+x@example.com"), null);

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { plain, tagged },
                Options(false, true, true, Pairs()));

            Assert.Single(result.Households);
            Assert.Single(result.Findings);
        }

        /// <summary>
        /// Proves donors are never merged on a matching name alone: the same family name with different addresses and
        /// emails stays two households even with every grouping option on.
        /// </summary>
        [Fact]
        public void Resolve_SameNameOnly_DoesNotMerge()
        {
            Donor first = Donor("donor-a", "Example", Address("1 Example Way", "00000"), Emails("a@example.com"), null);
            Donor second = Donor("donor-b", "Example", Address("2 Other Way", "11111"), Emails("b@example.com"), null);

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { first, second },
                Options(true, true, false, Pairs()));

            Assert.Equal(2, result.Households.Count);
            Assert.Empty(result.Findings);
        }

        /// <summary>
        /// Proves two donors that share an email form one household, with the shared-email finding staff must review
        /// and a subject that names the household.
        /// </summary>
        [Fact]
        public void Resolve_SharedEmail_OneHouseholdWithFinding()
        {
            Donor first = Donor("donor-a", "Example", Address("1 Example Way", "00000"), Emails("a@example.com"), null);
            Donor second = Donor("donor-b", "Example", Address("2 Other Way", "11111"), Emails("A@Example.com "), null);

            HouseholdResult result = HouseholdResolver.Resolve(
                new Donor[] { first, second },
                Options(false, true, false, Pairs()));

            Household household = Assert.Single(result.Households);
            Assert.Equal("hh-donor-a", household.Id);
            Assert.Equal("donor-a", household.Primary.Id);
            Assert.Equal(HouseholdJoinReason.Primary, household.Members[0].Reason);
            Assert.Equal(HouseholdJoinReason.SharedEmail, household.Members[1].Reason);

            ReceiptFinding finding = Assert.Single(result.Findings);
            Assert.Equal("household.shared-email", finding.Code);
            Assert.Equal(ReceiptSeverity.Warning, finding.Severity);
            Assert.Equal("hh-donor-a", finding.SubjectId);
        }

        /// <summary>
        /// Proves the output is independent of input order: 100 seeded shuffles of the same donors produce the same
        /// households, member reasons and findings.
        /// </summary>
        [Fact]
        public void Resolve_ShuffledInput_IdenticalOutput()
        {
            PostalAddress address = Address("1 Example Way", "00000");
            List<Donor> donors = new List<Donor>
            {
                Donor("donor-a", "Example", address, Emails("a@example.com"), null),
                Donor("donor-b", "Example", address, Emails("b@example.com"), null),
                Donor("donor-c", "Sample", Address("2 Other Way", "11111"), Emails("shared@example.com"), null),
                Donor("donor-d", "Sample", Address("3 Third Way", "33333"), Emails("shared@example.com"), null),
                Donor("donor-e", "Example", Address("4 Fourth Way", "44444"), Emails(), "family-2"),
                Donor("donor-f", "Example", Address("5 Fifth Way", "55555"), Emails(), "family-2")
            };
            HouseholdOptions options = Options(true, true, false, Pairs());
            HouseholdResult baseline = HouseholdResolver.Resolve(donors, options);
            string expected = Describe(baseline);
            Assert.Equal(3, baseline.Households.Count);
            Assert.Single(baseline.Findings);

            Random random = new Random(1234);
            for (int attempt = 0; attempt < 100; attempt++)
            {
                List<Donor> shuffled = new List<Donor>(donors);
                for (int i = shuffled.Count - 1; i > 0; i--)
                {
                    int swapWith = random.Next(i + 1);
                    Donor held = shuffled[i];
                    shuffled[i] = shuffled[swapWith];
                    shuffled[swapWith] = held;
                }

                Assert.Equal(expected, Describe(HouseholdResolver.Resolve(shuffled, options)));
            }
        }
        /// <summary>Builds a test address.</summary>
        /// <param name="line1">The street line.</param>
        /// <param name="postalCode">The postal code.</param>
        /// <returns>The address.</returns>
        private static PostalAddress Address(string line1, string postalCode)
        {
            return new PostalAddress(line1, null, "Exampleville", "EX", postalCode, "US");
        }

        /// <summary>Renders a household result as text for comparison.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The text.</returns>
        private static string Describe(HouseholdResult result)
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < result.Households.Count; i++)
            {
                Household household = result.Households[i];
                builder.Append(household.Id).Append(':').Append(household.Primary.Id);
                for (int m = 0; m < household.Members.Count; m++)
                {
                    HouseholdMember member = household.Members[m];
                    builder.Append('|').Append(member.Donor.Id).Append('=').Append(member.Reason);
                }

                builder.Append('\n');
            }

            for (int i = 0; i < result.Findings.Count; i++)
            {
                builder.Append(result.Findings[i].ToString()).Append('\n');
            }

            return builder.ToString();
        }

        /// <summary>Builds a test donor.</summary>
        /// <param name="id">The donor id.</param>
        /// <param name="familyName">The family name.</param>
        /// <param name="address">The address.</param>
        /// <param name="emails">The email addresses.</param>
        /// <param name="householdId">The household id, or null.</param>
        /// <returns>The donor.</returns>
        private static Donor Donor(string id, string familyName, PostalAddress address, IReadOnlyList<string> emails, string? householdId)
        {
            return new Donor(id, "Donor " + id, familyName, address, emails, householdId);
        }

        /// <summary>Makes a list of email addresses.</summary>
        /// <param name="emails">The addresses.</param>
        /// <returns>The list.</returns>
        private static IReadOnlyList<string> Emails(params string[] emails)
        {
            return new List<string>(emails);
        }

        /// <summary>Builds household grouping options.</summary>
        /// <param name="groupByAddress">Whether to group by address.</param>
        /// <param name="mergeBySharedEmail">Whether to merge donors who share an email.</param>
        /// <param name="stripPlusTag">Whether to ignore plus tags in emails.</param>
        /// <param name="doNotMerge">Donor id pairs that must stay apart.</param>
        /// <returns>The options.</returns>
        private static HouseholdOptions Options(bool groupByAddress, bool mergeBySharedEmail, bool stripPlusTag, IReadOnlyList<(string, string)> doNotMerge)
        {
            return new HouseholdOptions(groupByAddress, mergeBySharedEmail, stripPlusTag, doNotMerge);
        }

        /// <summary>Makes a list of donor id pairs.</summary>
        /// <param name="pairs">The pairs.</param>
        /// <returns>The list.</returns>
        private static IReadOnlyList<(string, string)> Pairs(params (string, string)[] pairs)
        {
            return new List<(string, string)>(pairs);
        }
    }
}
