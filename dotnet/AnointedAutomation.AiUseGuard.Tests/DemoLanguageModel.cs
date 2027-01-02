// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Guarding;
using AnointedAutomation.AiUseGuard.Policy;
using AnointedAutomation.AiUseGuard.Redaction;
using AnointedAutomation.Concepts.Reasoning.Language;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{

    /// <summary>
    /// A stand-in language model that records the prompt it received and echoes it back, so the decorator example can
    /// show that the model saw a masked prompt and that the reply is restored before the caller gets it.
    /// </summary>
    internal sealed class DemoLanguageModel : ILanguageModel
    {
        /// <summary>The name the decorator suffixes with <c>+aiuseguard</c>.</summary>
        public string Name { get { return "demo-model"; } }

        /// <summary>The prompt the guard sent, which is the masked prompt.</summary>
        internal string LastPrompt { get; private set; } = string.Empty;

        /// <summary>Records the prompt and echoes it.</summary>
        /// <param name="prompt">The masked prompt.</param>
        /// <param name="ct">Cancels the call.</param>
        /// <returns>The echo, which is the reply the caller restores.</returns>
        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            LastPrompt = prompt;
            return Task.FromResult("The guard sent: " + prompt);
        }
    }
}
