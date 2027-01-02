// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning.Language;


namespace AnointedAutomation.Conscience.Cli.Tests
{
    /// <summary>
    /// A fake structured language model that returns the configured reply and counts its calls.
    /// </summary>
    internal sealed class FakeStructuredModel : IStructuredLanguageModel
    {
        private int calls;

        public FakeStructuredModel(string reply)
        {
            Reply = reply;
        }

        public int Calls => calls;
        public string Name => "fake-judge";
        public string Reply { get; }

        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(Reply);
        }

        public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(Reply);
        }
    }
}
