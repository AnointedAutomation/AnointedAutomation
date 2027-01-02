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
    internal sealed class ThrowingStructuredModel : IStructuredLanguageModel
    {
        private readonly Exception failure;

        public ThrowingStructuredModel(Exception failure)
        {
            this.failure = failure;
        }

        public string Name => "throwing-judge";

        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            return Task.FromException<string>(failure);
        }

        public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
        {
            return Task.FromException<string>(failure);
        }
    }
}
