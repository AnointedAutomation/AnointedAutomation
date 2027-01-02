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

    /// <summary>A detector for one fixed phrase, the way an application adds its own category.</summary>
    internal sealed class PhraseDetector : IDetector
    {
        private readonly string _phrase;

        internal PhraseDetector(string phrase)
        {
            _phrase = phrase;
        }

        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        public RedactionCategory category { get { return RedactionCategory.Custom; } }

        public string Id { get { return "phrase"; } }

        public IReadOnlyList<Detection> Detect(string text)
        {
            List<Detection> matches = new List<Detection>();
            int index = text.IndexOf(_phrase, StringComparison.Ordinal);
            while (index >= 0)
            {
                matches.Add(new Detection(Id, category, index, _phrase.Length, _phrase));
                index = text.IndexOf(_phrase, index + _phrase.Length, StringComparison.Ordinal);
            }

            return matches.AsReadOnly();
        }
    }
}
