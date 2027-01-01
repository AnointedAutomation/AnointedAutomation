// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// Covers how members are packed into prompts.
    /// </summary>
    public class DocPromptBuilderTests
    {
        private const string Source = "class C\n{\n    void A() { }\n\n    void B() { }\n\n    void D() { }\n}\n";

        /// <summary>
        /// Proves the members of one file go into one call.
        /// </summary>
        [Fact]
        public void Build_OneFile_OnePrompt()
        {
            IReadOnlyList<DocWorkItem> items = DocItems.Methods(Source, "C.cs", new[] { "summary" });

            IReadOnlyList<DocPrompt> prompts = new DocPromptBuilder().Build(new DocFileWork("C.cs", items), 60000);

            DocPrompt prompt = Assert.Single(prompts);
            Assert.Equal(3, prompt.Items.Count);
            Assert.Contains("docId: M:C.A", prompt.Text, System.StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a file over the limit is split into several calls that follow the source order.
        /// </summary>
        [Fact]
        public void Build_OverLimit_SplitsInSpanOrder()
        {
            IReadOnlyList<DocWorkItem> items = DocItems.Methods(Source, "C.cs", new[] { "summary" });
            DocPromptBuilder builder = new DocPromptBuilder();
            int oneMember = builder.Build(new DocFileWork("C.cs", items.Take(1).ToList()), 60000)[0].Text.Length;

            IReadOnlyList<DocPrompt> prompts = builder.Build(new DocFileWork("C.cs", items.Reverse().ToList()), oneMember);

            Assert.Equal(
                new[] { "M:C.A", "M:C.B", "M:C.D" },
                prompts.Select(prompt => Assert.Single(prompt.Items).DocId));
        }
    }
}
