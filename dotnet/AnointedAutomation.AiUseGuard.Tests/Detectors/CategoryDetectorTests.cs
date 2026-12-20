// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Redaction;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Detectors
{
    /// <summary>
    /// Tests the category detector: the whole-sentence and whole-paragraph spans, the hit threshold, the phrase and
    /// pattern rules, the block action, the strictness scale and every error path.
    /// </summary>
    public class CategoryDetectorTests
    {

        private const string BlockPack =
            "{ \"category\": \"counseling\", \"action\": \"block\", \"phrases\": [\"confession\", \"abuse\"], \"patterns\": [], \"minHits\": 2 }";

        private const string ConflictPatternPack =
            "{ \"category\": \"medical\", \"action\": \"mask-sentence\", \"phrases\": [\"chart\"], \"patterns\": [\"[0-9]{3}-[0-9]{2}-[0-9]{4}\"], \"minHits\": 2 }";
        private const string CounselingPack =
            "{ \"category\": \"counseling\", \"action\": \"mask-sentence\", \"phrases\": [\"confession\", \"counseling session\"], \"patterns\": [], \"minHits\": 2 }";

        private const string ParagraphPack =
            "{ \"category\": \"counseling\", \"action\": \"mask-paragraph\", \"phrases\": [\"confession\", \"abuse\"], \"patterns\": [], \"minHits\": 2 }";

        private const string SinglePhrasePack =
            "{ \"category\": \"pastoral-care\", \"action\": \"mask-sentence\", \"phrases\": [\"affair\"], \"patterns\": [], \"minHits\": 1 }";

        private const string TwoPhraseSentencePack =
            "{ \"category\": \"counseling\", \"action\": \"mask-sentence\", \"phrases\": [\"confession\", \"abuse\"], \"patterns\": [], \"minHits\": 2 }";

        /// <summary>Proves a blank prompt gives no detection instead of an error.</summary>
        [Fact]
        public void Detect_BlankText_FindsNothing()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(CounselingPack));

            Assert.Empty(detector.Detect("   "));
            Assert.Empty(detector.Detect(string.Empty));
        }

        /// <summary>Proves a block pack reports the block action and the strictest weight on the shared scale.</summary>
        [Fact]
        public void Detect_BlockAction_ReturnsStrictness100AndActionBlock()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(BlockPack));

            Assert.Equal(CategoryAction.Block, detector.Action);
            Assert.Equal(SensitiveContentAction.Block, detector.action);
            Assert.Equal(100, detector.Strictness);
            Assert.Single(detector.Detect("Her confession and the abuse came out."));
        }

        /// <summary>Proves the category a pack reports comes from its name: a counseling pack is a counseling note.</summary>
        [Fact]
        public void Detect_CounselingPack_ReportsACounselingNote()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(CounselingPack));

            IReadOnlyList<Detection> matches = detector.Detect(
                "We had a counseling session and a confession. The weather was fine.");

            Assert.Equal(RedactionCategory.CounselingNote, matches[0].category);
            Assert.Equal(0.7, matches[0].confidence, 6);
        }

        /// <summary>Proves the sentence and paragraph actions carry the weights below a block.</summary>
        [Fact]
        public void Detect_MaskActions_ReturnTheirStrictness()
        {
            CategoryDetector paragraph = new CategoryDetector(CategoryPackLoader.FromJson(ParagraphPack));
            CategoryDetector sentence = new CategoryDetector(CategoryPackLoader.FromJson(CounselingPack));

            Assert.Equal(40, paragraph.Strictness);
            Assert.Equal(SensitiveContentAction.Mask, paragraph.action);
            Assert.Equal(30, sentence.Strictness);
            Assert.Equal(SensitiveContentAction.Mask, sentence.action);
        }

        /// <summary>Proves a paragraph below the threshold is left alone, so a blank line splits the units.</summary>
        [Fact]
        public void Detect_MaskParagraph_BelowThreshold_FindsNothing()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(ParagraphPack));

            Assert.Empty(detector.Detect("First line has a confession.\n\nSecond line has nothing."));
        }

        /// <summary>Proves the paragraph action masks the whole paragraph, across its lines, and only that paragraph.</summary>
        [Fact]
        public void Detect_MaskParagraph_SpansWholeParagraph()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(ParagraphPack));

            IReadOnlyList<Detection> matches = detector.Detect(
                "First line has a confession\nand an abuse report.\n\nAnother paragraph here.");

            Detection match = Assert.Single(matches);
            Assert.Equal(0, match.start);
            Assert.Equal("First line has a confession\nand an abuse report.", match.Value);
        }

        /// <summary>Proves the detector rejects a null pack and a null prompt.</summary>
        [Fact]
        public void Detect_NullInput_Throws()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(CounselingPack));

            Assert.Throws<ArgumentNullException>(() => new CategoryDetector(null!));
            Assert.Throws<ArgumentNullException>(() => detector.Detect(null!));
        }

        /// <summary>Proves one sentence with two phrases gives one detection, so a sentence is masked once.</summary>
        [Fact]
        public void Detect_OneSentence_ReturnsOneDetection()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(CounselingPack));

            Assert.Single(detector.Detect("A confession inside a counseling session."));
        }

        /// <summary>Proves a pattern counts toward the threshold, so phrases and patterns share the hit count.</summary>
        [Fact]
        public void Detect_Pattern_CountsTowardTheThreshold()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(ConflictPatternPack));

            Assert.Single(detector.Detect("Chart 123-45-6789 filed."));
            Assert.Empty(detector.Detect("Chart filed."));
        }

        /// <summary>Proves a phrase is found in any case.</summary>
        [Fact]
        public void Detect_PhraseInAnotherCase_IsCounted()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(SinglePhrasePack));

            Assert.Single(detector.Detect("Their AFFAIR was quiet."));
        }

        /// <summary>Proves a phrase inside a longer word is not counted, so <c>affairsx</c> does not match <c>affair</c>.</summary>
        [Fact]
        public void Detect_PhraseInsideLongerWord_NotCounted()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(SinglePhrasePack));

            Assert.Empty(detector.Detect("Their affairsx were quiet."));
            Assert.Empty(detector.Detect("The conference met."));
            Assert.Single(detector.Detect("Their affair was quiet."));
        }

        /// <summary>Proves a sentence below the pack's threshold is left alone.</summary>
        [Fact]
        public void Detect_SentenceWithOnePhrase_MinHitsTwo_FindsNothing()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(CounselingPack));

            Assert.Empty(detector.Detect("We had a counseling session. The weather was fine."));
        }

        /// <summary>Proves a sentence that holds two phrases is masked as one whole sentence, not as the two phrases.</summary>
        [Fact]
        public void Detect_SentenceWithTwoPhrases_MinHitsTwo_MasksWholeSentence()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(CounselingPack));

            IReadOnlyList<Detection> matches = detector.Detect(
                "We had a counseling session and a confession. The weather was fine.");

            Detection match = Assert.Single(matches);
            Assert.Equal("We had a counseling session and a confession.", match.Value);
            Assert.Equal(0, match.start);
            Assert.Equal(45, match.length);
            Assert.Equal("category.counseling", match.DetectorId);
        }

        /// <summary>
        /// Proves a stop inside a word does not end the sentence, so an address in a sensitive sentence stays inside the
        /// one span the mask covers instead of leaving the rest of the value in the prompt.
        /// </summary>
        [Fact]
        public void Detect_StopInsideAWord_DoesNotEndTheSentence()
        {
            CategoryDetector detector = TestGuards.PastoralVisit();

            IReadOnlyList<Detection> matches = detector.Detect(
                "Pastoral visit: mary@example.org asked for prayer. Next item.");

            Detection match = Assert.Single(matches);
            Assert.Equal("Pastoral visit: mary@example.org asked for prayer.", match.Value);
        }

        /// <summary>
        /// Proves a stop ends a sentence only when white space or the end of the text follows it, so two stops in a row
        /// and a stop with no space stay inside one unit and their phrases still add up to the threshold.
        /// </summary>
        [Fact]
        public void Detect_StopWithoutFollowingWhitespace_DoesNotSplitTheSentence()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(TwoPhraseSentencePack));

            IReadOnlyList<Detection> matches = detector.Detect("Really?! A confession!abuse report.");

            Detection match = Assert.Single(matches);
            Assert.Equal("A confession!abuse report.", match.Value);
        }

        /// <summary>Proves trailing text with no sentence terminator is still scanned as a sentence.</summary>
        [Fact]
        public void Detect_UnterminatedTrailingText_ScansLastSentence()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(CounselingPack));

            IReadOnlyList<Detection> matches = detector.Detect("Hi. a counseling session and a confession");

            Detection match = Assert.Single(matches);
            Assert.Equal("a counseling session and a confession", match.Value);
        }

        /// <summary>Proves a block pack makes the engine refuse the prompt, with the category and no raw text.</summary>
        [Fact]
        public void Redact_BlockPack_ReturnsBlockedWithTheCategoryAndNoText()
        {
            CategoryDetector detector = new CategoryDetector(CategoryPackLoader.FromJson(BlockPack));
            RedactionPolicy policy = new RedactionPolicy(new IDetector[] { detector }, MaskingKind.Label);

            RedactionResult result = new RedactionEngine().Redact("Her confession and the abuse came out.", policy);

            Assert.True(result.IsBlocked);
            Assert.Null(result.MaskedText);
            Assert.Equal(RedactionCategory.CounselingNote, result.blockedCategory);
            Assert.DoesNotContain("confession", result.ToJson());
        }
    }
}
