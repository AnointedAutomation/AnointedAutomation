// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// A model that answers from a script and records every prompt.
    /// </summary>
    internal sealed class FakeStructuredLanguageModel : IStructuredLanguageModel
    {
        private readonly Func<string, Task<string>> answer;

        /// <summary>
        /// Initializes a new instance of the <see cref="FakeStructuredLanguageModel"/> class that answers every member.
        /// </summary>
        public FakeStructuredLanguageModel()
            : this(prompt => Task.FromResult(Reply(prompt)))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="FakeStructuredLanguageModel"/> class with a script.
        /// </summary>
        /// <param name="answer">Gives the answer to a prompt.</param>
        public FakeStructuredLanguageModel(Func<string, Task<string>> answer)
        {
            this.answer = answer;
        }

        /// <summary>
        /// Gets the model name.
        /// </summary>
        public string Name => "fake";

        /// <summary>
        /// Gets the prompts in the order they arrived.
        /// </summary>
        public List<string> Prompts { get; } = new List<string>();

        /// <summary>
        /// Answers from the script.
        /// </summary>
        /// <param name="prompt">The prompt.</param>
        /// <param name="ct">Cancels the call.</param>
        /// <returns>The answer.</returns>
        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            Prompts.Add(prompt);
            return answer(prompt);
        }

        /// <summary>
        /// Answers from the script.
        /// </summary>
        /// <param name="prompt">The prompt.</param>
        /// <param name="replySchema">The schema of the answer; unused.</param>
        /// <param name="ct">Cancels the call.</param>
        /// <returns>The answer.</returns>
        public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
        {
            return Complete(prompt, ct);
        }

        /// <summary>
        /// Writes a valid answer: "Text for key." for every tag of every member in the prompt.
        /// </summary>
        /// <param name="prompt">The prompt to answer.</param>
        /// <returns>The answer JSON.</returns>
        public static string Reply(string prompt)
        {
            const string docIdMarker = "docId: ";
            const string tagsMarker = "tags: ";
            string[] lines = prompt.Split('\n');
            var members = lines
                .Select((line, index) => (line, index))
                .Where(pair => pair.line.StartsWith(docIdMarker, StringComparison.Ordinal))
                .Select(pair => new
                {
                    docId = pair.line.Substring(docIdMarker.Length),
                    tags = lines[pair.index + 1].Substring(tagsMarker.Length)
                        .Split(',')
                        .Select(key => new { key, value = "Text for " + key + "." })
                        .ToArray()
                })
                .ToArray();
            return JsonSerializer.Serialize(new { members });
        }
    }
}
