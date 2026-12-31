// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Reconciliation
{
    /// <summary>
    /// Compares two record sets by configured key fields, currency and an absolute decimal amount tolerance. Records
    /// of the same bucket are paired only inside the tolerance, every record lands in exactly one outcome, and no
    /// record is ever assigned twice. The library is pure and synchronous: no I/O, no clock, no static state.
    /// </summary>
    public static class Reconciler
    {
        /// <summary>
        /// Reconciles the left and the right records under the given options. Both sides are bucketed by the key
        /// field values and the currency; inside a bucket, a left record pairs with every right record whose amount is
        /// within the inclusive tolerance, and those edges are merged into connected components. One left with one
        /// right is a <see cref="MatchedPair"/>, a larger component is an <see cref="AmbiguousSet"/> that assigns
        /// nothing, and records that reached nothing become a <see cref="ReconConflict"/> when both sides have such
        /// records in the bucket, or an unmatched id otherwise.
        /// </summary>
        /// <param name="left">The left records; their ids must be unique within this list.</param>
        /// <param name="right">The right records; their ids must be unique within this list.</param>
        /// <param name="options">The key fields and the inclusive amount tolerance.</param>
        /// <returns>The matched pairs, the unmatched ids, the conflicts, the ambiguous sets and the per-currency totals, each sorted.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="left"/>, <paramref name="right"/> or <paramref name="options"/> is null, or a list holds a null record.</exception>
        /// <exception cref="ArgumentException">A side repeats an id, or a record carries no value for one of the key fields.</exception>
        public static ReconciliationResult Reconcile(
            IReadOnlyList<ReconRecord> left,
            IReadOnlyList<ReconRecord> right,
            ReconciliationOptions options)
        {
            if (left == null)
            {
                throw new ArgumentNullException(nameof(left));
            }

            if (right == null)
            {
                throw new ArgumentNullException(nameof(right));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            Dictionary<BucketKey, List<ReconRecord>> leftBuckets = Bucket(left, options, nameof(left));
            Dictionary<BucketKey, List<ReconRecord>> rightBuckets = Bucket(right, options, nameof(right));

            ResultBuilder builder = new ResultBuilder();
            AccumulateTotals(left, right, builder);
            ProcessBuckets(leftBuckets, rightBuckets, options.Tolerance, builder);
            List<CurrencyTotals> totals = BuildTotals(builder);

            builder.matched.Sort(CompareMatched);
            builder.unmatchedLeft.Sort(StringComparer.Ordinal);
            builder.unmatchedRight.Sort(StringComparer.Ordinal);
            builder.conflicts.Sort(CompareConflicts);
            builder.ambiguous.Sort(CompareAmbiguous);

            return new ReconciliationResult(
                builder.matched.AsReadOnly(),
                builder.unmatchedLeft.AsReadOnly(),
                builder.unmatchedRight.AsReadOnly(),
                builder.conflicts.AsReadOnly(),
                builder.ambiguous.AsReadOnly(),
                totals.AsReadOnly());
        }

        /// <summary>
        /// Measures the distance between two amounts, whichever way round they are.
        /// </summary>
        /// <param name="first">The first amount.</param>
        /// <param name="second">The second amount.</param>
        /// <returns>The absolute difference.</returns>
        private static decimal AbsoluteDifference(decimal first, decimal second)
        {
            if (first >= second)
            {
                return first - second;
            }

            return second - first;
        }

        /// <summary>
        /// Adds every amount of both sides to the running total of its currency, so the totals of a currency hold
        /// both sides whatever the buckets decide.
        /// </summary>
        /// <param name="left">The left records.</param>
        /// <param name="right">The right records.</param>
        /// <param name="builder">The collector the totals are added to.</param>
        private static void AccumulateTotals(
            IReadOnlyList<ReconRecord> left,
            IReadOnlyList<ReconRecord> right,
            ResultBuilder builder)
        {
            foreach (ReconRecord record in left)
            {
                builder.TotalsFor(record.Currency).LeftTotal += record.Amount;
            }

            foreach (ReconRecord record in right)
            {
                builder.TotalsFor(record.Currency).RightTotal += record.Amount;
            }
        }

        /// <summary>
        /// Assigns every connected component of a bucket: a component of one left and one right record becomes a
        /// matched pair whose totals are added, every larger component becomes an ambiguous set that assigns nothing.
        /// </summary>
        /// <param name="components">The components of the bucket by root index.</param>
        /// <param name="lefts">The left records of the bucket, sorted by amount.</param>
        /// <param name="rights">The right records of the bucket, sorted by amount.</param>
        /// <param name="currency">The currency every record of the bucket shares.</param>
        /// <param name="builder">The collector the categorized records are added to.</param>
        private static void AssignComponents(
            Dictionary<int, Component> components,
            List<ReconRecord> lefts,
            List<ReconRecord> rights,
            string currency,
            ResultBuilder builder)
        {
            foreach (Component component in components.Values)
            {
                if (component.leftIndexes.Count == 1 && component.rightIndexes.Count == 1)
                {
                    ReconRecord leftRecord = lefts[component.leftIndexes[0]];
                    ReconRecord rightRecord = rights[component.rightIndexes[0]];
                    builder.matched.Add(new MatchedPair(leftRecord.Id, rightRecord.Id, rightRecord.Amount - leftRecord.Amount));
                    CurrencyAccumulator accumulator = builder.TotalsFor(currency);
                    accumulator.MatchedLeft += leftRecord.Amount;
                    accumulator.MatchedRight += rightRecord.Amount;
                }
                else
                {
                    builder.ambiguous.Add(new AmbiguousSet(
                        SortedIds(lefts, component.leftIndexes),
                        SortedIds(rights, component.rightIndexes)));
                }
            }
        }

        /// <summary>
        /// Groups the records of one side by their bucket, checking the side as it goes: a null record and a repeated
        /// id are programming errors, and a record without a value for a key field is refused by name.
        /// </summary>
        /// <param name="records">The records of one side.</param>
        /// <param name="options">The key fields that every record must carry.</param>
        /// <param name="parameterName">The public parameter name the records came from, used in the error message.</param>
        /// <returns>The records per bucket; every bucket holds at least one record.</returns>
        /// <exception cref="ArgumentNullException">A list holds a null record.</exception>
        /// <exception cref="ArgumentException">An id repeats on this side, or a record lacks a key field value.</exception>
        private static Dictionary<BucketKey, List<ReconRecord>> Bucket(
            IReadOnlyList<ReconRecord> records,
            ReconciliationOptions options,
            string parameterName)
        {
            Dictionary<BucketKey, List<ReconRecord>> buckets = new Dictionary<BucketKey, List<ReconRecord>>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ReconRecord record in records)
            {
                if (record == null)
                {
                    throw new ArgumentNullException(parameterName, "The record list holds a null entry.");
                }

                if (!ids.Add(record.Id))
                {
                    throw new ArgumentException(
                        "The id '" + record.Id + "' appears more than once on the " + parameterName
                            + " side; ids must be unique per side.",
                        parameterName);
                }

                BucketKey key = CreateKey(record, options, parameterName);
                List<ReconRecord>? bucket;
                if (!buckets.TryGetValue(key, out bucket))
                {
                    bucket = new List<ReconRecord>();
                    buckets.Add(key, bucket);
                }

                bucket.Add(record);
            }

            return buckets;
        }

        /// <summary>
        /// Turns the running totals of the currencies into one <see cref="CurrencyTotals"/> per currency, ordered
        /// by currency.
        /// </summary>
        /// <param name="builder">The collector holding the running totals.</param>
        /// <returns>The totals of every currency, sorted ordinally.</returns>
        private static List<CurrencyTotals> BuildTotals(ResultBuilder builder)
        {
            List<string> currencies = new List<string>(builder.totals.Keys);
            currencies.Sort(StringComparer.Ordinal);
            List<CurrencyTotals> totals = new List<CurrencyTotals>(currencies.Count);
            foreach (string currency in currencies)
            {
                CurrencyAccumulator accumulator = builder.totals[currency];
                totals.Add(new CurrencyTotals(
                    currency,
                    accumulator.LeftTotal,
                    accumulator.RightTotal,
                    accumulator.MatchedLeft,
                    accumulator.MatchedRight,
                    accumulator.LeftTotal - accumulator.MatchedLeft,
                    accumulator.RightTotal - accumulator.MatchedRight));
            }

            return totals;
        }

        /// <summary>
        /// Groups the touched records of both sides into connected components: every record joined to at least one
        /// within-tolerance edge lands in the component of its root.
        /// </summary>
        /// <param name="parent">The union-find parent of every index of the bucket.</param>
        /// <param name="touched">Set for every index that reached an edge.</param>
        /// <param name="lefts">The left records of the bucket, sorted by amount.</param>
        /// <param name="rights">The right records of the bucket, sorted by amount.</param>
        /// <returns>The components by root index; only touched records are in one.</returns>
        private static Dictionary<int, Component> CollectComponents(
            int[] parent,
            bool[] touched,
            List<ReconRecord> lefts,
            List<ReconRecord> rights)
        {
            Dictionary<int, Component> components = new Dictionary<int, Component>();
            for (int leftIndex = 0; leftIndex < lefts.Count; leftIndex++)
            {
                if (touched[leftIndex])
                {
                    Component component = ComponentOf(components, Find(parent, leftIndex));
                    component.leftIndexes.Add(leftIndex);
                }
            }

            for (int rightIndex = 0; rightIndex < rights.Count; rightIndex++)
            {
                int node = lefts.Count + rightIndex;
                if (touched[node])
                {
                    Component component = ComponentOf(components, Find(parent, node));
                    component.rightIndexes.Add(rightIndex);
                }
            }

            return components;
        }

        /// <summary>
        /// Reads the records of one side that reached no edge, in amount order.
        /// </summary>
        /// <param name="records">The records of one side, sorted by amount.</param>
        /// <param name="touched">Set for every index that reached an edge.</param>
        /// <param name="offset">The index the side starts at inside <paramref name="touched"/>.</param>
        /// <returns>The records of the side that reached nothing.</returns>
        private static List<ReconRecord> CollectIsolated(List<ReconRecord> records, bool[] touched, int offset)
        {
            List<ReconRecord> isolated = new List<ReconRecord>();
            for (int index = 0; index < records.Count; index++)
            {
                if (!touched[offset + index])
                {
                    isolated.Add(records[index]);
                }
            }

            return isolated;
        }

        /// <summary>
        /// Orders ambiguous sets by their left ids, then by their right ids.
        /// </summary>
        /// <param name="first">The first set to compare.</param>
        /// <param name="second">The second set to compare.</param>
        /// <returns>Less than zero, zero or greater than zero, like a comparer.</returns>
        private static int CompareAmbiguous(AmbiguousSet first, AmbiguousSet second)
        {
            return CompareIdPairs(first.LeftIds, first.RightIds, second.LeftIds, second.RightIds);
        }

        /// <summary>
        /// Orders records by amount ascending, then by id ordinally, so equal amounts still have one fixed order.
        /// </summary>
        /// <param name="first">The first record to compare.</param>
        /// <param name="second">The second record to compare.</param>
        /// <returns>Less than zero, zero or greater than zero, like a comparer.</returns>
        private static int CompareAmountThenId(ReconRecord first, ReconRecord second)
        {
            int byAmount = first.Amount.CompareTo(second.Amount);
            if (byAmount != 0)
            {
                return byAmount;
            }

            return StringComparer.Ordinal.Compare(first.Id, second.Id);
        }

        /// <summary>
        /// Orders conflicts by their left ids, then by their right ids.
        /// </summary>
        /// <param name="conflict1">The first conflict to compare.</param>
        /// <param name="conflict2">The second conflict to compare.</param>
        /// <returns>Less than zero, zero or greater than zero, like a comparer.</returns>
        private static int CompareConflicts(ReconConflict conflict1, ReconConflict conflict2)
        {
            return CompareIdPairs(conflict1.LeftIds, conflict1.RightIds, conflict2.LeftIds, conflict2.RightIds);
        }

        private static int CompareIdPairs(
            IReadOnlyList<string> firstLeft,
            IReadOnlyList<string> firstRight,
            IReadOnlyList<string> secondLeft,
            IReadOnlyList<string> secondRight)
        {
            int byLeft = CompareIds(firstLeft, secondLeft);
            if (byLeft != 0)
            {
                return byLeft;
            }

            return CompareIds(firstRight, secondRight);
        }

        /// <summary>
        /// Compares two id lists element by element, ordinally, and then by length, so the shorter one sorts first
        /// when it is a prefix of the other.
        /// </summary>
        /// <param name="first">The first id list.</param>
        /// <param name="second">The second id list.</param>
        /// <returns>Less than zero, zero or greater than zero, like a comparer.</returns>
        private static int CompareIds(IReadOnlyList<string> first, IReadOnlyList<string> second)
        {
            int shared = first.Count < second.Count ? first.Count : second.Count;
            for (int i = 0; i < shared; i++)
            {
                int compared = StringComparer.Ordinal.Compare(first[i], second[i]);
                if (compared != 0)
                {
                    return compared;
                }
            }

            return first.Count.CompareTo(second.Count);
        }

        /// <summary>
        /// Orders matched pairs by their left id, which is unique per side.
        /// </summary>
        /// <param name="first">The first pair to compare.</param>
        /// <param name="second">The second pair to compare.</param>
        /// <returns>Less than zero, zero or greater than zero, like a comparer.</returns>
        private static int CompareMatched(MatchedPair first, MatchedPair second)
        {
            return StringComparer.Ordinal.Compare(first.LeftId, second.LeftId);
        }

        /// <summary>
        /// Gets the component of a root, creating it on first use.
        /// </summary>
        /// <param name="components">The components of the bucket by root index.</param>
        /// <param name="root">The root index to look up.</param>
        /// <returns>The component of that root.</returns>
        private static Component ComponentOf(Dictionary<int, Component> components, int root)
        {
            Component? component;
            if (!components.TryGetValue(root, out component))
            {
                component = new Component();
                components.Add(root, component);
            }

            return component;
        }

        /// <summary>
        /// Reads the bucket key of one record: the value of every key field in options order, plus the currency.
        /// </summary>
        /// <param name="record">The record to key.</param>
        /// <param name="options">The key fields to read.</param>
        /// <param name="parameterName">The public parameter name the record came from, used in the error message.</param>
        /// <returns>The bucket key of the record.</returns>
        /// <exception cref="ArgumentException">The record carries no value for one of the key fields.</exception>
        private static BucketKey CreateKey(ReconRecord record, ReconciliationOptions options, string parameterName)
        {
            string[] values = new string[options.KeyFields.Count];
            for (int i = 0; i < options.KeyFields.Count; i++)
            {
                string field = options.KeyFields[i];
                string? value;
                if (!record.Keys.TryGetValue(field, out value))
                {
                    throw new ArgumentException(
                        "The record '" + record.Id + "' carries no value for the key field '" + field + "'.",
                        parameterName);
                }

                values[i] = value;
            }

            return new BucketKey(values, record.Currency);
        }

        /// <summary>
        /// Reads the root of an index, compressing the path so later finds stay cheap.
        /// </summary>
        /// <param name="parent">The union-find parent of every index of the bucket.</param>
        /// <param name="node">The index to resolve.</param>
        /// <returns>The root index the node belongs to.</returns>
        private static int Find(int[] parent, int node)
        {
            int root = node;
            while (parent[root] != root)
            {
                root = parent[root];
            }

            while (parent[node] != root)
            {
                int next = parent[node];
                parent[node] = root;
                node = next;
            }

            return root;
        }

        /// <summary>
        /// Finds the index of the first record whose amount is greater than or equal to a value, so the records in
        /// <c>[low, high]</c> are the slice that starts there.
        /// </summary>
        /// <param name="sorted">The records, sorted by amount ascending.</param>
        /// <param name="value">The lower bound to find.</param>
        /// <returns>The index of the first record at or above the value; the count when there is none.</returns>
        private static int LowerBound(List<ReconRecord> sorted, decimal value)
        {
            int low = 0;
            int high = sorted.Count;
            while (low < high)
            {
                int middle = low + ((high - low) / 2);
                if (sorted[middle].Amount < value)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            return low;
        }

        /// <summary>
        /// Categorizes one bucket: it sorts both sides by amount, finds the within-tolerance edges, unions them
        /// into connected components, assigns every component and reports the records that reached nothing.
        /// </summary>
        /// <param name="currency">The currency every record of the bucket shares.</param>
        /// <param name="lefts">The left records of the bucket; sorted in place.</param>
        /// <param name="rights">The right records of the bucket; sorted in place.</param>
        /// <param name="tolerance">The inclusive absolute amount tolerance.</param>
        /// <param name="builder">The collector the categorized records are added to.</param>
        private static void ProcessBucket(
            string currency,
            List<ReconRecord> lefts,
            List<ReconRecord> rights,
            decimal tolerance,
            ResultBuilder builder)
        {
            lefts.Sort(CompareAmountThenId);
            rights.Sort(CompareAmountThenId);

            int leftCount = lefts.Count;
            int rightCount = rights.Count;
            int[] parent = new int[leftCount + rightCount];
            bool[] touched = new bool[leftCount + rightCount];
            for (int i = 0; i < parent.Length; i++)
            {
                parent[i] = i;
            }

            UnionWithinTolerance(lefts, rights, tolerance, parent, touched);

            Dictionary<int, Component> components = CollectComponents(parent, touched, lefts, rights);
            AssignComponents(components, lefts, rights, currency, builder);

            List<ReconRecord> isolatedLefts = CollectIsolated(lefts, touched, 0);
            List<ReconRecord> isolatedRights = CollectIsolated(rights, touched, leftCount);

            if (isolatedLefts.Count > 0 && isolatedRights.Count > 0)
            {
                builder.conflicts.Add(new ReconConflict(
                    SortedIds(isolatedLefts),
                    SortedIds(isolatedRights),
                    SmallestAbsoluteDifference(isolatedLefts, isolatedRights)));
            }
            else
            {
                foreach (ReconRecord record in isolatedLefts)
                {
                    builder.unmatchedLeft.Add(record.Id);
                }

                foreach (ReconRecord record in isolatedRights)
                {
                    builder.unmatchedRight.Add(record.Id);
                }
            }
        }

        /// <summary>
        /// Categorizes every bucket that exists on either side: a left bucket meets its right bucket when the
        /// right side has one, and a right bucket without a left counterpart is processed against an empty side.
        /// </summary>
        /// <param name="leftBuckets">The left records by bucket.</param>
        /// <param name="rightBuckets">The right records by bucket.</param>
        /// <param name="tolerance">The inclusive absolute amount tolerance.</param>
        /// <param name="builder">The collector the categorized records are added to.</param>
        private static void ProcessBuckets(
            Dictionary<BucketKey, List<ReconRecord>> leftBuckets,
            Dictionary<BucketKey, List<ReconRecord>> rightBuckets,
            decimal tolerance,
            ResultBuilder builder)
        {
            List<ReconRecord> noRecords = new List<ReconRecord>();
            foreach (KeyValuePair<BucketKey, List<ReconRecord>> entry in leftBuckets)
            {
                List<ReconRecord>? bucketRight;
                if (!rightBuckets.TryGetValue(entry.Key, out bucketRight))
                {
                    bucketRight = noRecords;
                }

                ProcessBucket(entry.Value[0].Currency, entry.Value, bucketRight, tolerance, builder);
            }

            IEnumerable<List<ReconRecord>> rightOnly = rightBuckets
                .Where(pair => !leftBuckets.ContainsKey(pair.Key))
                .Select(pair => pair.Value);
            foreach (List<ReconRecord> bucket in rightOnly)
            {
                ProcessBucket(bucket[0].Currency, noRecords, bucket, tolerance, builder);
            }
        }

        /// <summary>
        /// Finds the smallest absolute difference between a left and a right amount of two amount-sorted lists, by
        /// walking both sides the way a merge walks them: the smallest difference is always across neighbours.
        /// </summary>
        /// <param name="lefts">The left records, sorted by amount ascending; not empty.</param>
        /// <param name="rights">The right records, sorted by amount ascending; not empty.</param>
        /// <returns>The smallest <c>|right - left|</c> over every pair of the two lists.</returns>
        private static decimal SmallestAbsoluteDifference(List<ReconRecord> lefts, List<ReconRecord> rights)
        {
            int leftIndex = 0;
            int rightIndex = 0;
            decimal smallest = AbsoluteDifference(lefts[0].Amount, rights[0].Amount);
            while (leftIndex < lefts.Count && rightIndex < rights.Count)
            {
                decimal difference = AbsoluteDifference(lefts[leftIndex].Amount, rights[rightIndex].Amount);
                if (difference < smallest)
                {
                    smallest = difference;
                }

                if (lefts[leftIndex].Amount < rights[rightIndex].Amount)
                {
                    leftIndex++;
                }
                else
                {
                    rightIndex++;
                }
            }

            return smallest;
        }

        /// <summary>
        /// Reads the ids of records and sorts them ordinally.
        /// </summary>
        /// <param name="records">The records to read ids from.</param>
        /// <returns>The ids, sorted ordinally.</returns>
        private static IReadOnlyList<string> SortedIds(List<ReconRecord> records)
        {
            List<string> ids = new List<string>(records.Count);
            for (int i = 0; i < records.Count; i++)
            {
                ids.Add(records[i].Id);
            }

            ids.Sort(StringComparer.Ordinal);
            return ids.AsReadOnly();
        }

        /// <summary>
        /// Reads the ids at the given indexes of one sorted side and sorts them ordinally.
        /// </summary>
        /// <param name="records">The sorted records of one side.</param>
        /// <param name="indexes">The indexes of the records whose ids are wanted.</param>
        /// <returns>The ids, sorted ordinally.</returns>
        private static IReadOnlyList<string> SortedIds(List<ReconRecord> records, List<int> indexes)
        {
            List<string> ids = new List<string>(indexes.Count);
            for (int i = 0; i < indexes.Count; i++)
            {
                ids.Add(records[indexes[i]].Id);
            }

            ids.Sort(StringComparer.Ordinal);
            return ids.AsReadOnly();
        }

        /// <summary>
        /// Joins two bucket-local indexes into one component.
        /// </summary>
        /// <param name="parent">The union-find parent of every index of the bucket.</param>
        /// <param name="first">The first index to join.</param>
        /// <param name="second">The second index to join.</param>
        private static void Union(int[] parent, int first, int second)
        {
            int firstRoot = Find(parent, first);
            int secondRoot = Find(parent, second);
            if (firstRoot != secondRoot)
            {
                parent[secondRoot] = firstRoot;
            }
        }

        /// <summary>
        /// Unions every pair of a left and a right record whose amounts are within the inclusive tolerance, found
        /// by binary search, and marks both records as touched so they are never reported as isolated.
        /// </summary>
        /// <param name="lefts">The left records of the bucket, sorted by amount.</param>
        /// <param name="rights">The right records of the bucket, sorted by amount.</param>
        /// <param name="tolerance">The inclusive absolute amount tolerance.</param>
        /// <param name="parent">The union-find parent of every index of the bucket.</param>
        /// <param name="touched">Set for every index that reached an edge.</param>
        private static void UnionWithinTolerance(
            List<ReconRecord> lefts,
            List<ReconRecord> rights,
            decimal tolerance,
            int[] parent,
            bool[] touched)
        {
            int leftCount = lefts.Count;
            int rightCount = rights.Count;
            for (int leftIndex = 0; leftIndex < leftCount; leftIndex++)
            {
                decimal low = lefts[leftIndex].Amount - tolerance;
                decimal high = lefts[leftIndex].Amount + tolerance;
                int start = LowerBound(rights, low);
                for (int rightIndex = start; rightIndex < rightCount && rights[rightIndex].Amount <= high; rightIndex++)
                {
                    Union(parent, leftIndex, leftCount + rightIndex);
                    touched[leftIndex] = true;
                    touched[leftCount + rightIndex] = true;
                }
            }
        }

        /// <summary>
        /// The bucket a record belongs to: its key field values in options order, plus its currency, all compared
        /// ordinally. Two records share a bucket only when every key value and the currency are equal.
        /// </summary>
        private readonly struct BucketKey : IEquatable<BucketKey>
        {
            /// <summary>The ISO 4217 currency code of the bucket.</summary>
            private readonly string currency;

            /// <summary>The key field values in options order.</summary>
            private readonly string[] values;

            /// <summary>
            /// Creates a bucket key.
            /// </summary>
            /// <param name="values">The key field values in options order.</param>
            /// <param name="currency">The ISO 4217 currency code.</param>
            internal BucketKey(string[] values, string currency)
            {
                this.values = values;
                this.currency = currency;
            }

            /// <summary>
            /// Tells whether another key names the same currency and the same key field values.
            /// </summary>
            /// <param name="other">The key to compare with.</param>
            /// <returns>True when every value and the currency are ordinally equal.</returns>
            public bool Equals(BucketKey other)
            {
                if (!string.Equals(currency, other.currency, StringComparison.Ordinal))
                {
                    return false;
                }

                if (values.Length != other.values.Length)
                {
                    return false;
                }

                for (int i = 0; i < values.Length; i++)
                {
                    if (!string.Equals(values[i], other.values[i], StringComparison.Ordinal))
                    {
                        return false;
                    }
                }

                return true;
            }

            /// <summary>
            /// Tells whether an object is a bucket key equal to this one.
            /// </summary>
            /// <param name="obj">The object to compare with.</param>
            /// <returns>True when the object is a <see cref="BucketKey"/> with the same values.</returns>
            public override bool Equals(object? obj)
            {
                if (obj is not BucketKey other)
                {
                    return false;
                }

                return Equals(other);
            }

            /// <summary>
            /// Hashes the currency and every key field value, ordinally, so equal keys land in the same bucket of a
            /// dictionary.
            /// </summary>
            /// <returns>The hash code of this key.</returns>
            public override int GetHashCode()
            {
                HashCode hash = new HashCode();
                hash.Add(currency, StringComparer.Ordinal);
                for (int i = 0; i < values.Length; i++)
                {
                    hash.Add(values[i], StringComparer.Ordinal);
                }

                return hash.ToHashCode();
            }
        }

        /// <summary>
        /// The record indexes of one connected component of a bucket: records joined by at least one within-tolerance
        /// edge.
        /// </summary>
        private sealed class Component
        {
            /// <summary>The left indexes of the component.</summary>
            internal readonly List<int> leftIndexes = new List<int>();

            /// <summary>The right indexes of the component.</summary>
            internal readonly List<int> rightIndexes = new List<int>();
        }

        /// <summary>
        /// The running sums of one currency while a reconciliation runs.
        /// </summary>
        private sealed class CurrencyAccumulator
        {
            /// <summary>The sum of every left amount in the currency.</summary>
            internal decimal LeftTotal;

            /// <summary>The sum of the left amounts that are in a matched pair.</summary>
            internal decimal MatchedLeft;

            /// <summary>The sum of the right amounts that are in a matched pair.</summary>
            internal decimal MatchedRight;

            /// <summary>The sum of every right amount in the currency.</summary>
            internal decimal RightTotal;
        }

        /// <summary>
        /// Collects the categorized records of every bucket while <see cref="Reconcile"/> runs.
        /// </summary>
        private sealed class ResultBuilder
        {
            /// <summary>The ambiguous sets: components with more than one possible pair.</summary>
            internal readonly List<AmbiguousSet> ambiguous = new List<AmbiguousSet>();

            /// <summary>The conflicts: one per bucket whose leftovers could pair with none.</summary>
            internal readonly List<ReconConflict> conflicts = new List<ReconConflict>();

            /// <summary>The matched pairs.</summary>
            internal readonly List<MatchedPair> matched = new List<MatchedPair>();

            /// <summary>The running totals per currency.</summary>
            internal readonly Dictionary<string, CurrencyAccumulator> totals =
                new Dictionary<string, CurrencyAccumulator>(StringComparer.Ordinal);

            /// <summary>The left ids that reached no right record.</summary>
            internal readonly List<string> unmatchedLeft = new List<string>();

            /// <summary>The right ids that reached no left record.</summary>
            internal readonly List<string> unmatchedRight = new List<string>();

            /// <summary>
            /// Gets the accumulator of a currency, creating it the first time the currency is seen.
            /// </summary>
            /// <param name="currency">The ISO 4217 currency code.</param>
            /// <returns>The accumulator of that currency.</returns>
            internal CurrencyAccumulator TotalsFor(string currency)
            {
                CurrencyAccumulator? accumulator;
                if (!totals.TryGetValue(currency, out accumulator))
                {
                    accumulator = new CurrencyAccumulator();
                    totals.Add(currency, accumulator);
                }

                return accumulator;
            }
        }
    }
}
