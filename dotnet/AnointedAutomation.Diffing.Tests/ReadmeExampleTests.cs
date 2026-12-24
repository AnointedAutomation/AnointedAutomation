// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using AnointedAutomation.Diffing;
using Xunit;

namespace AnointedAutomation.Diffing.Tests
{
    /// <summary>
    /// Proves the package README quick-start examples compile and return the documented changes.
    /// </summary>
    public class ReadmeExampleTests
    {
        /// <summary>
        /// Compiles and runs the README JSON, text and object examples, asserting each documented result.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            JsonNode? before = JsonNode.Parse("{\"a\":1,\"b\":2}");
            JsonNode? after = JsonNode.Parse("{\"a\":1,\"b\":3}");

            IReadOnlyList<JsonChange> changes = JsonDiffer.Diff(
                before,
                after,
                new JsonDiffOptions(new Dictionary<string, string>(StringComparer.Ordinal)));

            Assert.Single(changes);
            Assert.Equal("/b", changes[0].Path);
            Assert.Equal(ChangeKind.Changed, changes[0].Kind);
            JsonNode beforeValue = changes[0].Before ?? throw new InvalidOperationException("Expected a before value.");
            JsonNode afterValue = changes[0].After ?? throw new InvalidOperationException("Expected an after value.");
            Assert.Equal("2", beforeValue.ToJsonString());
            Assert.Equal("3", afterValue.ToJsonString());

            IReadOnlyList<LineChange> lines = TextDiffer.Diff(
                "a\nb\nc",
                "a\nx\nc",
                NewlineMode.Normalize,
                10);

            Assert.Equal(2, lines.Count);
            Assert.Equal(ChangeKind.Removed, lines[0].Kind);
            Assert.Equal(2, lines[0].BeforeLine);
            Assert.Equal("b", lines[0].Text);
            Assert.Equal(ChangeKind.Added, lines[1].Kind);
            Assert.Equal(2, lines[1].AfterLine);
            Assert.Equal("x", lines[1].Text);

            IReadOnlyList<JsonChange> objectChanges = ObjectDiffer.Diff(
                new { Name = "a" },
                new { Name = "b" },
                new JsonDiffOptions(new Dictionary<string, string>(StringComparer.Ordinal)),
                10);

            Assert.Single(objectChanges);
            Assert.Equal("/Name", objectChanges[0].Path);
            Assert.Equal(ChangeKind.Changed, objectChanges[0].Kind);
        }
    }
}
