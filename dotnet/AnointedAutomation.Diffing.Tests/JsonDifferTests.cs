// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using AnointedAutomation.Diffing;
using Xunit;

namespace AnointedAutomation.Diffing.Tests
{
    /// <summary>
    /// Unit tests for the JSON differ: paths are RFC 6901 JSON Pointers, a missing key differs from null, objects are
    /// order independent, arrays are ordered or keyed, and pointer segments are escaped.
    /// </summary>
    public class JsonDifferTests
    {
        /// <summary>
        /// Proves that an array element holding null differs from a missing element on either side.
        /// </summary>
        [Fact]
        public void Diff_ArrayNullElementVsMissing_ReportsChange()
        {
            JsonNode? withNull = JsonNode.Parse("[null]");
            JsonNode? empty = JsonNode.Parse("[]");

            IReadOnlyList<JsonChange> removed = JsonDiffer.Diff(withNull, empty, EmptyOptions());
            Assert.Single(removed);
            Assert.Equal("/0", removed[0].Path);
            Assert.Equal(ChangeKind.Removed, removed[0].Kind);
            Assert.True(removed[0].BeforeExists);
            Assert.Null(removed[0].Before);
            Assert.False(removed[0].AfterExists);

            IReadOnlyList<JsonChange> added = JsonDiffer.Diff(empty, withNull, EmptyOptions());
            Assert.Single(added);
            Assert.Equal("/0", added[0].Path);
            Assert.Equal(ChangeKind.Added, added[0].Kind);
            Assert.False(added[0].BeforeExists);
            Assert.True(added[0].AfterExists);
            Assert.Null(added[0].After);
        }

        /// <summary>
        /// Proves that a duplicate key in a keyed array throws an exception naming the pointer.
        /// </summary>
        [Fact]
        public void Diff_KeyedArrayDuplicateKey_Throws()
        {
            JsonNode? before = JsonNode.Parse("{\"items\":[{\"id\":\"a\"},{\"id\":\"a\"}]}");
            JsonNode? after = JsonNode.Parse("{\"items\":[]}");
            JsonDiffOptions options = new JsonDiffOptions(new Dictionary<string, string>(StringComparer.Ordinal) { ["/items"] = "id" });

            ArgumentException error = Assert.Throws<ArgumentException>(() => JsonDiffer.Diff(before, after, options));
            Assert.Contains("/items", error.Message);
        }

        /// <summary>
        /// Proves that mapping an array to a key property makes reordering report no changes.
        /// </summary>
        [Fact]
        public void Diff_KeyedArrayReorder_NoChanges()
        {
            JsonNode? before = JsonNode.Parse("[{\"id\":\"a\",\"v\":1},{\"id\":\"b\",\"v\":2}]");
            JsonNode? after = JsonNode.Parse("[{\"id\":\"b\",\"v\":2},{\"id\":\"a\",\"v\":1}]");
            JsonDiffOptions options = new JsonDiffOptions(new Dictionary<string, string>(StringComparer.Ordinal) { [""] = "id" });

            IReadOnlyList<JsonChange> changes = JsonDiffer.Diff(before, after, options);

            Assert.Empty(changes);
        }

        /// <summary>
        /// Proves that a missing key and a null value are distinct changes: an added key holding null is still added.
        /// </summary>
        [Fact]
        public void Diff_MissingKeyVsNull_DistinctChange()
        {
            JsonNode? before = JsonNode.Parse("{}");
            JsonNode? after = JsonNode.Parse("{\"a\":null}");

            IReadOnlyList<JsonChange> changes = JsonDiffer.Diff(before, after, EmptyOptions());

            Assert.Single(changes);
            Assert.Equal("/a", changes[0].Path);
            Assert.Equal(ChangeKind.Added, changes[0].Kind);
            Assert.False(changes[0].BeforeExists);
            Assert.Null(changes[0].Before);
            Assert.True(changes[0].AfterExists);
            Assert.Null(changes[0].After);
        }

