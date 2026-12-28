// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Pagination;
using Xunit;

namespace AnointedAutomation.Pagination.Tests
{
    /// <summary>
    /// Unit tests for offset pages: empty, partial final, exact final and past-end pages are valid, while a page
    /// with too many items or a short non-final page is refused.
    /// </summary>
    public class OffsetPageTests
    {

        /// <summary>
        /// Proves that a page over an empty dataset has zero pages and no next or previous page.
        /// </summary>
        [Fact]
        public void Create_Empty_ZeroPages()
        {
            OffsetPageRequest request = new OffsetPageRequest(pageNumber: 1, pageSize: 10, maxPageSize: 100);
            OffsetPage<string> page = OffsetPage<string>.Create(
                request: request,
                items: Array.Empty<string>(),
                totalItems: 0);

            Assert.Equal(0, page.TotalItems);
            Assert.Equal(0, page.TotalPages);
            Assert.Equal(1, page.PageNumber);
            Assert.Equal(10, page.PageSize);
            Assert.Equal(0, request.Offset);
            Assert.False(page.HasNextPage);
            Assert.False(page.HasPreviousPage);
            Assert.Empty(page.Items);
        }

        /// <summary>
        /// Proves that an exact final page has no next page: 20 items, page size 10, page 2 holds 10 items.
        /// </summary>
        [Fact]
        public void Create_ExactFinalPage_NoNext()
        {
            OffsetPageRequest request = new OffsetPageRequest(pageNumber: 2, pageSize: 10, maxPageSize: 100);
            List<string> items = new List<string> { "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };
            OffsetPage<string> page = OffsetPage<string>.Create(
                request: request,
                items: items,
                totalItems: 20);

            Assert.Equal(20, page.TotalItems);
            Assert.Equal(2, page.TotalPages);
            Assert.Equal(2, page.PageNumber);
            Assert.Equal(10, page.PageSize);
            Assert.False(page.HasNextPage);
            Assert.True(page.HasPreviousPage);
            Assert.Equal(10, page.Items.Count);
        }

        /// <summary>
        /// Proves that a partial final page has no next page: 25 items, page size 10, page 3 holds 5 items.
        /// </summary>
        [Fact]
        public void Create_PartialFinalPage_NoNext()
        {
            OffsetPageRequest request = new OffsetPageRequest(pageNumber: 3, pageSize: 10, maxPageSize: 100);
            List<string> items = new List<string> { "one", "two", "three", "four", "five" };
            OffsetPage<string> page = OffsetPage<string>.Create(
                request: request,
                items: items,
                totalItems: 25);

            Assert.Equal(25, page.TotalItems);
            Assert.Equal(3, page.TotalPages);
            Assert.Equal(3, page.PageNumber);
            Assert.Equal(10, page.PageSize);
            Assert.False(page.HasNextPage);
            Assert.True(page.HasPreviousPage);
            Assert.Equal(5, page.Items.Count);
        }

        /// <summary>
        /// Proves that a page past the end is valid and has empty items: 20 items, page size 10, page 3 holds none.
        /// </summary>
        [Fact]
        public void Create_PastEnd_EmptyItems()
        {
            OffsetPageRequest request = new OffsetPageRequest(pageNumber: 3, pageSize: 10, maxPageSize: 100);
            OffsetPage<string> page = OffsetPage<string>.Create(
                request: request,
                items: Array.Empty<string>(),
                totalItems: 20);

            Assert.Equal(20, page.TotalItems);
            Assert.Equal(2, page.TotalPages);
            Assert.Equal(3, page.PageNumber);
            Assert.Equal(10, page.PageSize);
            Assert.False(page.HasNextPage);
            Assert.True(page.HasPreviousPage);
            Assert.Empty(page.Items);
        }

        /// <summary>
        /// Proves that a page holding more items than the page size is refused at once.
        /// </summary>
        [Fact]
        public void Create_TooManyItems_Throws()
        {
            OffsetPageRequest request = new OffsetPageRequest(pageNumber: 1, pageSize: 2, maxPageSize: 100);
            List<string> items = new List<string> { "one", "two", "three" };
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => OffsetPage<string>.Create(
                    request: request,
                    items: items,
                    totalItems: 10));
            Assert.Equal("items", error.ParamName);
        }

    }
}
