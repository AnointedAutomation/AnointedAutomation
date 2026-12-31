// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// Covers the checks on a model answer.
    /// </summary>
    public class DocReplyParserTests
    {
        /// <summary>
        /// Proves an answer without one of the needed tags is refused.
        /// </summary>
        [Fact]
        public void Parse_MissingTag_Fails()
        {
            IReadOnlyList<DocWorkItem> items = DocItems.Methods(
                "class C { int A() => 1; }",
                "C.cs",
                new[] { "summary", "returns" });

            DocReplyResult result = new DocReplyParser().Parse(
                "{\"members\":[{\"docId\":\"M:C.A\",\"tags\":[{\"key\":\"summary\",\"value\":\"Gets one.\"}]}]}",
                items);

            Assert.NotNull(result.Error);
            Assert.Empty(result.Proposals);
        }

        /// <summary>
        /// Proves an answer for a member that was not asked about is refused.
        /// </summary>
        [Fact]
        public void Parse_UnknownDocId_Fails()
        {
            IReadOnlyList<DocWorkItem> items = DocItems.Methods("class C { void A() { } }", "C.cs", new[] { "summary" });

            DocReplyResult result = new DocReplyParser().Parse(
                "{\"members\":[{\"docId\":\"M:C.Z\",\"tags\":[{\"key\":\"summary\",\"value\":\"Does.\"}]}]}",
                items);

            Assert.NotNull(result.Error);
            Assert.Empty(result.Proposals);
        }
    }
}
