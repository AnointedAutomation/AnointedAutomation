// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Pagination
{
    /// <summary>
    /// A validated request for an offset-based page. Page numbers are 1-based. The offset is computed as
    /// <c>(long)(pageNumber - 1) * pageSize</c>, so it cannot overflow for any int input.
    /// </summary>
    public sealed class OffsetPageRequest
    {
        /// <summary>
        /// Creates a request and validates every argument. Invalid input throws at once.
        /// </summary>
        /// <param name="pageNumber">The 1-based page number; must be at least 1.</param>
        /// <param name="pageSize">The number of items per page; must be between 1 and <paramref name="maxPageSize"/>.</param>
        /// <param name="maxPageSize">The caller's maximum page size; must be at least 1.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="pageNumber"/> is less than 1, <paramref name="pageSize"/> is less than 1 or greater than <paramref name="maxPageSize"/>, or <paramref name="maxPageSize"/> is less than 1.</exception>
        public OffsetPageRequest(int pageNumber, int pageSize, int maxPageSize)
        {
            if (pageNumber < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageNumber), pageNumber, "The page number must be at least 1, but it is " + pageNumber + ".");
            }

            if (maxPageSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPageSize), maxPageSize, "The max page size must be at least 1, but it is " + maxPageSize + ".");
            }

            if (pageSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "The page size must be at least 1, but it is " + pageSize + ".");
            }

            if (pageSize > maxPageSize)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "The page size " + pageSize + " exceeds the max page size " + maxPageSize + ".");
            }

            PageNumber = pageNumber;
            PageSize = pageSize;
            Offset = (long)(pageNumber - 1) * pageSize;
            Limit = pageSize;
        }

        /// <summary>Gets the maximum number of items on the page; equal to <see cref="PageSize"/>.</summary>
        public int Limit { get; }

        /// <summary>Gets the zero-based offset of the first item on the page.</summary>
        public long Offset { get; }

        /// <summary>Gets the 1-based page number.</summary>
        public int PageNumber { get; }

        /// <summary>Gets the number of items per page.</summary>
        public int PageSize { get; }
    }
}
