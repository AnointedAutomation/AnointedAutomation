// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Reconciliation;
using Xunit;

namespace AnointedAutomation.Reconciliation.Tests
{
    /// <summary>
    /// Proves the matcher pairs only inside the tolerance and the bucket keys, puts every record in exactly one
    /// outcome, keeps the totals balanced per currency and gives the same answer for a shuffled input.
    /// </summary>
    public sealed class ReconcilerTests
    {

        /// <summary>
        /// A difference of exactly the tolerance is inside it: the boundary is inclusive and the pair matches.
        /// </summary>
        [Fact]
        public void Reconcile_AtToleranceBoundary_Matched()
        {
            ReconciliationResult result = Reconciler.Reconcile(
                new ReconRecord[] { Record("L1", "INV-1", "USD", 30.00m) },
                new ReconRecord[] { Record("R1", "INV-1", "USD", 30.01m) },
                Options(0.01m));

            Assert.Single(result.Matched);
            Assert.Equal("L1", result.Matched[0].LeftId);
            Assert.Equal("R1", result.Matched[0].RightId);
            Assert.Equal(0.01m, result.Matched[0].Difference);
            Assert.Empty(result.UnmatchedLeft);
            Assert.Empty(result.UnmatchedRight);
        }

        /// <summary>
        /// Records that share a key but not the currency never share a bucket, so each side comes back unmatched
        /// even though the amounts are equal.
        /// </summary>
        [Fact]
        public void Reconcile_DifferentCurrency_Unmatched()
        {
            ReconciliationResult result = Reconciler.Reconcile(
                new ReconRecord[] { Record("L1", "INV-1", "USD", 100.00m) },
                new ReconRecord[] { Record("R1", "INV-1", "EUR", 100.00m) },
                Options(0.01m));

            Assert.Empty(result.Matched);
            Assert.Empty(result.Conflicts);
            Assert.Empty(result.Ambiguous);
            Assert.Equal(new[] { "L1" }, result.UnmatchedLeft);
            Assert.Equal(new[] { "R1" }, result.UnmatchedRight);
            Assert.Equal(2, result.Totals.Count);
            Assert.Equal("EUR", result.Totals[0].Currency);
            Assert.Equal("USD", result.Totals[1].Currency);
        }

        /// <summary>
        /// A repeated id on one side is a programming error, so it throws instead of quietly overwriting a record.
        /// </summary>
        [Fact]
        public void Reconcile_DuplicateIdsOneSide_Throws()
        {
            ReconRecord[] left = new ReconRecord[]
            {
                Record("L1", "INV-1", "USD", 10.00m),
                Record("L1", "INV-2", "USD", 20.00m),
            };

            Assert.Throws<ArgumentException>(
                () => Reconciler.Reconcile(left, new ReconRecord[] { Record("R1", "INV-1", "USD", 10.00m) }, Options(0.01m)));
        }

