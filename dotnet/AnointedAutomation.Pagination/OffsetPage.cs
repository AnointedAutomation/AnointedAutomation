// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Pagination
{
    /// <summary>
    /// One offset-based page of items. A page past the end is valid and has empty items.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    public sealed class OffsetPage<T>
    {
        private OffsetPage()
        {
        }

        /// <summary>Gets whether a next page exists.</summary>
        public bool HasNextPage { get; private set; }

        /// <summary>Gets whether a previous page exists.</summary>
        public bool HasPreviousPage { get; private set; }

        /// <summary>Gets the items on this page.</summary>
        public IReadOnlyList<T> Items { get; private set; } = System.Array.Empty<T>();

        /// <summary>Gets the 1-based page number.</summary>
        public int PageNumber { get; private set; }

        /// <summary>Gets the number of items per page.</summary>
        public int PageSize { get; private set; }

        /// <summary>Gets the total number of items available.</summary>
        public long TotalItems { get; private set; }

        /// <summary>Gets the total number of pages; zero when there are no items.</summary>
        public int TotalPages { get; private set; }

        /// <summary>
        /// Creates a page and validates the request against the items and the total item count.
        /// </summary>
        /// <param name="request">The validated page request.</param>
        /// <param name="items">The items on this page; at most <see cref="OffsetPageRequest.PageSize"/> items.</param>
        /// <param name="totalItems">The total number of items available; must not be negative.</param>
        /// <returns>The offset page.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="request"/> or <paramref name="items"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="totalItems"/> is negative.</exception>
        /// <exception cref="ArgumentException"><paramref name="items"/> has more than <see cref="OffsetPageRequest.PageSize"/> items, extends past <paramref name="totalItems"/>, or is a short non-final page.</exception>
        public static OffsetPage<T> Create(OffsetPageRequest request, IReadOnlyList<T> items, long totalItems)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request), "The offset page request must not be null.");
            }

            if (items == null)
            {
                throw new ArgumentNullException(nameof(items), "The page items must not be null.");
            }

            if (totalItems < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalItems), totalItems, "The total item count must not be negative, but it is " + totalItems + ".");
            }

            if (items.Count > request.PageSize)
            {
                throw new ArgumentException("The page holds " + items.Count + " items, which exceeds the page size " + request.PageSize + ".", nameof(items));
            }

            if (request.Offset + items.Count > totalItems)
            {
                throw new ArgumentException("The page covers offset " + request.Offset + " through " + (request.Offset + items.Count - 1) + ", which extends past the total item count " + totalItems + ".", nameof(items));
            }

            bool isShort = items.Count < request.PageSize;
            bool reachesEnd = request.Offset + items.Count == totalItems;
            if (isShort && !reachesEnd)
            {
                throw new ArgumentException("The page holds " + items.Count + " items, which is short of the page size " + request.PageSize + ", but the offset " + request.Offset + " does not reach the total item count " + totalItems + "; a non-final page must be full.", nameof(items));
            }

            int totalPages = totalItems == 0 ? 0 : (int)((totalItems + request.PageSize - 1) / request.PageSize);

            return new OffsetPage<T>
            {
                Items = items,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalItems = totalItems,
                TotalPages = totalPages,
                HasNextPage = request.PageNumber < totalPages,
                HasPreviousPage = request.PageNumber > 1
            };
        }
    }
}
