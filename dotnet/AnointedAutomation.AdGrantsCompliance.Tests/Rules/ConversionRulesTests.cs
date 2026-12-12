// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AdGrantsCompliance.Rules;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class ConversionRulesTests
    {
        /// <summary>Proves an account whose export lists no conversion action is an error under the strict rule.</summary>
        [Fact]
        public void NoActions_ConversionNoneError()
        {
            AccountSnapshot snapshot = Snapshot(
                new List<ConversionAction>().AsReadOnly(),
                SampleAccount.Month(2026, 10, 1000, 20, 3));

            IReadOnlyList<AdGrantsFinding> findings = new ConversionNoneRule(new DateOnly(2026, 1, 1)).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
            Assert.Equal("conversion.none", findings[0].RuleId);
        }

        /// <summary>Proves an enabled action the account does not count in Conversions is not tracking, so it is an error.</summary>
        [Fact]
        public void EnabledActionNotIncluded_ConversionNoneError()
        {
            List<ConversionAction> actions = new List<ConversionAction>
            {
                new ConversionAction("Donation", "Website", "Other", EntityStatus.Enabled, false),
            };

            IReadOnlyList<AdGrantsFinding> findings =
                new ConversionNoneRule(new DateOnly(2026, 1, 1)).Evaluate(Snapshot(actions.AsReadOnly()));

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>Proves an unknown creation date adds an info note that the strictest conversion rule was applied.</summary>
        [Fact]
        public void MissingAccountCreated_InfoStrictNote()
        {
            IReadOnlyList<AdGrantsFinding> findings =
                new ConversionNoneRule(null).Evaluate(Snapshot(new List<ConversionAction>().AsReadOnly()));

            Assert.Contains(findings, finding => finding.severity == AdGrantSeverity.Info);
            Assert.Contains("strictest", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>Proves an account created before 2018-01-01 gets a warning with the Smart Bidding note, not an error.</summary>
        [Fact]
        public void CreatedBefore2018_NoneIsWarning()
        {
            IReadOnlyList<AdGrantsFinding> findings = new ConversionNoneRule(new DateOnly(2017, 6, 1))
                .Evaluate(Snapshot(new List<ConversionAction>().AsReadOnly()));

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Contains("Smart Bidding", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a finished month with no conversion is an error that names the month.</summary>
        [Fact]
        public void ZeroMonth_ErrorNamingMonth()
        {
            ConversionZeroMonthRule rule = new ConversionZeroMonthRule(new FixedClock(2026, 12, 10), new DateOnly(2026, 1, 1));

            IReadOnlyList<AdGrantsFinding> findings = rule.Evaluate(Snapshot(new List<ConversionAction>().AsReadOnly(), SampleAccount.Month(2026, 10, 1000, 10, 0)));

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
            Assert.Equal("2026-10", findings[0].Subject);
            Assert.Contains("October 2026", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>Proves the current month is only a warning, because it is not over yet.</summary>
        [Fact]
        public void ZeroCurrentMonth_Warning()
        {
            ConversionZeroMonthRule rule = new ConversionZeroMonthRule(new FixedClock(2026, 12, 10), new DateOnly(2026, 1, 1));

            IReadOnlyList<AdGrantsFinding> findings = rule.Evaluate(Snapshot(new List<ConversionAction>().AsReadOnly(), SampleAccount.Month(2026, 12, 1000, 10, 0)));

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Contains("not over yet", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a month the export gives no conversions for is no data, so neither rule reports it.</summary>
        [Fact]
        public void NullConversionsMonth_NoFinding()
        {
            MonthlyPerformance month = new MonthlyPerformance(new DateOnly(2026, 10, 1), 1000, 10, null);

            Assert.Empty(new ConversionZeroMonthRule(new FixedClock(2026, 12, 10), new DateOnly(2026, 1, 1))
                .Evaluate(Snapshot(new List<ConversionAction>().AsReadOnly(), month)));
            Assert.Empty(new ConversionNonQualifyingRule(NonQualifyingMetrics.Words, 0.9m)
                .Evaluate(Snapshot(new List<ConversionAction>().AsReadOnly(), month)));
        }

        /// <summary>Proves a homepage visit action filed in Purchase is a warning that names its category.</summary>
        [Fact]
        public void HomepageVisitInPurchase_Flagged()
        {
            List<ConversionAction> actions = new List<ConversionAction>
            {
                new ConversionAction("Homepage visit", "Website", "Purchase", EntityStatus.Enabled, true),
            };

            IReadOnlyList<AdGrantsFinding> findings = new ConversionNonQualifyingRule(NonQualifyingMetrics.Words, 0.9m)
                .Evaluate(Snapshot(actions.AsReadOnly(), SampleAccount.Month(2026, 10, 1000, 100, 10)));

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Equal("Homepage visit", findings[0].Subject);
            Assert.Contains("in category 'Purchase'", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>Proves the same action passes when it is filed in Other and not counted in Conversions.</summary>
        [Fact]
        public void HomepageVisitInOtherNotIncluded_Passes()
        {
            List<ConversionAction> actions = new List<ConversionAction>
            {
                new ConversionAction("Homepage visit", "Website", "Other", EntityStatus.Enabled, false),
            };

            Assert.Empty(new ConversionNonQualifyingRule(NonQualifyingMetrics.Words, 0.9m)
                .Evaluate(Snapshot(actions.AsReadOnly(), SampleAccount.Month(2026, 10, 1000, 100, 10))));
        }

        /// <summary>Proves an action filed in Other that is still counted in Conversions is a warning.</summary>
        [Fact]
        public void HomepageVisitInOtherButIncluded_Flagged()
        {
            List<ConversionAction> actions = new List<ConversionAction>
            {
                new ConversionAction("Homepage visit", "Website", "Other", EntityStatus.Enabled, true),
            };

            IReadOnlyList<AdGrantsFinding> findings = new ConversionNonQualifyingRule(NonQualifyingMetrics.Words, 0.9m)
                .Evaluate(Snapshot(actions.AsReadOnly(), SampleAccount.Month(2026, 10, 1000, 100, 10)));

            Assert.Single(findings);
            Assert.Contains("counted in Conversions", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a month whose conversions are 90 percent of its clicks is a warning that gives the share.</summary>
        [Fact]
        public void ConversionsNinetyPercentOfClicks_Warning()
        {
            IReadOnlyList<AdGrantsFinding> findings = new ConversionNonQualifyingRule(NonQualifyingMetrics.Words, 0.9m)
                .Evaluate(Snapshot(new List<ConversionAction>().AsReadOnly(), SampleAccount.Month(2026, 10, 10000, 100, 90)));

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Contains("90.0%", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a month whose conversions are 10 percent of its clicks is not reported.</summary>
        [Fact]
        public void ConversionsTenPercentOfClicks_NoFinding()
        {
            Assert.Empty(new ConversionNonQualifyingRule(NonQualifyingMetrics.Words, 0.9m)
                .Evaluate(Snapshot(new List<ConversionAction>().AsReadOnly(), SampleAccount.Month(2026, 10, 10000, 100, 10))));
        }

        /// <summary>Proves an account whose performance export says tracking is off is still an error.</summary>
        [Fact]
        public void TrackingOff_ConversionNoneError()
        {
            AccountSnapshot snapshot = new AccountSnapshot(
                new List<CampaignData> { SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")) }.AsReadOnly(),
                new List<MonthlyPerformance> { SampleAccount.Month(2026, 10, 1000, 20, 3) }.AsReadOnly(),
                2,
                new ConversionTracking(false, ConversionCategory.Other),
                new List<ConversionAction>().AsReadOnly());

            IReadOnlyList<AdGrantsFinding> findings = new ConversionNoneRule(new DateOnly(2026, 1, 1)).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>Proves an account whose conversions are filed in a category other than Other is a warning.</summary>
        [Fact]
        public void AccountCategoryNotOther_Warning()
        {
            AccountSnapshot snapshot = new AccountSnapshot(
                new List<CampaignData> { SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")) }.AsReadOnly(),
                new List<MonthlyPerformance> { SampleAccount.Month(2026, 10, 1000, 100, 10) }.AsReadOnly(),
                2,
                new ConversionTracking(true, ConversionCategory.None),
                new List<ConversionAction>().AsReadOnly());

            IReadOnlyList<AdGrantsFinding> findings =
                new ConversionNonQualifyingRule(NonQualifyingMetrics.Words, 0.9m).Evaluate(snapshot);

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
        }

        /// <summary>Proves a zero month is only a warning for an account created before 2018-01-01, with the reason given.</summary>
        [Fact]
        public void CreatedBefore2018_ZeroMonthIsWarning()
        {
            ConversionZeroMonthRule rule = new ConversionZeroMonthRule(new FixedClock(2026, 12, 10), new DateOnly(2017, 6, 1));

            IReadOnlyList<AdGrantsFinding> findings = rule.Evaluate(Snapshot(new List<ConversionAction>().AsReadOnly(), SampleAccount.Month(2026, 10, 1000, 10, 0)));

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Warning, findings[0].severity);
            Assert.Contains("Smart Bidding", findings[0].Message, StringComparison.Ordinal);
        }

        private static AccountSnapshot Snapshot(
            IReadOnlyList<ConversionAction> actions,
            params MonthlyPerformance[] months)
        {
            List<CampaignData> campaigns = new List<CampaignData>
            {
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")),
            };

            return new AccountSnapshot(
                campaigns.AsReadOnly(),
                new List<MonthlyPerformance>(months).AsReadOnly(),
                2,
                new ConversionTracking(true, ConversionCategory.Other),
                actions);
        }

        private sealed class FixedClock : TimeProvider
        {
            private readonly DateTimeOffset _now;

            internal FixedClock(int year, int month, int day)
            {
                _now = new DateTimeOffset(year, month, day, 0, 0, 0, TimeSpan.Zero);
            }

            public override DateTimeOffset GetUtcNow()
            {
                return _now;
            }
        }
    }
}