        /// <summary>
        /// The twenty-record fixture puts every record in exactly one outcome: three matched pairs, one ambiguous
        /// set, one conflict, four unmatched left ids and three unmatched right ids, with no id counted twice.
        /// </summary>
        [Fact]
        public void Reconcile_EveryRecordInExactlyOneCategory()
        {
            ReconciliationResult result = Reconciler.Reconcile(FixtureLeft(), FixtureRight(), Options(0.01m));

            Assert.Equal(3, result.Matched.Count);
            Assert.Equal("L1", result.Matched[0].LeftId);
            Assert.Equal("R1", result.Matched[0].RightId);
            Assert.Equal("L2", result.Matched[1].LeftId);
            Assert.Equal("R2", result.Matched[1].RightId);
            Assert.Equal("L9", result.Matched[2].LeftId);
            Assert.Equal("R9", result.Matched[2].RightId);

            Assert.Equal(new[] { "L10", "L6", "L7", "L8" }, result.UnmatchedLeft);
            Assert.Equal(new[] { "R10", "R7", "R8" }, result.UnmatchedRight);

            Assert.Single(result.Conflicts);
            Assert.Equal(new[] { "L4", "L5" }, result.Conflicts[0].LeftIds);
            Assert.Equal(new[] { "R5", "R6" }, result.Conflicts[0].RightIds);
            Assert.Equal(79m, result.Conflicts[0].SmallestAbsoluteDifference);

            Assert.Single(result.Ambiguous);
            Assert.Equal(new[] { "L3" }, result.Ambiguous[0].LeftIds);
            Assert.Equal(new[] { "R3", "R4" }, result.Ambiguous[0].RightIds);

            HashSet<string> leftSeen = AssertEachLeftIdOnce(result);
            HashSet<string> rightSeen = AssertEachRightIdOnce(result);

            Assert.Equal(10, leftSeen.Count);
            Assert.Equal(10, rightSeen.Count);
        }
        /// <summary>
        /// Two records of one bucket with the same amount pair exactly, with a difference of zero.
        /// </summary>
        [Fact]
        public void Reconcile_ExactAmount_Matched()
        {
            ReconciliationResult result = Reconciler.Reconcile(
                new ReconRecord[] { Record("L1", "INV-1", "USD", 100.00m) },
                new ReconRecord[] { Record("R1", "INV-1", "USD", 100.00m) },
                Options(0.01m));

            Assert.Single(result.Matched);
            Assert.Equal("L1", result.Matched[0].LeftId);
            Assert.Equal("R1", result.Matched[0].RightId);
            Assert.Equal(0m, result.Matched[0].Difference);
            Assert.Empty(result.UnmatchedLeft);
            Assert.Empty(result.UnmatchedRight);
            Assert.Empty(result.Conflicts);
            Assert.Empty(result.Ambiguous);
            Assert.Single(result.Totals);
        }

        /// <summary>
        /// A difference just outside the tolerance reaches nothing, so the two records of the bucket become one
        /// conflict that reports the difference instead of a match.
        /// </summary>
        [Fact]
        public void Reconcile_JustOutsideTolerance_Conflict()
        {
            ReconciliationResult result = Reconciler.Reconcile(
                new ReconRecord[] { Record("L1", "INV-1", "USD", 100.00m) },
                new ReconRecord[] { Record("R1", "INV-1", "USD", 100.01m) },
                Options(0.009m));

            Assert.Empty(result.Matched);
            Assert.Empty(result.UnmatchedLeft);
            Assert.Empty(result.UnmatchedRight);
            Assert.Empty(result.Ambiguous);
            Assert.Single(result.Conflicts);
            Assert.Equal(new[] { "L1" }, result.Conflicts[0].LeftIds);
            Assert.Equal(new[] { "R1" }, result.Conflicts[0].RightIds);
            Assert.Equal(0.01m, result.Conflicts[0].SmallestAbsoluteDifference);
        }

        /// <summary>
        /// A record that carries no value for a configured key field is refused by name instead of being matched by
        /// a key it never had.
        /// </summary>
        [Fact]
        public void Reconcile_MissingKeyField_Throws()
        {
            Dictionary<string, string> emptyKeys = new Dictionary<string, string>(StringComparer.Ordinal);
            ReconRecord[] left = new ReconRecord[] { new ReconRecord("L1", emptyKeys, "USD", 10.00m) };

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => Reconciler.Reconcile(left, new ReconRecord[] { Record("R1", "INV-1", "USD", 10.00m) }, Options(0.01m)));

            Assert.Equal("left", exception.ParamName);
        }

