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
    internal sealed class FixedClock : TimeProvider
    {
        private readonly DateTimeOffset _now;

        internal FixedClock(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }

    /// <summary>A sink that keeps the entries it receives, so a test can inspect them.</summary>
    internal sealed class RecordingAuditSink : IRedactionAuditSink
    {
        private readonly List<RedactionAuditEntry> _entries = new List<RedactionAuditEntry>();

        internal IReadOnlyList<RedactionAuditEntry> Entries { get { return _entries.AsReadOnly(); } }

        public void Write(RedactionAuditEntry entry)
        {
            _entries.Add(entry);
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
            LastPrompt = prompt;
            LastToken = ct;
            CallCount++;
            return Task.FromResult(Reply);
        }
    }

    /// <summary>A detector that reports a span outside any short prompt, to prove the guard rejects a broken detector.</summary>
    internal sealed class BrokenDetector : IPiiDetector
    {
        public string Id { get { return "broken"; } }

        public RedactionCategory category { get { return RedactionCategory.Custom; } }

        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        public IReadOnlyList<RedactionMatch> Detect(string text)
        {
            return new RedactionMatch[] { new RedactionMatch(Id, category, 100, 2, "xx") };
        }
    }

    /// <summary>A detector for one fixed phrase, the way an application adds its own category.</summary>
    internal sealed class PhraseDetector : IPiiDetector
    {
        private readonly string _phrase;

        internal PhraseDetector(string phrase)
        {
            _phrase = phrase;
        }

        public string Id { get { return "phrase"; } }

        public RedactionCategory category { get { return RedactionCategory.Custom; } }

        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        public IReadOnlyList<RedactionMatch> Detect(string text)
        {
            List<RedactionMatch> matches = new List<RedactionMatch>();
            int index = text.IndexOf(_phrase, StringComparison.Ordinal);
            while (index >= 0)
            {
                matches.Add(new RedactionMatch(Id, category, index, _phrase.Length, _phrase));
                index = text.IndexOf(_phrase, index + _phrase.Length, StringComparison.Ordinal);
            }

            return matches.AsReadOnly();
        }
    }

    /// <summary>The shared values and option builders of the tests.</summary>
    internal static class TestGuards
    {
        internal static readonly DateTimeOffset Now = new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

        internal static RedactionOptions Options(IReadOnlyList<IPiiDetector> detectors, RedactionMaskStyle style, string salt)
        {
            return new RedactionOptions(detectors, style, salt, new FixedClock(Now), Array.Empty<IRedactionAuditSink>());
        }

        internal static RedactionOptions Default(string salt)
        {
            return Options(BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel, salt);
        }
    }
}
