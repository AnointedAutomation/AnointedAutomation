// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Algorithms.Sets
{
    /// <summary>
    /// Reconciles two sources of keys into missing, extra and matched sets plus a coverage ratio.
    /// </summary>
    public static class SetReconcile
    {
        /// <summary>
        /// Reconciles the expected keys against the actual keys in one indexed pass.
        /// </summary>
        /// <typeparam name="TKey">The key type.</typeparam>
        /// <param name="expected">The expected keys.</param>
        /// <param name="actual">The actual keys.</param>
        /// <param name="comparer">The equality comparer for keys.</param>
        /// <returns>The missing, extra and matched keys plus the coverage ratio.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="expected"/>, <paramref name="actual"/> or <paramref name="comparer"/> is null.</exception>
        public static ReconcileResult<TKey> Reconcile<TKey>(IEnumerable<TKey> expected, IEnumerable<TKey> actual, IEqualityComparer<TKey> comparer) where TKey : notnull
        {
            if (expected == null)
            {
                throw new ArgumentNullException(nameof(expected));
            }
            if (actual == null)
            {
                throw new ArgumentNullException(nameof(actual));
            }
            if (comparer == null)
            {
                throw new ArgumentNullException(nameof(comparer));
            }

            HashSet<TKey> actualSet = new HashSet<TKey>(actual, comparer);
            List<TKey> missing = new List<TKey>();
            List<TKey> matched = new List<TKey>();
            HashSet<TKey> seenExpected = new HashSet<TKey>(comparer);
            CollectExpected(expected, actualSet, seenExpected, missing, matched);

            List<TKey> extra = new List<TKey>();
            HashSet<TKey> seenActual = new HashSet<TKey>(comparer);
            CollectExtra(actual, seenExpected, seenActual, extra);

            double coverage = seenExpected.Count == 0 ? 1.0 : (double)matched.Count / (double)seenExpected.Count;
            return new ReconcileResult<TKey>(missing, extra, matched, coverage);
        }

        private static void CollectExpected<TKey>(IEnumerable<TKey> expected, HashSet<TKey> actualSet, HashSet<TKey> seenExpected, List<TKey> missing, List<TKey> matched) where TKey : notnull
        {
            foreach (TKey key in expected)
            {
                if (seenExpected.Contains(key))
                {
                    continue;
                }
                seenExpected.Add(key);
                if (actualSet.Contains(key))
                {
                    matched.Add(key);
                }
                else
                {
                    missing.Add(key);
                }
            }
        }

        private static void CollectExtra<TKey>(IEnumerable<TKey> actual, HashSet<TKey> seenExpected, HashSet<TKey> seenActual, List<TKey> extra) where TKey : notnull
        {
            foreach (TKey key in actual)
            {
                if (seenActual.Contains(key))
                {
                    continue;
                }
                seenActual.Add(key);
                if (seenExpected.Contains(key))
                {
                    continue;
                }
                extra.Add(key);
            }
        }
    }

    /// <summary>
    /// The result of reconciling two key sets.
    /// </summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    public sealed record ReconcileResult<TKey>(IReadOnlyList<TKey> Missing, IReadOnlyList<TKey> Extra, IReadOnlyList<TKey> Matched, double Coverage);
}

// Jesus is King ✝️