        /// <summary>
        /// A null side is a programming error, so it throws with the parameter name before any work happens.
        /// </summary>
        [Fact]
        public void Reconcile_NullLeft_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => Reconciler.Reconcile(null!, new ReconRecord[] { Record("R1", "INV-1", "USD", 10.00m) }, Options(0.01m)));

            Assert.Equal("left", exception.ParamName);
        }

        /// <summary>
        /// Null options throw with the parameter name instead of failing later inside the match.
        /// </summary>
        [Fact]
        public void Reconcile_NullOptions_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => Reconciler.Reconcile(
                    new ReconRecord[] { Record("L1", "INV-1", "USD", 10.00m) },
                    new ReconRecord[] { Record("R1", "INV-1", "USD", 10.00m) },
                    null!));

            Assert.Equal("options", exception.ParamName);
        }

        /// <summary>
        /// A null record inside a list throws with the side's parameter name, so the caller can find the bad entry.
        /// </summary>
        [Fact]
        public void Reconcile_NullRecord_Throws()
        {
            ReconRecord?[] left = new ReconRecord?[] { null };

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => Reconciler.Reconcile(left!, new ReconRecord[] { Record("R1", "INV-1", "USD", 10.00m) }, Options(0.01m)));

            Assert.Equal("left", exception.ParamName);
        }

        /// <summary>
        /// A null right side throws with the parameter name, so the caller knows which argument was wrong.
        /// </summary>
        [Fact]
        public void Reconcile_NullRight_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => Reconciler.Reconcile(new ReconRecord[] { Record("L1", "INV-1", "USD", 10.00m) }, null!, Options(0.01m)));

            Assert.Equal("right", exception.ParamName);
        }

        /// <summary>
        /// Buckets that hold only one side put their ids on that side's unmatched list, never into a conflict.
        /// </summary>
        [Fact]
        public void Reconcile_OnlyOneSide_UnmatchedLeftAndRight()
        {
            ReconciliationResult result = Reconciler.Reconcile(
                new ReconRecord[] { Record("L1", "INV-1", "USD", 10.00m), Record("L2", "INV-2", "USD", 20.00m) },
                new ReconRecord[] { Record("R1", "INV-3", "USD", 30.00m) },
                Options(0.01m));

            Assert.Empty(result.Matched);
            Assert.Empty(result.Conflicts);
            Assert.Empty(result.Ambiguous);
            Assert.Equal(new[] { "L1", "L2" }, result.UnmatchedLeft);
            Assert.Equal(new[] { "R1" }, result.UnmatchedRight);
        }

        /// <summary>
        /// Reordering both inputs changes nothing: the same records give the same pairs, unmatched ids, conflicts
        /// and ambiguous sets, because every list the result holds is sorted.
        /// </summary>
        [Fact]
        public void Reconcile_ShuffledInput_SamePairings()
        {
            ReconciliationResult first = Reconciler.Reconcile(FixtureLeft(), FixtureRight(), Options(0.01m));

            ReconRecord[] reversedLeft = Reverse(FixtureLeft());
            ReconRecord[] reversedRight = Reverse(FixtureRight());
            ReconciliationResult second = Reconciler.Reconcile(reversedLeft, reversedRight, Options(0.01m));

            Assert.Equal(PairKeys(first), PairKeys(second));
            Assert.Equal(first.UnmatchedLeft, second.UnmatchedLeft);
            Assert.Equal(first.UnmatchedRight, second.UnmatchedRight);
            Assert.Equal(IdsOf(first.Conflicts, true), IdsOf(second.Conflicts, true));
            Assert.Equal(IdsOf(first.Conflicts, false), IdsOf(second.Conflicts, false));
            Assert.Equal(IdsOf(first.Ambiguous, true), IdsOf(second.Ambiguous, true));
            Assert.Equal(IdsOf(first.Ambiguous, false), IdsOf(second.Ambiguous, false));
            Assert.Equal(first.Totals.Count, second.Totals.Count);
            for (int i = 0; i < first.Totals.Count; i++)
            {
                Assert.Equal(first.Totals[i].Currency, second.Totals[i].Currency);
                Assert.Equal(first.Totals[i].LeftTotal, second.Totals[i].LeftTotal);
                Assert.Equal(first.Totals[i].RightTotal, second.Totals[i].RightTotal);
            }
        }

        /// <summary>
        /// Every currency's totals balance: the total on each side equals the matched part plus the remaining part,
        /// where remaining is everything that is not in a matched pair.
        /// </summary>
        [Fact]
        public void Reconcile_TotalsBalancePerCurrency()
        {
            ReconciliationResult result = Reconciler.Reconcile(FixtureLeft(), FixtureRight(), Options(0.01m));

            Assert.Equal(2, result.Totals.Count);
            Assert.Equal("EUR", result.Totals[0].Currency);
            Assert.Equal("USD", result.Totals[1].Currency);

            CurrencyTotals eur = result.Totals[0];
            Assert.Equal(40.00m, eur.LeftTotal);
            Assert.Equal(0m, eur.RightTotal);
            Assert.Equal(0m, eur.MatchedLeft);
            Assert.Equal(0m, eur.MatchedRight);
            Assert.Equal(40.00m, eur.RemainingLeft);
            Assert.Equal(0m, eur.RemainingRight);

            CurrencyTotals usd = result.Totals[1];
            Assert.Equal(1380.00m, usd.LeftTotal);
            Assert.Equal(1533.025m, usd.RightTotal);
            Assert.Equal(180.00m, usd.MatchedLeft);
            Assert.Equal(180.015m, usd.MatchedRight);
            Assert.Equal(1200.00m, usd.RemainingLeft);
            Assert.Equal(1353.010m, usd.RemainingRight);

            foreach (CurrencyTotals totals in result.Totals)
            {
                Assert.Equal(totals.LeftTotal, totals.MatchedLeft + totals.RemainingLeft);
                Assert.Equal(totals.RightTotal, totals.MatchedRight + totals.RemainingRight);
            }
        }

        /// <summary>
        /// Two configured key fields are both part of the bucket key: records that agree on the first field but not
        /// on the second never pair, and records that agree on both do.
        /// </summary>
        [Fact]
        public void Reconcile_TwoKeyFields_RequireAllFields()
        {
            Dictionary<string, string> leftKeys = new Dictionary<string, string>(StringComparer.Ordinal);
            leftKeys.Add("invoice", "INV-1");
            leftKeys.Add("line", "1");
            ReconRecord left = new ReconRecord("L1", leftKeys, "USD", 100.00m);

            Dictionary<string, string> wrongLineKeys = new Dictionary<string, string>(StringComparer.Ordinal);
            wrongLineKeys.Add("invoice", "INV-1");
            wrongLineKeys.Add("line", "2");
            ReconRecord wrongLine = new ReconRecord("R1", wrongLineKeys, "USD", 100.00m);

            Dictionary<string, string> rightKeys = new Dictionary<string, string>(StringComparer.Ordinal);
            rightKeys.Add("invoice", "INV-1");
            rightKeys.Add("line", "1");
            ReconRecord right = new ReconRecord("R2", rightKeys, "USD", 100.00m);

            ReconciliationOptions options = new ReconciliationOptions(new string[] { "invoice", "line" }, 0.01m);
            ReconciliationResult result = Reconciler.Reconcile(
                new ReconRecord[] { left },
                new ReconRecord[] { wrongLine, right },
                options);

            Assert.Single(result.Matched);
            Assert.Equal("L1", result.Matched[0].LeftId);
            Assert.Equal("R2", result.Matched[0].RightId);
            Assert.Equal(new[] { "R1" }, result.UnmatchedRight);
            Assert.Empty(result.UnmatchedLeft);
            Assert.Empty(result.Conflicts);
            Assert.Empty(result.Ambiguous);
        }

        /// <summary>
        /// One left within the tolerance of two rights is one component with more than one possible pair, so the set
        /// is ambiguous and assigns nothing at all.
        /// </summary>
        [Fact]
        public void Reconcile_TwoRightsInTolerance_AmbiguousNothingAssigned()
        {
            ReconciliationResult result = Reconciler.Reconcile(
                new ReconRecord[] { Record("L1", "INV-1", "USD", 10.00m) },
                new ReconRecord[] { Record("R1", "INV-1", "USD", 10.00m), Record("R2", "INV-1", "USD", 10.01m) },
                Options(0.01m));

            Assert.Empty(result.Matched);
            Assert.Empty(result.UnmatchedLeft);
            Assert.Empty(result.UnmatchedRight);
            Assert.Empty(result.Conflicts);
            Assert.Single(result.Ambiguous);
            Assert.Equal(new[] { "L1" }, result.Ambiguous[0].LeftIds);
            Assert.Equal(new[] { "R1", "R2" }, result.Ambiguous[0].RightIds);
        }

        /// <summary>
        /// Appends every id of a list to another list.
        /// </summary>
        /// <param name="target">The list to append to.</param>
        /// <param name="source">The ids to append.</param>
        private static void AddRange(List<string> target, IReadOnlyList<string> source)
        {
            for (int i = 0; i < source.Count; i++)
            {
                target.Add(source[i]);
            }
        }

        /// <summary>
        /// Collects every left id the result reports and fails as soon as one appears twice, which proves no left
        /// record lands in more than one outcome.
        /// </summary>
        /// <param name="result">The result to read.</param>
        /// <returns>The distinct left ids, so the caller can count them.</returns>
        private static HashSet<string> AssertEachLeftIdOnce(ReconciliationResult result)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (MatchedPair pair in result.Matched)
            {
                Assert.True(seen.Add(pair.LeftId), "Left record " + pair.LeftId + " is counted twice.");
            }

            foreach (string id in result.UnmatchedLeft)
            {
                Assert.True(seen.Add(id), "Left record " + id + " is counted twice.");
            }

            foreach (ReconConflict conflict in result.Conflicts)
            {
                foreach (string id in conflict.LeftIds)
                {
                    Assert.True(seen.Add(id), "Left record " + id + " is counted twice.");
                }
            }

            foreach (AmbiguousSet set in result.Ambiguous)
            {
                foreach (string id in set.LeftIds)
                {
                    Assert.True(seen.Add(id), "Left record " + id + " is counted twice.");
                }
            }

            return seen;
        }

        /// <summary>
        /// Collects every right id the result reports and fails as soon as one appears twice, which proves no right
        /// record lands in more than one outcome.
        /// </summary>
        /// <param name="result">The result to read.</param>
        /// <returns>The distinct right ids, so the caller can count them.</returns>
        private static HashSet<string> AssertEachRightIdOnce(ReconciliationResult result)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (MatchedPair pair in result.Matched)
            {
                Assert.True(seen.Add(pair.RightId), "Right record " + pair.RightId + " is counted twice.");
            }

            foreach (string id in result.UnmatchedRight)
            {
                Assert.True(seen.Add(id), "Right record " + id + " is counted twice.");
            }

            foreach (ReconConflict conflict in result.Conflicts)
            {
                foreach (string id in conflict.RightIds)
                {
                    Assert.True(seen.Add(id), "Right record " + id + " is counted twice.");
                }
            }

            foreach (AmbiguousSet set in result.Ambiguous)
            {
                foreach (string id in set.RightIds)
                {
                    Assert.True(seen.Add(id), "Right record " + id + " is counted twice.");
                }
            }

            return seen;
        }

        /// <summary>
        /// The ten left records of the twenty-record fixture.
        /// </summary>
        /// <returns>The left records in id order.</returns>
        private static ReconRecord[] FixtureLeft()
        {
            return new ReconRecord[]
            {
                Record("L1", "INV-1", "USD", 100.00m),
                Record("L2", "INV-2", "USD", 50.00m),
                Record("L3", "INV-3", "USD", 10.00m),
                Record("L4", "INV-4", "USD", 100.00m),
                Record("L5", "INV-4", "USD", 1000.00m),
                Record("L6", "INV-6", "USD", 10.00m),
                Record("L7", "INV-7", "USD", 20.00m),
                Record("L8", "INV-8", "EUR", 40.00m),
                Record("L9", "INV-9", "USD", 30.00m),
                Record("L10", "INV-10", "USD", 60.00m),
            };
        }

        /// <summary>
        /// The ten right records of the twenty-record fixture.
        /// </summary>
        /// <returns>The right records in id order.</returns>
        private static ReconRecord[] FixtureRight()
        {
            return new ReconRecord[]
            {
                Record("R1", "INV-1", "USD", 100.00m),
                Record("R2", "INV-2", "USD", 50.005m),
                Record("R3", "INV-3", "USD", 10.00m),
                Record("R4", "INV-3", "USD", 10.01m),
                Record("R5", "INV-4", "USD", 179.00m),
                Record("R6", "INV-4", "USD", 1079.00m),
                Record("R7", "INV-17", "USD", 15.00m),
                Record("R8", "INV-8", "USD", 25.00m),
                Record("R9", "INV-9", "USD", 30.01m),
                Record("R10", "INV-20", "USD", 35.00m),
            };
        }

        /// <summary>
        /// Reads the left or the right ids of every conflict or ambiguous set, flattened and sorted, so two results
        /// can be compared.
        /// </summary>
        /// <param name="conflicts">The conflicts to read.</param>
        /// <param name="left">True for the left ids, false for the right ids.</param>
        /// <returns>The flattened ids, sorted ordinally.</returns>
        private static List<string> IdsOf(IReadOnlyList<ReconConflict> conflicts, bool left)
        {
            List<string> ids = new List<string>();
            foreach (ReconConflict conflict in conflicts)
            {
                AddRange(ids, left ? conflict.LeftIds : conflict.RightIds);
            }

            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        /// <summary>
        /// Reads the left or the right ids of every ambiguous set, flattened and sorted, so two results can be
        /// compared.
        /// </summary>
        /// <param name="sets">The ambiguous sets to read.</param>
        /// <param name="left">True for the left ids, false for the right ids.</param>
        /// <returns>The flattened ids, sorted ordinally.</returns>
        private static List<string> IdsOf(IReadOnlyList<AmbiguousSet> sets, bool left)
        {
            List<string> ids = new List<string>();
            foreach (AmbiguousSet set in sets)
            {
                AddRange(ids, left ? set.LeftIds : set.RightIds);
            }

            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        /// <summary>
        /// Builds the match options on the single <c>invoice</c> key field.
        /// </summary>
        /// <param name="tolerance">The inclusive absolute amount tolerance.</param>
        /// <returns>The options to reconcile with.</returns>
        private static ReconciliationOptions Options(decimal tolerance)
        {
            return new ReconciliationOptions(new string[] { "invoice" }, tolerance);
        }

        /// <summary>
        /// Reads the matched pairs as <c>leftId&gt;rightId</c> keys, so two results can be compared as sets.
        /// </summary>
        /// <param name="result">The result to read.</param>
        /// <returns>The pair keys, sorted by left id.</returns>
        private static List<string> PairKeys(ReconciliationResult result)
        {
            List<string> keys = new List<string>(result.Matched.Count);
            foreach (MatchedPair pair in result.Matched)
            {
                keys.Add(pair.LeftId + ">" + pair.RightId);
            }

            return keys;
        }

        /// <summary>
        /// Builds one record with a single <c>invoice</c> key field.
        /// </summary>
        /// <param name="id">The record id.</param>
        /// <param name="invoice">The invoice key value.</param>
        /// <param name="currency">The ISO 4217 currency code.</param>
        /// <param name="amount">The amount.</param>
        /// <returns>The record.</returns>
        private static ReconRecord Record(string id, string invoice, string currency, decimal amount)
        {
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
            keys.Add("invoice", invoice);
            return new ReconRecord(id, keys, currency, amount);
        }

        /// <summary>
        /// Copies an array with its order reversed.
        /// </summary>
        /// <param name="records">The records to reverse.</param>
        /// <returns>A new array holding the records in reverse order.</returns>
        private static ReconRecord[] Reverse(ReconRecord[] records)
        {
            ReconRecord[] reversed = new ReconRecord[records.Length];
            for (int i = 0; i < records.Length; i++)
            {
                reversed[i] = records[records.Length - 1 - i];
            }

            return reversed;
        }
    }
}
