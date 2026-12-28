// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using AnointedAutomation.Diffing;
using Xunit;

namespace AnointedAutomation.Diffing.Tests
{
    /// <summary>
    /// Unit tests for the object differ: objects serialize to JSON and diff by path, and cyclic references terminate.
    /// </summary>
    public class ObjectDifferTests
    {
        /// <summary>
        /// Proves that a changed property reports its path and before/after values.
        /// </summary>
        [Fact]
        public void Diff_ChangedProperty_PathAndValues()
        {
            object before = new { Name = "a", Age = 1 };
            object after = new { Name = "b", Age = 1 };

            IReadOnlyList<JsonChange> changes = ObjectDiffer.Diff(before, after, EmptyOptions(), 10);

            Assert.Single(changes);
            Assert.Equal("/Name", changes[0].Path);
            Assert.Equal(ChangeKind.Changed, changes[0].Kind);
            Assert.True(changes[0].BeforeExists);
            Assert.True(changes[0].AfterExists);
            JsonNode beforeValue = changes[0].Before ?? throw new InvalidOperationException("Expected a before value.");
            JsonNode afterValue = changes[0].After ?? throw new InvalidOperationException("Expected an after value.");
            Assert.Equal("\"a\"", beforeValue.ToJsonString());
            Assert.Equal("\"b\"", afterValue.ToJsonString());
        }

        /// <summary>
        /// Proves that a self-referencing cycle terminates instead of overflowing, with the cycle ending as null.
        /// </summary>
        [Fact]
        public void Diff_CyclicObject_TerminatesWithoutException()
        {
            Node root = new Node("a");
            root.Next = root;

            IReadOnlyList<JsonChange> changes = ObjectDiffer.Diff(root, new Node("b"), EmptyOptions(), 10);

            Assert.Single(changes);
            Assert.Equal("/Name", changes[0].Path);
            Assert.Equal(ChangeKind.Changed, changes[0].Kind);
        }

        /// <summary>
        /// Proves that a negative maxDepth is refused where it is typed.
        /// </summary>
        [Fact]
        public void Diff_NegativeMaxDepth_Throws()
        {
            Assert.Throws<ArgumentException>(() => ObjectDiffer.Diff(new object(), new object(), EmptyOptions(), -1));
        }

        /// <summary>
        /// Proves that null options are refused where they are typed.
        /// </summary>
        [Fact]
        public void Diff_NullOptions_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ObjectDiffer.Diff(new object(), new object(), null!, 10));
        }

        /// <summary>
        /// Proves that a zero maxDepth is refused instead of silently becoming the serializer default of 64.
        /// </summary>
        [Fact]
        public void Diff_ZeroMaxDepth_Throws()
        {
            Assert.Throws<ArgumentException>(() => ObjectDiffer.Diff(new object(), new object(), EmptyOptions(), 0));
        }

        private static JsonDiffOptions EmptyOptions()
        {
            return new JsonDiffOptions(new Dictionary<string, string>(StringComparer.Ordinal));
        }

        /// <summary>
        /// A node that references itself, used to prove cycle-safe serialization.
        /// </summary>
        private sealed class Node
        {
            public Node(string name)
            {
                Name = name;
            }

            public string Name { get; set; }
            public Node? Next { get; set; }
        }
    }
}
