// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>Tests of the cue, gazetteer and capitalised-sequence name detector.</summary>
    public sealed class NameDetectorTests
    {
        /// <summary>Proves a full gazetteer name is found in any case and inside a sentence, with its exact span.</summary>
        [Fact]
        public void Detect_GazetteerFullName_AnyCase_Found()
        {
            NameDetector detector = new NameDetector(new string[] { "Mary Okafor" }, false, false);

            IReadOnlyList<RedactionMatch> matches = detector.Detect("we prayed with MARY OKAFOR today");

            RedactionMatch match = Assert.Single(matches);
            Assert.Equal(DetectorIds.NameGazetteer, match.DetectorId);
            Assert.Equal(RedactionCategory.PersonName, match.category);
            Assert.Equal(15, match.start);
            Assert.Equal(11, match.length);
            Assert.Equal("MARY OKAFOR", match.Value);
            Assert.Equal(0.95, match.confidence, 2);
        }

        /// <summary>Proves the gazetteer finds only the names it lists: the first name alone is not a match.</summary>
        [Fact]
        public void Detect_FirstNameNotInGazetteer_NotFoundByGazetteer()
        {
            NameDetector detector = new NameDetector(new string[] { "Mary Okafor" }, false, false);

            Assert.Empty(detector.Detect("Mary came"));
        }

        /// <summary>Proves a listed first name alone is found, so a caller can list people by one token.</summary>
        [Fact]
        public void Detect_FirstNameInGazetteer_Found()
        {
            NameDetector detector = new NameDetector(new string[] { "Mary" }, false, false);

            RedactionMatch match = Assert.Single(detector.Detect("Mary came"));
            Assert.Equal("Mary", match.Value);
            Assert.Equal(DetectorIds.NameGazetteer, match.DetectorId);
        }

        /// <summary>Proves the longest gazetteer entry wins, so <c>Mary Okafor</c> is one match and not <c>Mary</c>.</summary>
        [Fact]
        public void Detect_GazetteerLongestEntryWins()
        {
            NameDetector detector = new NameDetector(new string[] { "Mary", "Mary Okafor" }, false, false);

            RedactionMatch match = Assert.Single(detector.Detect("Mary Okafor prayed"));
            Assert.Equal("Mary Okafor", match.Value);
            Assert.Equal(11, match.length);
        }

        /// <summary>Proves a gazetteer name must be a whole token sequence, so a longer word is not a name.</summary>
        [Fact]
        public void Detect_GazetteerWholeTokensOnly()
        {
            NameDetector detector = new NameDetector(new string[] { "Mary" }, false, false);

            Assert.Empty(detector.Detect("Maryland is a state"));
        }

        /// <summary>Proves a gazetteer entry is normalised, so extra spaces and lower case still match.</summary>
        [Fact]
        public void Detect_GazetteerEntryIsNormalized()
        {
            NameDetector detector = new NameDetector(new string[] { "  mary   okafor " }, false, false);

            RedactionMatch match = Assert.Single(detector.Detect("Mary Okafor prayed"));
            Assert.Equal("Mary Okafor", match.Value);
        }

        /// <summary>Proves a role cue finds the one to three capitalised tokens after it with confidence 0.80.</summary>
        [Fact]
        public void Detect_PastorCue_FindsFollowingName_Confidence080()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), true, false);

            RedactionMatch match = Assert.Single(detector.Detect("Pastor John Mills called"));
            Assert.Equal(DetectorIds.Name, match.DetectorId);
            Assert.Equal(7, match.start);
            Assert.Equal(10, match.length);
            Assert.Equal("John Mills", match.Value);
            Assert.Equal(0.80, match.confidence, 2);
        }

        /// <summary>Proves a title with one capitalised token finds a single name.</summary>
        [Fact]
        public void Detect_HonorificWithOneToken_FindsName()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), true, false);

            RedactionMatch match = Assert.Single(detector.Detect("We asked Dr. Hale to pray."));
            Assert.Equal("Hale", match.Value);
            Assert.Equal(0.80, match.confidence, 2);
        }

        /// <summary>Proves a cue with no capitalised name after it finds nothing and does not throw.</summary>
        [Fact]
        public void Detect_CueWithoutName_FindsNothing()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), true, false);

            Assert.Empty(detector.Detect("Pastor called"));
            Assert.Empty(detector.Detect("Pastor"));
            Assert.Empty(detector.Detect("Pastor Jesus prayed"));
        }

        /// <summary>Proves stop words never count as a name, so a sentence of them alone finds nothing.</summary>
        [Fact]
        public void Detect_StopWordsOnly_FindsNothing()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), true, true);

            Assert.Empty(detector.Detect("The Lord Jesus Christ on Sunday"));
        }

        /// <summary>Proves a capitalised pair in the middle of a sentence is found with confidence 0.50.</summary>
        [Fact]
        public void Detect_CapitalisedPair_NotAtSentenceStart_Confidence050()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), false, true);

            RedactionMatch match = Assert.Single(detector.Detect("We met Mary Okafor today."));
            Assert.Equal(DetectorIds.Name, match.DetectorId);
            Assert.Equal(7, match.start);
            Assert.Equal(11, match.length);
            Assert.Equal(0.50, match.confidence, 2);
        }

        /// <summary>Proves a capitalised three-token sequence is found, so a middle name stays in the span.</summary>
        [Fact]
        public void Detect_CapitalisedThreeTokens_Confidence050()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), false, true);

            RedactionMatch match = Assert.Single(detector.Detect("We met Anna Maria Hale today."));
            Assert.Equal("Anna Maria Hale", match.Value);
            Assert.Equal(0.50, match.confidence, 2);
        }

        /// <summary>Proves a pair that starts a sentence is left alone, because a sentence always starts with a capital.</summary>
        [Fact]
        public void Detect_CapitalisedPair_AtSentenceStart_FindsNothing()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), false, true);

            Assert.Empty(detector.Detect("Mary Okafor prayed."));
        }

        /// <summary>Proves a run of four capitalised words is left alone, because a heading is not a name.</summary>
        [Fact]
        public void Detect_CapitalisedFourTokenRun_FindsNothing()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), false, true);

            Assert.Empty(detector.Detect("We met Anna Maria Hale Smith today."));
        }

        /// <summary>Proves a name in lower case is not found by the sequence pass.</summary>
        [Fact]
        public void Detect_LowerCaseName_FindsNothing()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), false, true);

            Assert.Empty(detector.Detect("we met mary okafor today"));
        }

        /// <summary>Proves a gazetteer span is not reported again by the capitalised-sequence pass.</summary>
        [Fact]
        public void Detect_GazetteerSpanNotReportedAgain()
        {
            NameDetector detector = new NameDetector(new string[] { "Mary Okafor" }, false, true);

            RedactionMatch match = Assert.Single(detector.Detect("We met Mary Okafor today."));
            Assert.Equal(DetectorIds.NameGazetteer, match.DetectorId);
            Assert.Equal(0.95, match.confidence, 2);
        }

        /// <summary>Proves a cue name and a capitalised name later in the same sentence are both found and do not overlap.</summary>
        [Fact]
        public void Detect_CueAndCapitalisedNames_DoNotOverlap()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), true, true);

            IReadOnlyList<RedactionMatch> matches = detector.Detect("Pastor John Mills called Mary Okafor.");

            Assert.Equal(2, matches.Count);
            Assert.Equal("John Mills", matches[0].Value);
            Assert.Equal("Mary Okafor", matches[1].Value);
        }

        /// <summary>Proves a null gazetteer is rejected, because the caller must say that there is none.</summary>
        [Fact]
        public void Constructor_NullGazetteer_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new NameDetector(null!, false, false));
        }

        /// <summary>Proves a blank gazetteer entry is rejected and its message names the entry index.</summary>
        [Fact]
        public void Constructor_BlankGazetteerEntry_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new NameDetector(new string[] { "Mary", "   " }, false, false));

            Assert.Contains("index 1", error.Message);
        }

        /// <summary>Proves a null prompt is rejected.</summary>
        [Fact]
        public void Detect_NullText_ThrowsArgumentNullException()
        {
            NameDetector detector = new NameDetector(Array.Empty<string>(), true, true);

            Assert.Throws<ArgumentNullException>(() => detector.Detect(null!));
        }
    }
}
