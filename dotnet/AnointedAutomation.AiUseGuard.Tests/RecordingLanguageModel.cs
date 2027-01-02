// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.AiUseGuard.Tests
{

    /// <summary>A model that keeps the prompt it was given, so a test can prove the guard ran first.</summary>
    internal sealed class RecordingLanguageModel : ILanguageModel
    {
        internal RecordingLanguageModel(string name)
        {
            Name = name;
        }

        public string Name { get; }

        internal int CallCount { get; private set; }

        internal string LastPrompt { get; private set; } = string.Empty;

        internal CancellationToken LastToken { get; private set; }

        internal string Reply { get; set; } = "raw reply";

        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            LastPrompt = prompt;
            LastToken = ct;
            CallCount++;
            return Task.FromResult(Reply);
        }
    }
}
