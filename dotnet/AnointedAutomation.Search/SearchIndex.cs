// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy src/reader/mod.rs (IndexReader::reload swapping the searcher pool atomically) and
// src/collector/top_score_collector.rs (TopDocs with limit, offset and order by fast field), with Apache
// Lucene lucene/core/src/java/org/apache/lucene/search/SearcherManager.java (acquire a searcher, swap on
// refresh). Query execution follows Lucene's BooleanQuery (MUST, SHOULD, MUST_NOT, FILTER), TermQuery with
// BM25Similarity, DisjunctionMaxQuery across fields (tie breaker 0), PhraseQuery with slop
// (SloppyPhraseMatcher) and FuzzyQuery (FuzzyTermsEnum boost 1 - edits / shorter length, best expansion
// kept), and tantivy's equivalents in src/query/. Translated from Java and Rust to C#.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AnointedAutomation.Search.Analysis;
using AnointedAutomation.Search.Fuzzy;
using AnointedAutomation.Search.Index;
using AnointedAutomation.Search.Query;
using AnointedAutomation.Search.Scoring;

namespace AnointedAutomation.Search
{
    /// <summary>An in-memory full-text index over caller documents with an atomically swapped snapshot.</summary>
    /// <typeparam name="TDocument">The type of the indexed documents.</typeparam>
    public sealed class SearchIndex<TDocument>
    {
        private readonly FastFieldDefinition<TDocument>[] _fastFields;
        private readonly object _rebuildLock = new object();
        private readonly SearchSchema<TDocument> _schema;
        private readonly TextFieldDefinition<TDocument>[] _textFields;
        private IndexSnapshot<TDocument>? _current;

        /// <summary>Creates an index for a schema; call Rebuild before searching.</summary>
        /// <param name="schema">Field layout; copied, later changes to it are ignored.</param>
        public SearchIndex(SearchSchema<TDocument> schema)
        {
            if (schema == null)
            {
                throw new ArgumentNullException(nameof(schema));
            }
            if (schema.TextFields.Count == 0)
            {
                throw new ArgumentException("The schema needs at least one text field.", nameof(schema));
            }
            _schema = schema;
            _textFields = new List<TextFieldDefinition<TDocument>>(schema.TextFields).ToArray();
            _fastFields = new List<FastFieldDefinition<TDocument>>(schema.FastFields).ToArray();
        }

        /// <summary>True once a snapshot has been published.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool IsReady => Volatile.Read(ref _current) != null;

        /// <summary>The current snapshot; throws until the first <see cref="Rebuild"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IndexSnapshot<TDocument> Snapshot => Current();

        /// <summary>Indexes <paramref name="documents"/> into a new snapshot and publishes it atomically.
        /// Rebuilds are serialized; searches never block.</summary>
        /// <param name="documents">The documents to index, in document id order.</param>
        /// <returns>The snapshot that now serves searches.</returns>
        public IndexSnapshot<TDocument> Rebuild(IReadOnlyList<TDocument> documents)
        {
            if (documents == null)
            {
                throw new ArgumentNullException(nameof(documents));
            }
            lock (_rebuildLock)
            {
                IndexSnapshot<TDocument>? previous = Volatile.Read(ref _current);
                long generation = previous == null ? 1 : previous.Generation + 1;
                IndexSnapshot<TDocument> snapshot = IndexSnapshot<TDocument>.Build(_schema, _textFields, _fastFields, documents, generation);
                Interlocked.Exchange(ref _current, snapshot);
                return snapshot;
            }
        }

