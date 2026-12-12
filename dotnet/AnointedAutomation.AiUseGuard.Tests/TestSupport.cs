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
    /// <summary>A clock that always gives the same instant, so a test can compare output byte for byte.</summary>
    internal sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        internal FixedTimeProvider()
            : this(TestGuards.Now)
        {
        }

        internal FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }

    /// <summary>A model that keeps the prompt it was given, so a test can prove the guard ran first.</summary>
    internal sealed class RecordingLanguageModel : ILanguageModel
    {
        internal RecordingLanguageModel(string name)
        {
            Name = name;
        }

        public string Name { get; }

        internal string Reply { get; set; } = "raw reply";

        internal string LastPrompt { get; private set; } = string.Empty;

        internal CancellationToken LastToken { get; private set; }

        internal int CallCount { get; private set; }

        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            LastPrompt = prompt;
            LastToken = ct;
            CallCount++;
            return Task.FromResult(Reply);
        }
    }

    /// <summary>A detector that reports a span outside any short prompt, to prove the guard rejects a broken detector.</summary>
    internal sealed class BrokenDetector : IDetector
    {
        public string Id { get { return "broken"; } }

        public RedactionCategory category { get { return RedactionCategory.Custom; } }

        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        public IReadOnlyList<Detection> Detect(string text)
        {
            return new Detection[] { new Detection(Id, category, 100, 2, "xx") };
        }
    }

    /// <summary>A detector for one fixed phrase, the way an application adds its own category.</summary>
    internal sealed class PhraseDetector : IDetector
    {
        private readonly string _phrase;

        internal PhraseDetector(string phrase)
        {
            _phrase = phrase;
        }

        public string Id { get { return "phrase"; } }

        public RedactionCategory category { get { return RedactionCategory.Custom; } }

        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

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

    /// <summary>The shared values and option builders of the tests.</summary>
    internal static class TestGuards
    {
        internal static readonly DateTimeOffset Now = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        internal static readonly byte[] AuditKey = new byte[]
        {
            0x00, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77,
            0x88, 0x99, 0xaa, 0xbb, 0xcc, 0xdd, 0xee, 0xff,
            0x01, 0x23, 0x45, 0x67, 0x89, 0xab, 0xcd, 0xef,
            0xfe, 0xdc, 0xba, 0x98, 0x76, 0x54, 0x32, 0x10
        };

        internal static RedactionOptions Options(IReadOnlyList<IDetector> detectors, MaskingKind style)
        {
            return new RedactionOptions(detectors, style);
        }

        internal static RedactionOptions Default()
        {
            return Options(BuiltInDetectors.All(), MaskingKind.Label);
        }

        /// <summary>
        /// A category detector for the phrase <c>pastoral visit</c> that masks its whole sentence, so the engine tests
        /// run one decided pack instead of the example packs' wider vocabulary.
        /// </summary>
        /// <returns>The detector.</returns>
        internal static CategoryDetector PastoralVisit()
        {
            return new CategoryDetector(CategoryPackLoader.FromJson(
                "{ \"category\": \"pastoral-care\", \"action\": \"mask-sentence\", \"phrases\": [\"pastoral visit\"], \"patterns\": [], \"minHits\": 1 }"));
        }
    }
}
