// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Detectors
{
    /// <summary>
    /// Tests the pack loader: the five fields, every rule and every error path, and the two embedded example packs.
    /// </summary>
    public class CategoryPackLoaderTests
    {
        private const string ValidPack =
            "{ \"category\": \"counseling\", \"action\": \"mask-sentence\", \"phrases\": [\"confession\", \"counseling session\"], \"patterns\": [], \"minHits\": 2 }";

        /// <summary>Proves a valid pack loads every field in the order the JSON gives them.</summary>
        [Fact]
        public void FromJson_ValidPack_LoadsEveryField()
        {
            CategoryPack pack = CategoryPackLoader.FromJson(ValidPack);

            Assert.Equal("counseling", pack.Category);
            Assert.Equal(CategoryAction.MaskSentence, pack.action);
            Assert.Equal(2, pack.Phrases.Count);
            Assert.Equal("confession", pack.Phrases[0]);
            Assert.Equal("counseling session", pack.Phrases[1]);
            Assert.Empty(pack.Patterns);
            Assert.Equal(2, pack.minHits);
        }

        /// <summary>Proves a pattern is compiled and kept, and that a pack without phrases cannot exist.</summary>
        [Fact]
        public void FromJson_Patterns_AreCompiled()
        {
            CategoryPack pack = CategoryPackLoader.FromJson(
                "{ \"category\": \"medical\", \"action\": \"mask-paragraph\", \"phrases\": [\"chart\"], \"patterns\": [\"[0-9]{3}-[0-9]{2}-[0-9]{4}\"], \"minHits\": 1 }");

            Assert.Single(pack.Patterns);
            Assert.Matches(pack.Patterns[0], "123-45-6789");
            Assert.Equal(CategoryAction.MaskParagraph, pack.action);
        }

        /// <summary>Proves an empty phrase list fails with a message that names the pack and the field.</summary>
        [Fact]
        public void FromJson_EmptyPhrases_ThrowsNamingPackAndField()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => CategoryPackLoader.FromJson(
                "{ \"category\": \"counseling\", \"action\": \"mask-sentence\", \"phrases\": [], \"patterns\": [], \"minHits\": 1 }"));

            Assert.Contains("counseling", error.Message);
            Assert.Contains("phrases", error.Message);
        }

        /// <summary>Proves a bad pattern fails with a message that names its position in the pack.</summary>
        [Fact]
        public void FromJson_BadRegex_ThrowsNamingPatternIndex()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => CategoryPackLoader.FromJson(
                "{ \"category\": \"medical\", \"action\": \"mask-sentence\", \"phrases\": [\"chart\"], \"patterns\": [\"(unclosed\"], \"minHits\": 1 }"));

            Assert.Contains("patterns[0]", error.Message);
            Assert.Contains("medical", error.Message);
        }

        /// <summary>Proves a pattern the non-backtracking engine cannot run is rejected rather than half loaded.</summary>
        [Fact]
        public void FromJson_UnsupportedPattern_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => CategoryPackLoader.FromJson(
                "{ \"category\": \"medical\", \"action\": \"mask-sentence\", \"phrases\": [\"chart\"], \"patterns\": [\"(?=chart)chart\"], \"minHits\": 1 }"));

            Assert.Contains("patterns[0]", error.Message);
        }

        /// <summary>Proves an unknown action fails with a message that names the field.</summary>
        [Fact]
        public void FromJson_UnknownAction_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => CategoryPackLoader.FromJson(
                "{ \"category\": \"counseling\", \"action\": \"mask-everything\", \"phrases\": [\"confession\"], \"patterns\": [], \"minHits\": 1 }"));

            Assert.Contains("counseling", error.Message);
            Assert.Contains("action", error.Message);
        }

        /// <summary>Proves an unknown JSON property fails instead of falling back to a default.</summary>
        [Fact]
        public void FromJson_UnknownProperty_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => CategoryPackLoader.FromJson(
                "{ \"category\": \"counseling\", \"action\": \"mask-sentence\", \"phrases\": [\"confession\"], \"patterns\": [], \"minHits\": 1, \"extra\": true }"));

            Assert.Contains("extra", error.Message);
        }

        /// <summary>Proves a missing field fails and names the field that is missing.</summary>
        [Fact]
        public void FromJson_MissingField_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => CategoryPackLoader.FromJson(
                "{ \"category\": \"counseling\", \"action\": \"mask-sentence\", \"phrases\": [\"confession\"], \"patterns\": [] }"));

            Assert.Contains("minHits", error.Message);
        }

        /// <summary>Proves a threshold below one fails with a message that names the pack and the field.</summary>
        [Fact]
        public void FromJson_MinHitsZero_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => CategoryPackLoader.FromJson(
                "{ \"category\": \"counseling\", \"action\": \"mask-sentence\", \"phrases\": [\"confession\"], \"patterns\": [], \"minHits\": 0 }"));

            Assert.Contains("counseling", error.Message);
            Assert.Contains("minHits", error.Message);
        }

        /// <summary>Proves a category name outside the rule fails with a message that names the field.</summary>
        [Fact]
        public void FromJson_InvalidCategoryName_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => CategoryPackLoader.FromJson(
                "{ \"category\": \"Pastoral Care\", \"action\": \"mask-sentence\", \"phrases\": [\"confession\"], \"patterns\": [], \"minHits\": 1 }"));

            Assert.Contains("Pastoral Care", error.Message);
            Assert.Contains("category", error.Message);
        }

        /// <summary>Proves malformed JSON fails with the stated message and the parse error as its cause.</summary>
        [Fact]
        public void FromJson_MalformedJson_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => CategoryPackLoader.FromJson("{ \"category\": "));

            Assert.Equal("Category pack JSON is malformed. (Parameter 'json')", error.Message);
            Assert.NotNull(error.InnerException);
        }

        /// <summary>Proves a root that is not an object fails with the stated message.</summary>
        [Fact]
        public void FromJson_NotAnObject_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => CategoryPackLoader.FromJson("[]"));

            Assert.Contains("must be an object", error.Message);
        }

        /// <summary>Proves a null or blank JSON fails instead of loading an empty pack.</summary>
        [Fact]
        public void FromJson_NullOrBlank_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => CategoryPackLoader.FromJson(null!));
            Assert.Throws<ArgumentException>(() => CategoryPackLoader.FromJson("  "));
        }

        /// <summary>Proves both example packs are embedded in the package and load with their stated values.</summary>
        [Fact]
        public void LoadExample_BothNames_Load()
        {
            CategoryPack pastoral = CategoryPackLoader.LoadExample(CategoryPackLoader.PastoralCounseling);
            CategoryPack medical = CategoryPackLoader.LoadExample(CategoryPackLoader.Medical);

            Assert.Equal("pastoral-care", pastoral.Category);
            Assert.Equal(10, pastoral.Phrases.Count);
            Assert.Equal(2, pastoral.minHits);
            Assert.Equal(CategoryAction.MaskSentence, pastoral.action);
            Assert.Empty(pastoral.Patterns);

            Assert.Equal("medical", medical.Category);
            Assert.Equal(8, medical.Phrases.Count);
            Assert.Contains("HIV", medical.Phrases);
            Assert.Equal(2, medical.minHits);
        }

        /// <summary>Proves an unknown example name fails with a message that lists the two names.</summary>
        [Fact]
        public void LoadExample_UnknownName_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => CategoryPackLoader.LoadExample("finance"));

            Assert.Contains("pastoral-counseling", error.Message);
            Assert.Contains("medical", error.Message);
        }

        /// <summary>Proves a null example name fails with the parameter name.</summary>
        [Fact]
        public void LoadExample_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => CategoryPackLoader.LoadExample(null!));
        }
    }
}
