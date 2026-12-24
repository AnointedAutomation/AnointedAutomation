// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Enums;
using AnointedAutomation.Pagination;
using Xunit;

namespace AnointedAutomation.Pagination.Tests
{
    /// <summary>
    /// Unit tests for cursor boundaries: a cursor requires a real sort direction and rejects None.
    /// </summary>
    public class KeysetCursorTests
    {
        /// <summary>
        /// Proves that a cursor built with SortDirection.None is refused at once and names the parameter.
        /// </summary>
        [Fact]
        public void Ctor_NoneDirection_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => new KeysetCursor<int, int>(sortKey: 1, id: 2, direction: SortDirection.None));
            Assert.Equal("direction", error.ParamName);
        }
    }
}
