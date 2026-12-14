// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Redaction;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Redaction
{
    /// <summary>Tests the one overlap rule: the longer span, then the surer one, then the stricter one, then the id.</summary>
    public sealed class OverlapResolverTests
    {
        /// <summary>Proves a longer span wins a shared character even when it starts later, so the wider value is masked whole.</summary>
        [Fact]
        public void Resolve_LongerSpanWins()
        {
            Detection sentence = new Detection("pastoral-notes", RedactionCategory.PastoralNote, 0, 20, "01234567890123456789");
            Detection email = new Detection("email", RedactionCategory.Email, 5, 8, "abcd@e.f");

            IReadOnlyList<Detection> kept = OverlapResolver.Resolve(
                new Detection[] { email, sentence });

            Detection match = Assert.Single(kept);
            Assert.Equal("pastoral-notes", match.DetectorId);
        }

        /// <summary>Proves an equal span of equal category goes to the higher confidence, so a guess never beats a sure value.</summary>
        [Fact]
        public void Resolve_EqualLength_HigherConfidenceWins()
        {
            Detection guessed = new Detection("pii.name", RedactionCategory.PersonName, 0, 9, "Anna Hale", 0.50);
            Detection listed = new Detection("pii.name.gazetteer", RedactionCategory.PersonName, 0, 9, "Anna Hale", 0.95);

            IReadOnlyList<Detection> kept = OverlapResolver.Resolve(
                new Detection[] { guessed, listed });

            Detection match = Assert.Single(kept);
            Assert.Equal("pii.name.gazetteer", match.DetectorId);
        }

        /// <summary>Proves an equal span of equal confidence goes to the stricter category, so an identifier wins over an address.</summary>
        [Fact]
        public void Resolve_EqualConfidence_HigherStrictnessWins()
        {
            Detection address = new Detection("pii.address", RedactionCategory.StreetAddress, 0, 5, "12 Ch", 0.80);
            Detection number = new Detection("ssn", RedactionCategory.SocialSecurityNumber, 0, 5, "12345", 0.80);

            IReadOnlyList<Detection> kept = OverlapResolver.Resolve(
                new Detection[] { address, number });

            Detection match = Assert.Single(kept);
            Assert.Equal(RedactionCategory.SocialSecurityNumber, match.category);
        }

        /// <summary>Proves a full tie goes to the ordinal-smaller detector id, so the result never depends on detector order.</summary>
        [Fact]
        public void Resolve_AllEqual_OrdinalSmallerDetectorIdWins()
        {
            Detection second = new Detection("pii.beta", RedactionCategory.Custom, 0, 5, "abcde", 0.70);
            Detection first = new Detection("pii.alpha", RedactionCategory.Custom, 0, 5, "abcde", 0.70);

            IReadOnlyList<Detection> kept = OverlapResolver.Resolve(
                new Detection[] { second, first });

            Detection match = Assert.Single(kept);
            Assert.Equal("pii.alpha", match.DetectorId);
        }

        /// <summary>Proves two detections that share no character both stay, and the kept list follows the document order.</summary>
        [Fact]
        public void Resolve_NoOverlap_KeepsBothInDocumentOrder()
        {
            Detection later = new Detection("email", RedactionCategory.Email, 10, 5, "a@b.c");
            Detection earlier = new Detection("phone", RedactionCategory.Phone, 0, 5, "12345");

            IReadOnlyList<Detection> kept = OverlapResolver.Resolve(
                new Detection[] { later, earlier });

            Assert.Equal(2, kept.Count);
            Assert.Equal(0, kept[0].start);
            Assert.Equal(10, kept[1].start);
        }

        /// <summary>Proves an empty list gives an empty list and a null list is refused, so a caller cannot guess.</summary>
        [Fact]
        public void Resolve_EmptyAndNullInputs()
        {
            Assert.Empty(OverlapResolver.Resolve(new Detection[0]));
            Assert.Throws<System.ArgumentNullException>(() => OverlapResolver.Resolve(null!));
        }
    }
}
