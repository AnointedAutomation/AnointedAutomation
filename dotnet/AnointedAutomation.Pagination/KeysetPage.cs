// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Pagination
{
    /// <summary>
    /// One keyset page: the items on the page and, when more items exist, the cursor to pass to the next
    /// <see cref="KeysetPager.Page"/> call.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <typeparam name="TSortKey">The sort key type.</typeparam>
    /// <typeparam name="TId">The unique tie-breaker id type.</typeparam>
    public sealed class KeysetPage<T, TSortKey, TId>
        where TSortKey : IComparable<TSortKey>
        where TId : IComparable<TId>
    {
        /// <summary>
        /// Creates a keyset page.
        /// </summary>
        /// <param name="items">The items on this page.</param>
        /// <param name="nextCursor">The cursor for the next page, or null when this is the last page.</param>
        public KeysetPage(IReadOnlyList<T> items, KeysetCursor<TSortKey, TId>? nextCursor)
        {
            Items = items;
            NextCursor = nextCursor;
        }

        /// <summary>Gets the items on this page.</summary>
        public IReadOnlyList<T> Items { get; }

        /// <summary>Gets the cursor for the next page, or null when this is the last page.</summary>
        public KeysetCursor<TSortKey, TId>? NextCursor { get; }
    }
}
