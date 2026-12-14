// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AdGrantsCompliance.Rules;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class KeywordRulesTests
    {
        /// <summary>Builds a snapshot that holds one campaign with one ad group of the given keywords.</summary>
        /// <param name="keywords">The keywords.</param>
        /// <returns>The snapshot.</returns>
        private static AccountSnapshot SnapshotOf(params KeywordData[] keywords)
        {
            AdGroupData adGroup = SampleAccount.AdGroup("Mentoring", 2, keywords);
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.CampaignOf(
                    GeoSetting.Presence,
                    new List<GeoTarget> { SampleAccount.City("Denver") }.AsReadOnly(),
                    adGroup));

            return snapshot;
        }

        /// <summary>Proves Quality Score 2 is an error under the default threshold, because the guide's prose forbids 1 and 2.</summary>
        [Fact]
        public void QualityScore2_Error()
        {
            IReadOnlyList<AdGrantsFinding> findings =
                new QualityScoreRule(2).Evaluate(SnapshotOf(SampleAccount.Keyword("mentoring for teens", 2)));

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
            Assert.Equal("mentoring for teens", findings[0].Subject);
        }

        /// <summary>Proves Quality Score 3 passes the default threshold, so a compliant keyword is not reported.</summary>
        [Fact]
        public void QualityScore3_Passes()
        {
            Assert.Empty(new QualityScoreRule(2).Evaluate(SnapshotOf(SampleAccount.Keyword("mentoring for teens", 3))));
        }

        /// <summary>
        /// Proves a keyword whose export gives no score (a <c>--</c> cell, stored as 0) passes, because an unknown score
        /// is never invented.
        /// </summary>
        [Fact]
        public void QualityScoreNull_Passes()
        {
            Assert.Empty(new QualityScoreRule(2).Evaluate(SnapshotOf(SampleAccount.Keyword("mentoring for teens", 0))));
        }

        /// <summary>
        /// Proves a higher threshold flags a score the default lets pass: with the threshold at 3, which is the
        /// QualityScoreMinimum of 4 the issue names, a score of 3 is an error.
        /// </summary>
        [Fact]
        public void QualityScoreMinimum4_Score3_Error()
        {
            IReadOnlyList<AdGrantsFinding> findings =
                new QualityScoreRule(3).Evaluate(SnapshotOf(SampleAccount.Keyword("mentoring for teens", 3)));

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>
        /// Proves the Quality Score finding is marked unconfirmed, because the policy prose and the automated-rule text
        /// name different lines.
        /// </summary>
        [Fact]
        public void QualityScoreFinding_IsUnconfirmed()
        {
            IReadOnlyList<AdGrantsFinding> findings =
                new QualityScoreRule(2).Evaluate(SnapshotOf(SampleAccount.Keyword("mentoring for teens", 2)));

            Assert.Single(findings);
            Assert.Equal(FindingConfidence.Unconfirmed, findings[0].confidence);
            Assert.Contains("above 3", findings[0].Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a paused keyword is not checked by either rule, because it does not serve: a score of 2 would
        /// otherwise be reported for a keyword that cannot spend.
        /// </summary>
        [Fact]
        public void PausedKeyword_NotChecked()
        {
            KeywordData paused = new KeywordData(
                "mentor",
                2,
                null,
                null,
                "Phrase",
                EntityStatus.Paused);
            AccountSnapshot snapshot = SnapshotOf(paused);

            Assert.Empty(new QualityScoreRule(2).Evaluate(snapshot));
            Assert.Empty(new SingleWordKeywordRule(Array.Empty<string>(), Array.Empty<string>()).Evaluate(snapshot));
        }

        /// <summary>
        /// Proves the single-word rule normalizes match-type punctuation and case both ways: the ten documented words
        /// pass however the export writes them, a word that is not on the list fails, and a phrase of two words passes.
        /// </summary>
        /// <param name="keyword">The keyword text.</param>
        /// <param name="expectedFindings">The number of findings expected.</param>
        [Theory]
        [InlineData("donate", 0)]
        [InlineData("[volunteer]", 0)]
        [InlineData("+NGO", 0)]
        [InlineData("\"Charity\"", 0)]
        [InlineData("shoes", 1)]
        [InlineData("\"youth ministry\"", 0)]
        public void SingleWord(string keyword, int expectedFindings)
        {
            SingleWordKeywordRule rule = new SingleWordKeywordRule(Array.Empty<string>(), Array.Empty<string>());

            IReadOnlyList<AdGrantsFinding> findings = rule.Evaluate(SnapshotOf(SampleAccount.Keyword(keyword, 9)));

            Assert.Equal(expectedFindings, findings.Count);
        }

        /// <summary>
        /// Proves a configured brand term is allowed as a single-word keyword, and that the match ignores brackets and
        /// case, so <c>[GraceChurch]</c> matches the configured <c>gracechurch</c>.
        /// </summary>
        [Fact]
        public void ConfiguredBrandTerm_Passes()
        {
            SingleWordKeywordRule rule = new SingleWordKeywordRule(new[] { "gracechurch" }, Array.Empty<string>());

            Assert.Empty(rule.Evaluate(SnapshotOf(SampleAccount.Keyword("[GraceChurch]", 9))));
        }

        /// <summary>Proves a configured approved medical condition is allowed as a single-word keyword.</summary>
        [Fact]
        public void ConfiguredMedicalTerm_Passes()
        {
            SingleWordKeywordRule rule = new SingleWordKeywordRule(Array.Empty<string>(), new[] { "diabetes" });

            Assert.Empty(rule.Evaluate(SnapshotOf(SampleAccount.Keyword("Diabetes", 9))));
        }

        /// <summary>
        /// Proves a brand term is matched whole and never as a prefix: the brand <c>grace</c> does not allow the
        /// keyword <c>graceful</c>, so a configured term cannot hide unrelated single words.
        /// </summary>
        [Fact]
        public void BrandTermIsNotSubstringMatch()
        {
            SingleWordKeywordRule rule = new SingleWordKeywordRule(new[] { "grace" }, Array.Empty<string>());

            IReadOnlyList<AdGrantsFinding> findings = rule.Evaluate(SnapshotOf(SampleAccount.Keyword("graceful", 9)));

            Assert.Single(findings);
            Assert.Equal(AdGrantSeverity.Error, findings[0].severity);
        }

        /// <summary>
        /// Proves a negative keyword is skipped by both rules, because it removes a match instead of serving an ad and
        /// the policy rules apply to the keywords that can serve.
        /// </summary>
        [Fact]
        public void NegativeMatchType_Skipped()
        {
            KeywordData negative = new KeywordData(
                "mentor",
                2,
                null,
                null,
                "Negative phrase",
                EntityStatus.Enabled);
            AccountSnapshot snapshot = SnapshotOf(negative);

            Assert.Empty(new QualityScoreRule(2).Evaluate(snapshot));
            Assert.Empty(new SingleWordKeywordRule(Array.Empty<string>(), Array.Empty<string>()).Evaluate(snapshot));
        }

        /// <summary>
        /// Proves the one normalization strips the wrapping punctuation of a phrase, the leading plus of a token, the
        /// extra spaces and the letter case, so every rule compares the same form.
        /// </summary>
        [Fact]
        public void Normalize_StripsPunctuationAndCase()
        {
            Assert.Equal("youth ministry", KeywordText.Normalize(" [Youth +Ministry] "));
            Assert.Equal(2, KeywordText.TokenCount("youth ministry"));
        }
    }
}
