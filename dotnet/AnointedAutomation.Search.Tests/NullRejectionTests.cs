// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
// Unit tests for the arguments that the nullable-enabled API rejects up front.

using System;
using System.Collections.Generic;
using AnointedAutomation.Search.Analysis;
using AnointedAutomation.Search.Index;
using AnointedAutomation.Search.Query;
using AnointedAutomation.Search.Scoring;
using Xunit;

namespace AnointedAutomation.Search.Tests
{
    public class NullRejectionTests
    {
        private static TextAnalyzer Analyzer()
        {
            return new TextAnalyzer(new StandardTokenizer(StandardTokenizer.DefaultMaxTokenLength), new ITokenFilter[] { new LowerCaseFilter() });
        }

        private static TextFieldOptions Options()
        {
            return new TextFieldOptions { Boost = 1m, Positions = false, K1 = Bm25.DefaultK1, B = Bm25.DefaultB };
        }

        [Fact]
        public void TextAnalyzer_RejectsNullTokenizer()
        {
            Assert.Throws<ArgumentNullException>(() => new TextAnalyzer(NullArgument.Of<ITokenizer>(), new ITokenFilter[0]));
        }

        [Fact]
        public void TextAnalyzer_RejectsNullFilterList()
        {
            Assert.Throws<ArgumentNullException>(() => new TextAnalyzer(new StandardTokenizer(StandardTokenizer.DefaultMaxTokenLength), NullArgument.Of<IReadOnlyList<ITokenFilter>>()));
        }

        [Fact]
        public void SearchSchema_RejectsNullAnalyzer()
        {
            Assert.Throws<ArgumentNullException>(() => new SearchSchema<string>(NullArgument.Of<TextAnalyzer>()));
        }

        [Fact]
        public void SearchSchema_RejectsNullGetters()
        {
            SearchSchema<string> schema = new SearchSchema<string>(Analyzer());
            Assert.Throws<ArgumentNullException>(() => schema.AddText("t", NullArgument.Of<Func<string, string?>>(), Options()));
            Assert.Throws<ArgumentNullException>(() => schema.AddInteger("i", NullArgument.Of<Func<string, long?>>()));
            Assert.Throws<ArgumentNullException>(() => schema.AddDecimal("d", NullArgument.Of<Func<string, decimal?>>()));
            Assert.Throws<ArgumentNullException>(() => schema.AddKeyword("k", NullArgument.Of<Func<string, IEnumerable<string?>?>>()));
        }

        [Fact]
        public void SearchIndex_RejectsNullSchema()
        {
            Assert.Throws<ArgumentNullException>(() => new SearchIndex<string>(NullArgument.Of<SearchSchema<string>>()));
        }

        [Fact]
        public void SearchIndex_RebuildRejectsNullDocumentList()
        {
            SearchSchema<string> schema = new SearchSchema<string>(Analyzer());
            schema.AddText("t", s => s, Options());
            SearchIndex<string> index = new SearchIndex<string>(schema);
            Assert.Throws<ArgumentNullException>(() => index.Rebuild(NullArgument.Of<IReadOnlyList<string>>()));
        }

        [Fact]
        public void FastFieldFilter_RejectsNullKeywordList()
        {
            Assert.Throws<ArgumentException>(() => FastFieldFilter.AnyKeyword("k", NullArgument.Of<IReadOnlyList<string>>()));
            Assert.Throws<ArgumentException>(() => FastFieldFilter.NoKeyword("k", NullArgument.Of<IReadOnlyList<string>>()));
        }
    }
}
