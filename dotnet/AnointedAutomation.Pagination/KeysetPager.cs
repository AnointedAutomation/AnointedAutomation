// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Pagination
{
    /// <summary>
    /// Keyset (cursor) pagination over a caller-owned ordered dataset. Records must be ordered by
    /// (sort key, id) in the page direction; the id is unique.
    /// </summary>
    public static class KeysetPager
    {
        /// <summary>
        /// Tells whether a record with <paramref name="sortKey"/> and <paramref name="id"/> lies strictly after
        /// <paramref name="cursor"/> in the page direction. Callers translate this to a database filter:
        /// <c>key &gt; k OR (key == k AND id &gt; i)</c> for ascending, and the reverse for descending.
        /// </summary>
        /// <param name="sortKey">The record's sort key.</param>
        /// <param name="id">The record's unique id.</param>
        /// <param name="cursor">The cursor boundary.</param>
        /// <typeparam name="TSortKey">The sort key type.</typeparam>
        /// <typeparam name="TId">The unique tie-breaker id type.</typeparam>
        /// <returns>True when the record comes after the cursor; false when it is on or before it.</returns>
        public static bool IsAfter<TSortKey, TId>(TSortKey sortKey, TId id, KeysetCursor<TSortKey, TId> cursor)
            where TSortKey : IComparable<TSortKey>
            where TId : IComparable<TId>
        {
            int keyComparison = sortKey.CompareTo(cursor.SortKey);
            if (keyComparison != 0)
            {
                return cursor.Direction == SortDirection.Ascending
                    ? keyComparison > 0
                    : keyComparison < 0;
            }

            int idComparison = id.CompareTo(cursor.Id);
            return cursor.Direction == SortDirection.Ascending
                ? idComparison > 0
                : idComparison < 0;
        }

        /// <summary>
        /// Reads one page from <paramref name="orderedSource"/>. It reads at most <paramref name="pageSize"/> + 1
        /// matching items so it can report whether a next page exists, and validates that the source is strictly
        /// ordered by (sort key, id).
        /// </summary>
        /// <param name="orderedSource">The source, already ordered by (sort key, id) in <paramref name="direction"/>.</param>
        /// <param name="sortKey">Extracts the sort key from an item.</param>
        /// <param name="id">Extracts the unique id from an item.</param>
        /// <param name="after">The cursor boundary, or null for the first page.</param>
        /// <param name="pageSize">The page size; must be at least 1.</param>
        /// <param name="direction">The sort direction.</param>
        /// <typeparam name="T">The item type.</typeparam>
        /// <typeparam name="TSortKey">The sort key type.</typeparam>
        /// <typeparam name="TId">The unique tie-breaker id type.</typeparam>
        /// <returns>The page; <see cref="KeysetPage{T,TSortKey,TId}.NextCursor"/> is null on the last page.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="orderedSource"/>, <paramref name="sortKey"/>, or <paramref name="id"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="pageSize"/> is less than 1.</exception>
        /// <exception cref="InvalidOperationException">The source is out of order, or holds a duplicate (sort key, id) pair.</exception>
        public static KeysetPage<T, TSortKey, TId> Page<T, TSortKey, TId>(
            IEnumerable<T> orderedSource,
            Func<T, TSortKey> sortKey,
            Func<T, TId> id,
            KeysetCursor<TSortKey, TId>? after,
            int pageSize,
            SortDirection direction)
            where TSortKey : IComparable<TSortKey>
            where TId : IComparable<TId>
        {
            if (direction == SortDirection.None)
            {
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "The sort direction must not be None.");
            }

            ValidatePageArguments(orderedSource, sortKey, id, pageSize);

            List<T> items = new List<T>();
            bool hasNextPage = ReadPage(orderedSource, sortKey, id, after, pageSize, direction, items);
            if (hasNextPage)
            {
                items.RemoveAt(pageSize);
            }

            KeysetCursor<TSortKey, TId>? nextCursor = null;
            if (items.Count > 0 && hasNextPage)
            {
                T last = items[items.Count - 1];
                nextCursor = new KeysetCursor<TSortKey, TId>(sortKey(last), id(last), direction);
            }

            return new KeysetPage<T, TSortKey, TId>(items, nextCursor);
        }

        private static bool IsOutOfOrder<TSortKey, TId>(
            TSortKey previousKey,
            TId previousId,
            TSortKey key,
            TId itemId,
            SortDirection direction)
            where TSortKey : IComparable<TSortKey>
            where TId : IComparable<TId>
        {
            int keyComparison = key.CompareTo(previousKey);
            int comparison = keyComparison != 0 ? keyComparison : itemId.CompareTo(previousId);
            return direction == SortDirection.Ascending ? comparison <= 0 : comparison >= 0;
        }

        private static bool ReadPage<T, TSortKey, TId>(
            IEnumerable<T> orderedSource,
            Func<T, TSortKey> sortKey,
            Func<T, TId> id,
            KeysetCursor<TSortKey, TId>? after,
            int pageSize,
            SortDirection direction,
            List<T> items)
            where TSortKey : IComparable<TSortKey>
            where TId : IComparable<TId>
        {
            bool hasPrevious = false;
            TSortKey previousKey = default!;
            TId previousId = default!;
            int taken = 0;

            using IEnumerator<T> enumerator = orderedSource.GetEnumerator();
            while (enumerator.MoveNext())
            {
                T item = enumerator.Current;
                TSortKey key = sortKey(item);
                TId itemId = id(item);

                if (hasPrevious && IsOutOfOrder(previousKey, previousId, key, itemId, direction))
                {
                    throw new InvalidOperationException("The source is not strictly ordered by (sort key, id) in the " + direction + " direction.");
                }

                previousKey = key;
                previousId = itemId;
                hasPrevious = true;

                if (after != null && !IsAfter(key, itemId, after))
                {
                    continue;
                }

                items.Add(item);
                taken++;

                if (taken == pageSize + 1)
                {
                    break;
                }
            }

            return items.Count > pageSize;
        }

        private static void ValidatePageArguments<T, TSortKey, TId>(
            IEnumerable<T> orderedSource,
            Func<T, TSortKey> sortKey,
            Func<T, TId> id,
            int pageSize)
        {
            if (orderedSource == null)
            {
                throw new ArgumentNullException(nameof(orderedSource), "The ordered source must not be null.");
            }

            if (sortKey == null)
            {
                throw new ArgumentNullException(nameof(sortKey), "The sort key selector must not be null.");
            }

            if (id == null)
            {
                throw new ArgumentNullException(nameof(id), "The id selector must not be null.");
            }

            if (pageSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "The page size must be at least 1, but it is " + pageSize + ".");
            }
        }
    }
}
