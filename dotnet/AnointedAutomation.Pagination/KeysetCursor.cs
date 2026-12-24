// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Pagination
{
    /// <summary>
    /// A cursor boundary for keyset pagination: a sort key plus a unique tie-breaker id and the sort
    /// direction the cursor was created with. Records strictly after this cursor (in the page direction)
    /// belong on the next page.
    /// </summary>
    /// <typeparam name="TSortKey">The sort key type; must implement <see cref="IComparable{TSortKey}"/>.</typeparam>
    /// <typeparam name="TId">The unique tie-breaker id type; must implement <see cref="IComparable{TId}"/>.</typeparam>
    public sealed class KeysetCursor<TSortKey, TId>
        where TSortKey : IComparable<TSortKey>
        where TId : IComparable<TId>
    {
        /// <summary>
        /// Creates a cursor boundary. Invalid input throws at once.
        /// </summary>
        /// <param name="sortKey">The sort key of the last record on the current page.</param>
        /// <param name="id">The unique id of the last record on the current page.</param>
        /// <param name="direction">The sort direction the cursor was created with.</param>
        /// <exception cref="ArgumentNullException"><paramref name="sortKey"/> or <paramref name="id"/> is null.</exception>
        public KeysetCursor(TSortKey sortKey, TId id, SortDirection direction)
        {
            if (direction == SortDirection.None)
            {
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "The cursor direction must not be None.");
            }

            if (object.ReferenceEquals(sortKey, null))
            {
                throw new ArgumentNullException(nameof(sortKey), "The cursor sort key must not be null.");
            }

            if (object.ReferenceEquals(id, null))
            {
                throw new ArgumentNullException(nameof(id), "The cursor id must not be null.");
            }

            SortKey = sortKey;
            Id = id;
            Direction = direction;
        }

        /// <summary>Gets the sort direction the cursor was created with.</summary>
        public SortDirection Direction { get; }

        /// <summary>Gets the unique id of the last record on the current page.</summary>
        public TId Id { get; }

        /// <summary>Gets the sort key of the last record on the current page.</summary>
        public TSortKey SortKey { get; }
    }
}