        /// <summary>
        /// Proves that null trees compare equal and that a null before with an after reports an addition.
        /// </summary>
        [Fact]
        public void Diff_NullTrees()
        {
            Assert.Empty(JsonDiffer.Diff(null, null, EmptyOptions()));

            JsonNode? after = JsonNode.Parse("{\"a\":1}");
            IReadOnlyList<JsonChange> changes = JsonDiffer.Diff(null, after, EmptyOptions());
            Assert.Single(changes);
            Assert.Equal("", changes[0].Path);
            Assert.Equal(ChangeKind.Added, changes[0].Kind);
            Assert.False(changes[0].BeforeExists);
            Assert.True(changes[0].AfterExists);
        }

        /// <summary>
        /// Proves that a present key holding null changing to a value is a change on both sides, so the key is not
        /// reported as added or removed.
        /// </summary>
        [Fact]
        public void Diff_NullValueToValue_ReportsChangedWithBothExists()
        {
            JsonNode? before = JsonNode.Parse("{\"a\":null}");
            JsonNode? after = JsonNode.Parse("{\"a\":1}");

            IReadOnlyList<JsonChange> changes = JsonDiffer.Diff(before, after, EmptyOptions());

            Assert.Single(changes);
            Assert.Equal("/a", changes[0].Path);
            Assert.Equal(ChangeKind.Changed, changes[0].Kind);
            Assert.True(changes[0].BeforeExists);
            Assert.Null(changes[0].Before);
            Assert.True(changes[0].AfterExists);
            JsonNode afterValue = changes[0].After ?? throw new InvalidOperationException("Expected an after value.");
            Assert.Equal("1", afterValue.ToJsonString());
        }

        /// <summary>
        /// Proves that arrays compare by index, so reordering reports changes at the moved positions.
        /// </summary>
        [Fact]
        public void Diff_OrderedArrayReorder_ReportsChanges()
        {
            JsonNode? before = JsonNode.Parse("[1,2,3]");
            JsonNode? after = JsonNode.Parse("[3,2,1]");

            IReadOnlyList<JsonChange> changes = JsonDiffer.Diff(before, after, EmptyOptions());

            Assert.Equal(2, changes.Count);
            Assert.Equal(ChangeKind.Changed, changes[0].Kind);
            Assert.Equal("/0", changes[0].Path);
            Assert.Equal(ChangeKind.Changed, changes[1].Kind);
            Assert.Equal("/2", changes[1].Path);
        }

        /// <summary>
        /// Proves that <c>~</c> and <c>/</c> in property names are escaped as <c>~0</c> and <c>~1</c> in the path.
        /// </summary>
        [Fact]
        public void Diff_PointerEscaping_TildeAndSlash()
        {
            JsonNode? before = JsonNode.Parse("{\"x~y/z\":1}");
            JsonNode? after = JsonNode.Parse("{\"x~y/z\":2}");

            IReadOnlyList<JsonChange> changes = JsonDiffer.Diff(before, after, EmptyOptions());

            Assert.Single(changes);
            Assert.Equal("/x~0y~1z", changes[0].Path);
            Assert.Equal(ChangeKind.Changed, changes[0].Kind);
        }

        /// <summary>
        /// Proves that objects compare by property name, so reordering properties reports no changes.
        /// </summary>
        [Fact]
        public void Diff_PropertyOrder_NoChanges()
        {
            JsonNode? before = JsonNode.Parse("{\"a\":1,\"b\":2}");
            JsonNode? after = JsonNode.Parse("{\"b\":2,\"a\":1}");

            IReadOnlyList<JsonChange> changes = JsonDiffer.Diff(before, after, EmptyOptions());

            Assert.Empty(changes);
        }

        private static JsonDiffOptions EmptyOptions()
        {
            return new JsonDiffOptions(new Dictionary<string, string>(StringComparer.Ordinal));
        }
    }
}