        /// <summary>Runs a request against the current snapshot.</summary>
        /// <param name="request">The clauses, filters, sorting and paging of the query.</param>
        /// <returns>The requested page of hits and the total number of matches.</returns>
        public SearchResult<TDocument> Search(SearchRequest<TDocument> request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            IndexSnapshot<TDocument> snapshot = Current();
            InvertedIndex index = snapshot.Index;
            int n = snapshot.Documents.Count;
            bool[]? allowed = SearchRequest<TDocument>.BuildAllowed(snapshot, request);

            List<Dictionary<int, decimal>> must = new List<Dictionary<int, decimal>>();
            List<Dictionary<int, decimal>> should = new List<Dictionary<int, decimal>>();
            HashSet<int> excluded = new HashSet<int>();
            foreach (QueryClause clause in request.Clauses)
            {
                if (clause == null)
                {
                    throw new ArgumentException("A clause is null.", nameof(request));
                }
                Dictionary<int, decimal> matched = ScoreClause(index, clause, FieldMask(clause.Fields));
                if (clause.Occur == Occur.Must) { must.Add(matched); }
                else if (clause.Occur == Occur.Should) { should.Add(matched); }
                else if (clause.Occur == Occur.MustNot) { excluded.UnionWith(matched.Keys); }
            }

            Dictionary<int, decimal> scores = CombineScores(must, should, n);
            return PageResults(snapshot, request, scores, allowed, excluded);
        }

        /// <summary>Scores the documents that match every required clause with the sum of their clause scores.</summary>
        /// <param name="must">The scores of each required clause.</param>
        /// <param name="scores">The map that receives the combined scores.</param>
        private static void AddRequiredScores(List<Dictionary<int, decimal>> must, Dictionary<int, decimal> scores)
        {
            Dictionary<int, decimal> smallest = must[0];
            foreach (Dictionary<int, decimal> m in must)
            {
                if (m.Count < smallest.Count) { smallest = m; }
            }
            foreach (int doc in smallest.Keys)
            {
                decimal sum = 0m;
                bool all = true;
                foreach (Dictionary<int, decimal> m in must)
                {
                    decimal s;
                    if (!m.TryGetValue(doc, out s)) { all = false; break; }
                    sum += s;
                }
                if (all) { scores[doc] = sum; }
            }
        }

        /// <summary>Every word must match; a word scores its best field (DisjunctionMaxQuery, tie breaker 0).</summary>
        /// <param name="index">The index being searched.</param>
        /// <param name="words">The words that must all match.</param>
        /// <param name="fields">Which text fields are searched, or <c>null</c> for all.</param>
        /// <param name="score">Scores one word in one field.</param>
        /// <returns>The score of each matching document; empty when there are no words.</returns>
        private static Dictionary<int, decimal> AllWords(InvertedIndex index, List<string> words, bool[]? fields, Func<int, string, Dictionary<int, decimal>> score)
        {
            Dictionary<int, decimal>? result = null;
            foreach (string word in words)
            {
                Dictionary<int, decimal> best = BestFieldScores(index, word, fields, score);
                if (result == null)
                {
                    result = best;
                    continue;
                }
                Dictionary<int, decimal> next = new Dictionary<int, decimal>();
                foreach (KeyValuePair<int, decimal> pair in result)
                {
                    decimal s;
                    if (best.TryGetValue(pair.Key, out s)) { next[pair.Key] = pair.Value + s; }
                }
                result = next;
            }
            if (result != null)
            {
                return result;
            }

            // No words means no term can match, so no document scores. An empty map is that answer, and every caller
            // reads it as "nothing matched".
            return new Dictionary<int, decimal>();
        }

        /// <summary>Scores one word in every searched field and keeps each document's highest score.</summary>
        /// <param name="index">The index being searched.</param>
        /// <param name="word">The word to score.</param>
        /// <param name="fields">Which text fields are searched, or <c>null</c> for all.</param>
        /// <param name="score">Scores one word in one field.</param>
        /// <returns>The best score of each matching document.</returns>
        private static Dictionary<int, decimal> BestFieldScores(InvertedIndex index, string word,
            bool[]? fields, Func<int, string, Dictionary<int, decimal>> score)
        {
            Dictionary<int, decimal> best = new Dictionary<int, decimal>();
            for (int f = 0; f < index.Fields.Count; f++)
            {
                if (fields != null && !fields[f]) { continue; }
                foreach (KeyValuePair<int, decimal> pair in score(f, word))
                {
                    decimal s;
                    if (!best.TryGetValue(pair.Key, out s) || pair.Value > s) { best[pair.Key] = pair.Value; }
                }
            }
            return best;
        }

