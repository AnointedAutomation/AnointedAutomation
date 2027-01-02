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

    /// <summary>A detector that reports a span outside any short prompt, to prove the guard rejects a broken detector.</summary>
    internal sealed class BrokenDetector : IDetector
    {

        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        public RedactionCategory category { get { return RedactionCategory.Custom; } }
        public string Id { get { return "broken"; } }

        public IReadOnlyList<Detection> Detect(string text)
        {
            return new Detection[] { new Detection(Id, category, 100, 2, "xx") };
        }
    }
}
