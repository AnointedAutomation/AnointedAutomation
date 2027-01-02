// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// The in-memory index: atomic snapshot swap, BooleanQuery clauses (term, phrase, fuzzy; must, should, must not),
// per field BM25, fast field filters and sorts.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AnointedAutomation.Search.Analysis;
using AnointedAutomation.Search.Index;
using AnointedAutomation.Search.Query;
using AnointedAutomation.Search.Scoring;
using Xunit;

namespace AnointedAutomation.Search.Tests
{
    public class IndexTests
    {
        private const string Animals = "animals";
        private const string BrownBread = "Brown Bread";
        private const string LazyDogs = "Lazy Dogs";
        private const string PriceKey = "price";
        private const string QuickBrownFox = "The Quick Brown Fox";
        private const string QuickRecipes = "Quick Recipes";
        private const string TitleKey = "title";

        private static readonly Book[] Books =
        {
            new Book { Title = QuickBrownFox, Body = "A fox jumps over the lazy dog.", Price = 10m, Shelf = Animals },
            new Book { Title = LazyDogs, Body = "Dogs sleeping all day.", Price = 5m, Shelf = Animals },
            new Book { Title = BrownBread, Body = "Baking with brown flour.", Price = 7m, Shelf = "food" },
            new Book { Title = QuickRecipes, Body = "Fast food for busy days.", Price = null, Shelf = "food" },
        };

        [Fact]
        public void Boolean_ShouldMustNotAndFieldRestriction()
        {
            SearchIndex<Book> index = Index(Books);
            Assert.Equal(new[] { BrownBread, QuickRecipes, QuickBrownFox },
                Titles(Find(index, new TermClause("bread", Occur.Should, null), new TermClause("quick", Occur.Should, null))).OrderBy(t => t).ToArray());
            Assert.Equal(new[] { QuickRecipes },
                Titles(Find(index, new TermClause("quick", Occur.Must, null), new TermClause("fox", Occur.MustNot, null))));
            Assert.Equal(new[] { QuickBrownFox }, Titles(Find(index, new TermClause("fox", Occur.Must, new[] { "body" }))));
            Assert.Empty(Find(index, new TermClause("baking", Occur.Must, new[] { TitleKey })).Hits);
        }

        [Fact]
        public void FiltersAndSort_PriceAndShelf()
        {
            SearchIndex<Book> index = Index(Books);
            SearchRequest<Book> request = new SearchRequest<Book>(10, 0);
            request.Filters.Add(FastFieldFilter.AnyKeyword("shelf", new[] { Animals, "food" }));
            request.Filters.Add(FastFieldFilter.Range(PriceKey, null, 8m));
            request.Sort.Add(new SortField(PriceKey, false));
            Assert.Equal(new[] { LazyDogs, BrownBread }, Titles(index.Search(request)));

            SearchRequest<Book> all = new SearchRequest<Book>(2, 1);
            all.Sort.Add(new SortField(PriceKey, true));
            SearchResult<Book> page = index.Search(all);
            Assert.Equal(4, page.TotalHits);
            Assert.Equal(new[] { BrownBread, LazyDogs }, Titles(page));
        }

        [Fact]
        public void Fuzzy_MatchesWithinEditsAndPrefix()
        {
            SearchIndex<Book> index = Index(Books);
            Assert.Equal(new[] { BrownBread, QuickBrownFox }, Titles(Find(index, new FuzzyClause("brwn", 1, true, 1, Occur.Must, null))));
            Assert.Empty(Find(index, new FuzzyClause("crown", 1, true, 1, Occur.Must, null)).Hits);
        }

        [Fact]
        public void Phrase_RequiresOrderWithinSlop()
        {
            SearchIndex<Book> index = Index(Books);
            Assert.Equal(new[] { QuickBrownFox }, Titles(Find(index, new PhraseClause("quick brown", 0, Occur.Must, null))));
            Assert.Empty(Find(index, new PhraseClause("brown quick", 0, Occur.Must, null)).Hits);
            Assert.Equal(new[] { QuickBrownFox }, Titles(Find(index, new PhraseClause("quick fox", 1, Occur.Must, null))));
        }

        [Fact]
        public async Task Rebuild_WhileSearching_NeverFails()
        {
            SearchIndex<Book> index = Index(Books);
            Task searches = Task.Run(() =>
            {
                for (int i = 0; i < 300; i++)
                {
                    Assert.NotEmpty(Find(index, new TermClause("brown", Occur.Must, null)).Hits);
                }
            });
            for (int i = 0; i < 20; i++)
            {
                index.Rebuild(Books);
            }
            await searches;
            Assert.Equal(21, index.Snapshot.Generation);
        }

