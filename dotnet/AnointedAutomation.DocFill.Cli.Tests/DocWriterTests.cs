// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// Covers writing accepted text into source files.
    /// </summary>
    public class DocWriterTests
    {
        private const string BlankParam = "class C\n{\n    /// <summary>Keeps this.</summary>\n"
            + "    /// <remarks>And this.</remarks>\n    /// <param name=\"value\"></param>\n    void A(int value) { }\n}\n";

        /// <summary>
        /// Proves text from the model cannot add XML elements.
        /// </summary>
        [Fact]
        public async Task Write_EscapesXmlInAiText()
        {
            string written = await Write(BlankParam, "a < b & <c>");

            Assert.Contains("<param name=\"value\">a &lt; b &amp; &lt;c&gt;</param>", written, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves only the blank element changes and the rest of the comment stays.
        /// </summary>
        [Fact]
        public async Task Write_KeepsExistingSummary_FillsBlankParam()
        {
            string written = await Write(BlankParam, "The value.");

            Assert.Equal(
                BlankParam.Replace("\"value\"></param>", "\"value\">The value.</param>", StringComparison.Ordinal),
                written);
        }

        /// <summary>
        /// Proves a file with CR LF line breaks gets no bare line feed.
        /// </summary>
        [Fact]
        public async Task Write_PreservesCrLf()
        {
            string source = "class C\r\n{\r\n    void A(int value) { }\r\n}\r\n";

            string written = await Write(source, "First line.\nSecond line.");

            Assert.Contains("/// <param name=\"value\">", written, StringComparison.Ordinal);
            Assert.DoesNotContain("\n", written.Replace("\r\n", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        }

        /// <summary>
        /// Writes a source to a file, applies one text to the param tag and reads the file back.
        /// </summary>
        /// <param name="source">The C# source.</param>
        /// <param name="text">The text for the param tag.</param>
        /// <returns>The file content.</returns>
        private static async Task<string> Write(string source, string text)
        {
            string folder = DocItems.TemporaryFolder();
            try
            {
                string path = Path.Combine(folder, "C.cs");
                await File.WriteAllTextAsync(path, source);
                IReadOnlyList<DocWorkItem> items = DocItems.Methods(source, path, new[] { "param:value" });
                DocProposal proposal = new DocProposal(
                    Assert.Single(items),
                    new Dictionary<string, string> { ["param:value"] = text });

                int count = await new DocWriter().Write(path, new[] { proposal }, CancellationToken.None);

                Assert.Equal(1, count);
                return await File.ReadAllTextAsync(path);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }
}
