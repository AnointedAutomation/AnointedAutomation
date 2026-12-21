// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json;
using AnointedAutomation.Search.Fuzzy;
using AnointedAutomation.Search.Index;
using Xunit;

namespace AnointedAutomation.Search.Tests
{
    public sealed class SearchWireTests
    {
        [Fact]
        public void DistanceKeepsExactAndLowerBoundFlags()
        {
            Assert.Equal("""{"Value":2,"IsExact":true}""", JsonSerializer.Serialize(LevenshteinDistance.Exact(2)));
            Assert.Equal("""{"Value":7,"IsExact":false}""", JsonSerializer.Serialize(LevenshteinDistance.AtLeast(7)));
        }

        [Fact]
        public void FuzzyMatchKeepsTermBeforeDistance()
        {
            FuzzyMatch match = new FuzzyMatch("word", 3);
            Assert.Equal("""{"Term":"word","Distance":3}""", JsonSerializer.Serialize(match));
        }

        [Fact]
        public void PostingKeepsFrequencyBeforePositions()
        {
            Posting posting = new Posting(2, 3, new[] { 1, 2, 5 });
            Assert.Equal("""{"DocId":2,"TermFreq":3,"Positions":[1,2,5]}""", JsonSerializer.Serialize(posting));
        }
    }
}