        /// <summary>Builds the hit ordering from the sort fields of a request.</summary>
        /// <param name="snapshot">The snapshot being searched.</param>
        /// <param name="request">The request holding the sort fields.</param>
        /// <returns>The comparison of two scored documents.</returns>
        private static Comparison<KeyValuePair<int, decimal>> BuildOrder(IndexSnapshot<TDocument> snapshot, SearchRequest<TDocument> request)
        {
            List<KeyValuePair<FastFieldColumn, bool>> sort = new List<KeyValuePair<FastFieldColumn, bool>>();
            foreach (SortField f in request.Sort)
            {
                if (f == null)
                {
                    throw new ArgumentException("A sort field is null.", nameof(request));
                }
                FastFieldColumn column = snapshot.Column(f.Field);
                if (column.Kind != FastFieldKind.Integer && column.Kind != FastFieldKind.Decimal)
                {
                    throw new ArgumentException("Sort field '" + f.Field + "' must be numeric.", nameof(request));
                }
                sort.Add(new KeyValuePair<FastFieldColumn, bool>(column, f.Descending));
            }
            return (a, b) => CompareHits(sort, a, b);
        }

        /// <summary>Combines required and optional clause scores; with no scoring clause every document scores 0.</summary>
        /// <param name="must">The scores of each required clause.</param>
        /// <param name="should">The scores of each optional clause.</param>
        /// <param name="n">The number of documents.</param>
        /// <returns>The score of each matching document.</returns>
        private static Dictionary<int, decimal> CombineScores(List<Dictionary<int, decimal>> must,
            List<Dictionary<int, decimal>> should, int n)
        {
            // BooleanQuery: every MUST matches; SHOULD scores where it matches and, with no MUST, one is
            // required; MUST_NOT and FILTER exclude. No scoring clause at all matches every document (score 0).
            Dictionary<int, decimal> scores = new Dictionary<int, decimal>();
            if (must.Count > 0)
            {
                AddRequiredScores(must, scores);
            }
            else if (should.Count == 0)
            {
                for (int doc = 0; doc < n; doc++)
                {
                    scores[doc] = 0m;
                }
            }

            foreach (Dictionary<int, decimal> optional in should)
            {
                foreach (KeyValuePair<int, decimal> pair in optional)
                {
                    if (scores.TryGetValue(pair.Key, out decimal prior) || must.Count == 0)
                    {
                        scores[pair.Key] = prior + pair.Value;
                    }
                }
            }

            return scores;
        }

        /// <summary>Orders two hits by the sort fields, then by descending score, then by document id.</summary>
        /// <param name="sort">The sort columns, each paired with whether it is descending.</param>
        /// <param name="a">The first document id and score.</param>
        /// <param name="b">The second document id and score.</param>
        /// <returns>A negative number when <paramref name="a"/> ranks first and a positive number when <paramref name="b"/> does.</returns>
        private static int CompareHits(List<KeyValuePair<FastFieldColumn, bool>> sort,
            KeyValuePair<int, decimal> a, KeyValuePair<int, decimal> b)
        {
            foreach (KeyValuePair<FastFieldColumn, bool> pair in sort)
            {
                FastFieldColumn column = pair.Key;
                bool ha = column.HasValue(a.Key);
                bool hb = column.HasValue(b.Key);
                if (ha != hb)
                {
                    // A document without a value sorts after one with a value.
                    return ha ? -1 : 1;
                }
                if (!ha)
                {
                    continue;
                }
                int c = column.Numeric(a.Key).CompareTo(column.Numeric(b.Key));
                if (c != 0)
                {
                    return pair.Value ? -c : c;
                }
            }
            int byScore = b.Value.CompareTo(a.Value);
            return byScore != 0 ? byScore : a.Key.CompareTo(b.Key);
        }

        /// <summary>Gets the snapshot that serves searches.</summary>
        /// <returns>The current snapshot; throws when Rebuild has not been called.</returns>
        private IndexSnapshot<TDocument> Current()
        {
            IndexSnapshot<TDocument>? snapshot = Volatile.Read(ref _current);
            if (snapshot == null)
            {
                throw new InvalidOperationException("The index has no snapshot yet; call Rebuild first.");
            }
            return snapshot;
        }

