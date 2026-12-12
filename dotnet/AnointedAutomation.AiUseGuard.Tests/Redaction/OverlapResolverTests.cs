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
            RedactionMatch sentence = new RedactionMatch("pastoral-notes", RedactionCategory.PastoralNote, 0, 20, "01234567890123456789");
            RedactionMatch email = new RedactionMatch("email", RedactionCategory.Email, 5, 8, "abcd@e.f");

            IReadOnlyList<RedactionMatch> kept = OverlapResolver.Resolve(
                new RedactionMatch[] { email, sentence });

            RedactionMatch match = Assert.Single(kept);
            Assert.Equal("pastoral-notes", match.DetectorId);
        }

        /// <summary>Proves an equal span of equal category goes to the higher confidence, so a guess never beats a sure value.</summary>
        [Fact]
        public void Resolve_EqualLength_HigherConfidenceWins()
        {
            RedactionMatch guessed = new RedactionMatch("pii.name", RedactionCategory.PersonName, 0, 9, "Anna Hale", 0.50);
            RedactionMatch listed = new RedactionMatch("pii.name.gazetteer", RedactionCategory.PersonName, 0, 9, "Anna Hale", 0.95);

            IReadOnlyList<RedactionMatch> kept = OverlapResolver.Resolve(
                new RedactionMatch[] { guessed, listed });

            RedactionMatch match = Assert.Single(kept);
            Assert.Equal("pii.name.gazetteer", match.DetectorId);
        }

        /// <summary>Proves an equal span of equal confidence goes to the stricter category, so an identifier wins over an address.</summary>
        [Fact]
        public void Resolve_EqualConfidence_HigherStrictnessWins()
        {
            RedactionMatch address = new RedactionMatch("pii.address", RedactionCategory.StreetAddress, 0, 5, "12 Ch", 0.80);
            RedactionMatch number = new RedactionMatch("ssn", RedactionCategory.SocialSecurityNumber, 0, 5, "12345", 0.80);

            IReadOnlyList<RedactionMatch> kept = OverlapResolver.Resolve(
                new RedactionMatch[] { address, number });

            RedactionMatch match = Assert.Single(kept);
            Assert.Equal(RedactionCategory.SocialSecurityNumber, match.category);
        }

        /// <summary>Proves a full tie goes to the ordinal-smaller detector id, so the result never depends on detector order.</summary>
        [Fact]
        public void Resolve_AllEqual_OrdinalSmallerDetectorIdWins()
        {
            RedactionMatch second = new RedactionMatch("pii.beta", RedactionCategory.Custom, 0, 5, "abcde", 0.70);
            RedactionMatch first = new RedactionMatch("pii.alpha", RedactionCategory.Custom, 0, 5, "abcde", 0.70);

            IReadOnlyList<RedactionMatch> kept = OverlapResolver.Resolve(
                new RedactionMatch[] { second, first });

            RedactionMatch match = Assert.Single(kept);
            Assert.Equal("pii.alpha", match.DetectorId);
        }

        /// <summary>Proves two detections that share no character both stay, and the kept list follows the document order.</summary>
        [Fact]
        public void Resolve_NoOverlap_KeepsBothInDocumentOrder()
        {
            RedactionMatch later = new RedactionMatch("email", RedactionCategory.Email, 10, 5, "a@b.c");
            RedactionMatch earlier = new RedactionMatch("phone", RedactionCategory.Phone, 0, 5, "12345");

            IReadOnlyList<RedactionMatch> kept = OverlapResolver.Resolve(
                new RedactionMatch[] { later, earlier });

            Assert.Equal(2, kept.Count);
            Assert.Equal(0, kept[0].start);
            Assert.Equal(10, kept[1].start);
        }

        /// <summary>Proves an empty list gives an empty list and a null list is refused, so a caller cannot guess.</summary>
        [Fact]
        public void Resolve_EmptyAndNullInputs()
        {
            Assert.Empty(OverlapResolver.Resolve(new RedactionMatch[0]));
            Assert.Throws<System.ArgumentNullException>(() => OverlapResolver.Resolve(null!));
        }
    }
}