        [Fact]
        public void Schema_RejectsDuplicateFields()
        {
            SearchSchema<Book> schema = new SearchSchema<Book>(Analyzer());
            schema.AddText(TitleKey, b => b.Title, Field(1m));
            Assert.Throws<ArgumentException>(() => schema.AddDecimal(TitleKey, b => b.Price));
            Assert.Throws<ArgumentOutOfRangeException>(() => schema.AddText("x", b => b.Body, new TextFieldOptions { Boost = 0m, Positions = false, K1 = 1.2m, B = 0.75m }));
        }

        [Fact]
        public void Search_BeforeRebuild_Throws()
        {
            SearchSchema<Book> schema = new SearchSchema<Book>(Analyzer());
            schema.AddText(TitleKey, b => b.Title, Field(1m));
            Assert.Throws<InvalidOperationException>(() => new SearchIndex<Book>(schema).Search(new SearchRequest<Book>(1, 0)));
        }

        [Fact]
        public void Term_EveryWordMustMatch_TitleBoostWins()
        {
            SearchIndex<Book> index = Index(Books);
            Assert.Equal(new[] { LazyDogs, QuickBrownFox }, Titles(Find(index, new TermClause("lazy dog", Occur.Must, null))));
            Assert.Equal(new[] { BrownBread, QuickBrownFox }, Titles(Find(index, new TermClause("brown", Occur.Must, null))));
        }

        [Fact]
        public void Validate_RejectsInvalidBoostK1AndB()
        {
            ArgumentOutOfRangeException boost = Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SearchSchema<Book>(Analyzer()).AddTextList("x", doc => new[] { doc.Body }, new TextFieldOptions { Boost = 0m, Positions = true, K1 = 1.2m, B = 0.75m }));
            Assert.Equal("Boost", boost.ParamName);
            Assert.Equal("Field x: Boost must be positive. (Parameter 'Boost')", boost.Message);

            ArgumentOutOfRangeException k1 = Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SearchSchema<Book>(Analyzer()).AddTextList("x", doc => new[] { doc.Body }, new TextFieldOptions { Boost = 1m, Positions = true, K1 = 0m, B = 0.75m }));
            Assert.Equal("K1", k1.ParamName);
            Assert.Equal("Field x: K1 must be positive. (Parameter 'K1')", k1.Message);

            ArgumentOutOfRangeException b = Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SearchSchema<Book>(Analyzer()).AddTextList("x", doc => new[] { doc.Body }, new TextFieldOptions { Boost = 1m, Positions = true, K1 = 1.2m, B = -0.1m }));
            Assert.Equal("B", b.ParamName);
            Assert.Equal("Field x: B must be between 0 and 1. (Parameter 'B')", b.Message);
        }

        private static TextAnalyzer Analyzer() =>
            new TextAnalyzer(new StandardTokenizer(StandardTokenizer.DefaultMaxTokenLength),
                new ITokenFilter[] { new LowerCaseFilter(), new EnglishMinimalStemFilter() });

        private static TextFieldOptions Field(decimal boost) =>
            new TextFieldOptions { Boost = boost, Positions = true, K1 = Bm25.DefaultK1, B = Bm25.DefaultB };

        private static SearchResult<Book> Find(SearchIndex<Book> index, params QueryClause[] clauses)
        {
            SearchRequest<Book> request = new SearchRequest<Book>(10, 0);
            request.Clauses.AddRange(clauses);
            return index.Search(request);
        }

        private static SearchIndex<Book> Index(params Book[] books)
        {
            SearchSchema<Book> schema = new SearchSchema<Book>(Analyzer());
            schema.AddText(TitleKey, b => b.Title, Field(2m));
            schema.AddText("body", b => b.Body, Field(1m));
            schema.AddDecimal(PriceKey, b => b.Price);
            schema.AddKeyword("shelf", b => b.Shelf == null ? null : new[] { b.Shelf });
            SearchIndex<Book> index = new SearchIndex<Book>(schema);
            index.Rebuild(books);
            return index;
        }

        private static string[] Titles(SearchResult<Book> r) => r.Hits.Select(h => h.Document.Title).ToArray();

        public sealed class Book
        {
            public required string Body { get; init; }
            public decimal? Price { get; init; }
            public string? Shelf { get; init; }
            public required string Title { get; init; }
        }
    }
}