        /// <summary>Turns the field names of a clause into a flag per text field.</summary>
        /// <param name="fields">The field names, or <c>null</c>.</param>
        /// <returns>The flags, or <c>null</c> when all fields are searched.</returns>
        private bool[]? FieldMask(IReadOnlyList<string>? fields)
        {
            if (fields == null)
            {
                return null;
            }
            bool[] mask = new bool[_textFields.Length];
            foreach (string name in fields)
            {
                mask[_schema.TextFieldIndex(name)] = true;
            }
            return mask;
        }

        /// <summary>FuzzyQuery: every dictionary term within the edit budget, boosted 1 - edits / shorter length;
        /// a document keeps its best expansion.</summary>
        /// <param name="index">The index being searched.</param>
        /// <param name="field">The text field index.</param>
        /// <param name="word">The word to match approximately.</param>
        /// <param name="clause">The fuzzy settings.</param>
        /// <returns>The best fuzzy score of each matching document.</returns>
        private static Dictionary<int, decimal> FuzzyScores(InvertedIndex index, int field, string word, FuzzyClause clause)
        {
            Dictionary<int, decimal> best = new Dictionary<int, decimal>();
            foreach (FuzzyMatch m in FuzzyTermEnumerator.Enumerate(index.Terms(field), word, clause.MaxEdits, clause.Transpositions, clause.PrefixLength))
            {
                int shorter = Math.Min(word.Length, m.Term.Length);
                decimal boost = shorter == 0 ? 0m : 1m - (decimal)m.Distance / shorter;
                if (boost <= 0m)
                {
                    continue;
                }
                foreach (KeyValuePair<int, decimal> pair in TermScores(index, field, m.Term, boost))
                {
                    decimal s;
                    if (!best.TryGetValue(pair.Key, out s) || pair.Value > s) { best[pair.Key] = pair.Value; }
                }
            }
            return best;
        }

        /// <summary>Filters the scored documents, keeps the best ones and cuts out the requested page.</summary>
        /// <param name="snapshot">The snapshot being searched.</param>
        /// <param name="request">The request holding the sorting and paging.</param>
        /// <param name="scores">The score of each matching document.</param>
        /// <param name="allowed">Which documents pass the filters, or <c>null</c> for all.</param>
        /// <param name="excluded">The documents removed by prohibited clauses.</param>
        /// <returns>The hits of the requested page and the total match count.</returns>
        private static SearchResult<TDocument> PageResults(IndexSnapshot<TDocument> snapshot, SearchRequest<TDocument> request,
            Dictionary<int, decimal> scores, bool[]? allowed, HashSet<int> excluded)
        {
            Comparison<KeyValuePair<int, decimal>> order = BuildOrder(snapshot, request);
            TopK<KeyValuePair<int, decimal>> top = new TopK<KeyValuePair<int, decimal>>(request.Limit + request.Offset, order);
            int total = 0;
            foreach (KeyValuePair<int, decimal> pair in scores)
            {
                if ((allowed != null && !allowed[pair.Key]) || excluded.Contains(pair.Key))
                {
                    continue;
                }
                total++;
                top.Add(pair);
            }
            List<KeyValuePair<int, decimal>> sorted = top.ToSortedList();
            List<SearchHit<TDocument>> page = new List<SearchHit<TDocument>>();
            for (int i = request.Offset; i < sorted.Count; i++)
            {
                page.Add(new SearchHit<TDocument> { Document = snapshot.Documents[sorted[i].Key], DocId = sorted[i].Key, Score = sorted[i].Value });
            }
            return new SearchResult<TDocument> { Hits = page, TotalHits = total };
        }

        /// <summary>Scores a phrase in one field of one document.</summary>
        /// <param name="index">The index being searched.</param>
        /// <param name="f">The text field index.</param>
        /// <param name="docId">The document id.</param>
        /// <param name="words">The words of the phrase, in order.</param>
        /// <param name="slop">The number of other positions allowed between neighboring words.</param>
        /// <returns>The sum of the term scores, or <c>null</c> when the phrase does not occur.</returns>
        private static decimal? PhraseScore(InvertedIndex index, int f, int docId, List<string> words, int slop)
        {
            List<int[]> lists = new List<int[]>(words.Count);
            decimal sum = 0m;
            foreach (string w in words)
            {
                Posting? hit = index.PostingFor(f, w, docId);
                if (!hit.HasValue) { return null; }
                lists.Add(hit.Value.Positions);
                sum += index.Fields[f].Boost * index.Idf(index.DocFrequency(f, w)) * index.TfWeight(f, docId, hit.Value.TermFreq);
            }
            return PositionIntersection.PhraseMatches(lists, slop) ? sum : null;
        }

