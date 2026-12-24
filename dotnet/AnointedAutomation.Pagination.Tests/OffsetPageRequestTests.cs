// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Pagination;
using Xunit;

namespace AnointedAutomation.Pagination.Tests
{
    /// <summary>
    /// Unit tests for offset page requests: page numbers are 1-based, page size is bounded by a caller-supplied max,
    /// and the offset cannot overflow for any int input.
    /// </summary>
    public class OffsetPageRequestTests
    {

        /// <summary>
        /// Proves that a page size above the max is refused at once and names the parameter.
        /// </summary>
        [Fact]
        public void Ctor_PageSizeAboveMax_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => new OffsetPageRequest(pageNumber: 1, pageSize: 101, maxPageSize: 100));
            Assert.Equal("pageSize", error.ParamName);
        }

        /// <summary>
        /// Proves that a page size of zero is refused at once and names the parameter.
        /// </summary>
        [Fact]
        public void Ctor_PageSizeZero_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => new OffsetPageRequest(pageNumber: 1, pageSize: 0, maxPageSize: 100));
            Assert.Equal("pageSize", error.ParamName);
        }

        /// <summary>
        /// Proves that a page number of zero is refused at once and names the parameter.
        /// </summary>
        [Fact]
        public void Ctor_PageZero_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => new OffsetPageRequest(pageNumber: 0, pageSize: 10, maxPageSize: 100));
            Assert.Equal("pageNumber", error.ParamName);
        }

        /// <summary>
        /// Proves that the offset of the largest int page number times a page size fits in a long and does not
        /// overflow, so int.MaxValue with page size 1000 is 2147483646000.
        /// </summary>
        [Fact]
        public void Offset_MaxIntPage_NoOverflow()
        {
            OffsetPageRequest request = new OffsetPageRequest(pageNumber: int.MaxValue, pageSize: 1000, maxPageSize: 1000);
            Assert.Equal(2147483646000L, request.Offset);
            Assert.Equal(int.MaxValue, request.PageNumber);
            Assert.Equal(1000, request.PageSize);
            Assert.Equal(1000, request.Limit);
        }

    }
}
