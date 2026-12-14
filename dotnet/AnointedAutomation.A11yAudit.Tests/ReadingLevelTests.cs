// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #855: the report text stays at about grade 8 on the Flesch-Kincaid scale, so a content owner who reads at
    /// a school level can act on it. The scale is documented in the package README and in <c>ReadingLevel</c>.
    /// </summary>
    public class ReadingLevelTests
    {
        /// <summary>The highest grade the report text may score, "about grade 8" with room for a name or a URL.</summary>
        private const double HighestGrade = 9.0;

        /// <summary>
        /// Proves the syllable count agrees with a person's count on words the report uses, so the grade below is
        /// measured with a sound counter: a silent final e is dropped, a final le is spoken, and a short word stays one.
        /// </summary>
        [Fact]
        public void CountSyllables_KnownWords()
        {
            Assert.Equal(2, ReadingLevel.CountSyllables("image"));
            Assert.Equal(1, ReadingLevel.CountSyllables("the"));
            Assert.Equal(4, ReadingLevel.CountSyllables("accessible"));
            Assert.Equal(2, ReadingLevel.CountSyllables("table"));
        }

        /// <summary>
        /// Proves every plain-language row and every fixed sentence of the report scores at or below grade 9, so an edit
        /// that brings back a long technical sentence fails this test instead of reaching the person who reads it.
        /// </summary>
        [Fact]
        public void AllPlainTextAndTemplates_GradeAtMost9()
        {
            List<KeyValuePair<string, string>> texts = new List<KeyValuePair<string, string>>();

            IReadOnlyList<RulePlainText.PlainText> rows = RulePlainText.All();
            for (int i = 0; i < rows.Count; i++)
            {
                texts.Add(new KeyValuePair<string, string>(rows[i].RuleId + " what is wrong", rows[i].WhatIsWrong));
                texts.Add(new KeyValuePair<string, string>(rows[i].RuleId + " who it affects", rows[i].WhyItMatters));
                texts.Add(new KeyValuePair<string, string>(rows[i].RuleId + " how to fix", rows[i].HowToFix));
            }

            IReadOnlyList<string> templates = A11yReportBuilder.TemplateSentences();
            for (int i = 0; i < templates.Count; i++)
            {
                texts.Add(new KeyValuePair<string, string>("template " + (i + 1), templates[i]));
            }

            Assert.True(texts.Count > 0, "There is no text to score.");
            System.Text.StringBuilder tooHard = new System.Text.StringBuilder();
            for (int i = 0; i < texts.Count; i++)
            {
                double grade = ReadingLevel.FleschKincaidGrade(texts[i].Value);
                if (grade > HighestGrade)
                {
                    tooHard.Append('\n').Append(texts[i].Key).Append(": grade ")
                        .Append(grade.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture))
                        .Append(" - ").Append(texts[i].Value);
                }
            }

            Assert.True(
                tooHard.Length == 0,
                "Text above grade " + HighestGrade.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ":" + tooHard);
        }

        /// <summary>Proves blank text scores 0 instead of dividing by zero, so a caller cannot get a wrong grade.</summary>
        [Fact]
        public void FleschKincaidGrade_BlankText_ScoresZero()
        {
            Assert.Equal(0, ReadingLevel.FleschKincaidGrade("   "));
        }
    }
}