        /// <summary>PhraseQuery: the words in order within <paramref name="slop"/> in one positions field; the
        /// score is the sum of the words' BM25 in that field, best field kept.</summary>
        /// <param name="index">The index being searched.</param>
        /// <param name="words">The words of the phrase, in order.</param>
        /// <param name="slop">The number of other positions allowed between neighboring words.</param>
        /// <param name="fields">Which text fields are searched, or <c>null</c> for all.</param>
        /// <returns>The best phrase score of each document that contains the phrase.</returns>
        private static Dictionary<int, decimal> PhraseScores(InvertedIndex index, List<string> words, int slop, bool[]? fields)
        {
            Dictionary<int, decimal> result = new Dictionary<int, decimal>();
            if (words.Count == 0)
            {
                return result;
            }
            for (int f = 0; f < index.Fields.Count; f++)
            {
                if (!index.Fields[f].Positions || (fields != null && !fields[f])) { continue; }
                Posting[] first = index.Postings(f, words[0]);
                foreach (int docId in first.Select(posting => posting.DocId))
                {
                    decimal? sum = PhraseScore(index, f, docId, words, slop);
                    if (sum.HasValue && (!result.TryGetValue(docId, out decimal previous) || sum.Value > previous))
                    {
                        result[docId] = sum.Value;
                    }
                }
            }
            return result;
        }

        /// <summary>Documents matching one clause, with its score.</summary>
        /// <param name="index">The index being searched.</param>
        /// <param name="clause">The term, fuzzy or phrase clause.</param>
        /// <param name="fields">Which text fields are searched, or <c>null</c> for all.</param>
        /// <returns>The score of each document the clause matches.</returns>
        private Dictionary<int, decimal> ScoreClause(InvertedIndex index, QueryClause clause, bool[]? fields)
        {
            TermClause? term = clause as TermClause;
            if (term != null)
            {
                return AllWords(index, Words(term.Text), fields, (f, w) => TermScores(index, f, w, 1m));
            }
            FuzzyClause? fuzzy = clause as FuzzyClause;
            if (fuzzy != null)
            {
                return AllWords(index, Words(fuzzy.Term), fields, (f, w) => FuzzyScores(index, f, w, fuzzy));
            }
            PhraseClause? phrase = clause as PhraseClause;
            if (phrase != null)
            {
                return PhraseScores(index, Words(phrase.Text), phrase.Slop, fields);
            }
            throw new ArgumentException("Unsupported clause type " + clause.GetType().Name + ".", nameof(clause));
        }

        /// <summary>BM25 of one term in one field (TermQuery), times the field boost and <paramref name="boost"/>.</summary>
        /// <param name="index">The index being searched.</param>
        /// <param name="field">The text field index.</param>
        /// <param name="term">The exact term.</param>
        /// <param name="boost">The multiplier applied to the scores.</param>
        /// <returns>The score of each document containing the term.</returns>
        private static Dictionary<int, decimal> TermScores(InvertedIndex index, int field, string term, decimal boost)
        {
            Dictionary<int, decimal> scores = new Dictionary<int, decimal>();
            Posting[] postings = index.Postings(field, term);
            if (postings.Length == 0)
            {
                return scores;
            }
            decimal weight = boost * index.Fields[field].Boost * index.Idf(postings.Length);
            foreach (Posting p in postings)
            {
                scores[p.DocId] = weight * index.TfWeight(field, p.DocId, p.TermFreq);
            }
            return scores;
        }

        /// <summary>Analyzes query text into the words on its main token path.</summary>
        /// <param name="text">The query text.</param>
        /// <returns>The words of the text.</returns>
        private List<string> Words(string text) => TokenGraph.MainPath(_schema.Analyzer.Analyze(text));
    }
}
