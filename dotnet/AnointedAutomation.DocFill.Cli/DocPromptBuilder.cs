// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AnointedAutomation.Logging;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// Turns the members of one file into as few prompts as the size limit allows.
    /// </summary>
    public sealed class DocPromptBuilder
    {
        /// <summary>
        /// The shape of the answer. The tags are a list of key and value pairs because structured outputs does not
        /// accept an object whose keys are not named in the schema.
        /// </summary>
        public const string ReplySchema =
            "{\"type\":\"object\",\"additionalProperties\":false,\"required\":[\"members\"],\"properties\":{\"members\":"
            + "{\"type\":\"array\",\"items\":{\"type\":\"object\",\"additionalProperties\":false,\"required\":[\"docId\",\"tags\"],"
            + "\"properties\":{\"docId\":{\"type\":\"string\"},\"tags\":{\"type\":\"array\",\"items\":{\"type\":\"object\","
            + "\"additionalProperties\":false,\"required\":[\"key\",\"value\"],\"properties\":{\"key\":{\"type\":\"string\"},"
            + "\"value\":{\"type\":\"string\"}}}}}}}}}";

        /// <summary>The documentation rules and the reply shape, sent with every call.</summary>
        private readonly string instructions =
            "Write C# XML documentation text for the members below.\n"
            + "Rules: a summary is one sentence first; describe what the member does and why; do not restate its name; "
            + "plain text without XML tags or markdown; never use em dashes or en dashes.\n"
            + "Answer every docId once, with exactly the tag keys listed for it.\n"
            + "Reply with JSON matching this schema:\n" + ReplySchema + "\n";

        /// <summary>
        /// Builds the prompts of one file, in the order the members appear. A member too long to send is logged and
        /// left out.
        /// </summary>
        /// <param name="file">The members to ask about.</param>
        /// <param name="maxInputChars">The longest prompt, in characters.</param>
        /// <returns>The prompts.</returns>
        public IReadOnlyList<DocPrompt> Build(DocFileWork file, int maxInputChars)
        {
            ArgumentNullException.ThrowIfNull(file);
            List<DocPrompt> prompts = new List<DocPrompt>();
            if (file.Items.Count == 0)
            {
                return prompts;
            }

            string header = instructions + Usings(file.Items[0].Declaration.Node);
            StringBuilder text = new StringBuilder(header);
            List<DocWorkItem> items = new List<DocWorkItem>();
            foreach (DocWorkItem item in file.Items.OrderBy(item => item.Declaration.Node.SpanStart))
            {
                string member = Member(item);
                if (header.Length + member.Length > maxInputChars)
                {
                    LogMessage.Warning("anointed-docfill: " + item.DocId + " in '" + file.FilePath
                        + "' is longer than maxInputCharsPerCall; skipped.");
                    continue;
                }

                // Two parts of a partial member share a DocId, so they cannot be told apart in one answer.
                bool full = text.Length + member.Length > maxInputChars
                    || items.Any(other => string.Equals(other.DocId, item.DocId, StringComparison.Ordinal));
                if (full)
                {
                    prompts.Add(new DocPrompt(text.ToString(), items));
                    text = new StringBuilder(header);
                    items = new List<DocWorkItem>();
                }

                text.Append(member);
                items.Add(item);
            }

            if (items.Count > 0)
            {
                prompts.Add(new DocPrompt(text.ToString(), items));
            }

            return prompts;
        }

        /// <summary>Writes the block of one member.</summary>
        /// <param name="item">The member.</param>
        /// <returns>The block.</returns>
        private static string Member(DocWorkItem item)
        {
            SyntaxNode node = item.Declaration.Node;
            string name = string.Join(".", node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
                .Reverse()
                .Select(space => space.Name.ToString()));
            return "\ndocId: " + item.DocId + "\ntags: " + string.Join(",", item.NeededTags)
                + "\nnamespace: " + name + "\ncode:\n" + node.ToString() + "\n";
        }

        /// <summary>Writes the using directives of the file.</summary>
        /// <param name="node">A declaration of the file.</param>
        /// <returns>The block.</returns>
        private static string Usings(SyntaxNode node)
        {
            IEnumerable<string> usings = node.SyntaxTree.GetRoot().DescendantNodes()
                .OfType<UsingDirectiveSyntax>()
                .Select(directive => directive.ToString());
            return "\nusings:\n" + string.Join("\n", usings) + "\n";
        }
    }
}
