// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;
using AnointedAutomation.Pagination;
using Xunit;

namespace AnointedAutomation.Pagination.Tests
{
    /// <summary>
    /// Unit tests for keyset pagination: records sharing a sort key appear exactly once across a stable dataset,
    /// the last page has a null cursor, out-of-order and duplicate sources are refused, and the cursor comparison
    /// exposes the database-side filter rule.
    /// </summary>
    public class KeysetPagerTests
    {

        /// <summary>
        /// Proves that a record with the same sort key but a higher id is after the cursor when ascending.
        /// </summary>
        [Fact]
        public void IsAfter_SameKeyHigherId_True()
        {
            KeysetCursor<int, int> cursor = new KeysetCursor<int, int>(sortKey: 5, id: 3, direction: SortDirection.Ascending);
            Assert.True(KeysetPager.IsAfter(sortKey: 5, id: 4, cursor));
        }

        /// <summary>
        /// Proves that a duplicate (sort key, id) pair throws InvalidOperationException.
        /// </summary>
        [Fact]
        public void Page_DuplicateKeyAndId_Throws()
        {
            List<Record> source = new List<Record> { new Record(1, 1), new Record(1, 1) };
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => KeysetPager.Page(
                    orderedSource: source,
                    sortKey: record => record.Key,
                    id: record => record.Id,
                    after: null,
                    pageSize: 10,
                    direction: SortDirection.Ascending));
            Assert.Equal("The source is not strictly ordered by (sort key, id) in the Ascending direction.", error.Message);
        }

        /// <summary>
        /// Proves that the last page has a null next cursor.
        /// </summary>
        [Fact]
        public void Page_LastPage_NextCursorNull()
        {
            List<Record> source = new List<Record> { new Record(1, 1), new Record(1, 2) };
            KeysetPage<Record, int, int> page = KeysetPager.Page(
                orderedSource: source,
                sortKey: record => record.Key,
                id: record => record.Id,
                after: null,
                pageSize: 10,
                direction: SortDirection.Ascending);

            Assert.Equal(2, page.Items.Count);
            Assert.Null(page.NextCursor);
        }

        /// <summary>
        /// Proves that a page request with SortDirection.None is refused at once and names the parameter.
        /// </summary>
        [Fact]
        public void Page_NoneDirection_Throws()
        {
            List<Record> source = new List<Record> { new Record(1, 1) };
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => KeysetPager.Page(
                    orderedSource: source,
                    sortKey: record => record.Key,
                    id: record => record.Id,
                    after: null,
                    pageSize: 10,
                    direction: SortDirection.None));
            Assert.Equal("direction", error.ParamName);
        }

        /// <summary>
        /// Proves that an out-of-order source throws InvalidOperationException.
        /// </summary>
        [Fact]
        public void Page_OutOfOrderSource_Throws()
        {
            List<Record> source = new List<Record> { new Record(2, 1), new Record(1, 2) };
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => KeysetPager.Page(
                    orderedSource: source,
                    sortKey: record => record.Key,
                    id: record => record.Id,
                    after: null,
                    pageSize: 10,
                    direction: SortDirection.Ascending));
            Assert.Equal("The source is not strictly ordered by (sort key, id) in the Ascending direction.", error.Message);
        }

        /// <summary>
        /// Proves that concatenating pages yields the source exactly once each, both ascending and descending,
        /// even when many records share the same sort key.
        /// </summary>
        [Fact]
        public void Page_SharedSortKeys_EachRecordOnce()
        {
            List<Record> ascendingSource = new List<Record>
            {
                new Record(1, 1), new Record(1, 2), new Record(1, 3),
                new Record(2, 4), new Record(2, 5),
                new Record(3, 6), new Record(3, 7), new Record(3, 8), new Record(3, 9),
                new Record(4, 10)
            };

            List<Record> descendingSource = new List<Record>
            {
                new Record(4, 10),
                new Record(3, 9), new Record(3, 8), new Record(3, 7), new Record(3, 6),
                new Record(2, 5), new Record(2, 4),
                new Record(1, 3), new Record(1, 2), new Record(1, 1)
            };

            AssertPagesEqual(ascendingSource, SortDirection.Ascending);
            AssertPagesEqual(descendingSource, SortDirection.Descending);
        }

        private static void AssertPagesEqual(List<Record> source, SortDirection direction)
        {
            List<Record> concatenated = new List<Record>();
            KeysetCursor<int, int>? cursor = null;

            for (; ; )
            {
                KeysetPage<Record, int, int> page = KeysetPager.Page(
                    orderedSource: source,
                    sortKey: record => record.Key,
                    id: record => record.Id,
                    after: cursor,
                    pageSize: 3,
                    direction: direction);

                concatenated.AddRange(page.Items);
                if (page.NextCursor == null)
                {
                    break;
                }

                cursor = page.NextCursor;
            }

            Assert.Equal(source.Count, concatenated.Count);
            for (int i = 0; i < source.Count; i++)
            {
                Assert.Equal(source[i].Key, concatenated[i].Key);
                Assert.Equal(source[i].Id, concatenated[i].Id);
            }
        }

        private sealed record Record(int Key, int Id);

    }
}
