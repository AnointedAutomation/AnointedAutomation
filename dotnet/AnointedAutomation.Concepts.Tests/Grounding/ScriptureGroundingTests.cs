// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Concepts.Reasoning.Language.FreeText;
using AnointedAutomation.Concepts.ScriptureGrounding;
using AnointedAutomation.Concepts.Tests.Reasoning.Language;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.ScriptureGrounding
{
    public class ScriptureGroundingTests
    {
        private const string Greek = "test-greek";

        // Synthetic original-language fixture (not a real edition).
        private const string GreekJohn3_16 = "Οὕτως γὰρ ἠγάπησεν ὁ θεὸς τὸν κόσμον";

        // Public domain English fixture text after eBible engwebp. Not checked against the published edition, so it does not carry its name.
        private const string John3_16 = "For God so loved the world, that he gave his only born Son, that whoever believes in him should not perish, but have eternal life.";

        private const string Psalm14_1 = "The fool has said in his heart, \u201CThere is no God.\u201D They are corrupt. They have done abominable works. There is no one who does good.";

        private const string Web = "test-en";

        [Fact]
        public void Compose_WithoutProfile_IsByteIdenticalToToday()
        {
            ComposedPrompt free = FreeTextPromptComposer.Compose(new FreeTextQuestion("What is love?", AskMode.BibleAnswer));
            Assert.Equal(LanguageKit.Golden("freetext-what-is-love.txt"), free.Text);
            Assert.Equal("freetext-117ce54c700b6233", free.Id);

            ComposedPrompt query = PromptComposer.Compose(LanguageKit.AbortionViolatesLove());
            Assert.Equal(LanguageKit.Golden("prompt-abortion-violates-love.txt"), query.Text);
            Assert.Equal("prompt-3fc269faa5359a68", query.Id);
        }

        [Fact]
        public void Compose_WithProfile_PutsCreedAndRulesBeforeQuestion()
        {
            GroundingProfile profile = GroundingProfile.Current();
            FreeTextQuestion question = new FreeTextQuestion("What is love?", AskMode.BibleAnswer);
            ComposedPrompt free = FreeTextPromptComposer.Compose(question, profile);
            ComposedPrompt plain = FreeTextPromptComposer.Compose(question);

            int questionAt = free.Text.IndexOf("Question: ", StringComparison.Ordinal);
            Assert.True(free.Text.IndexOf("# Creed", StringComparison.Ordinal) < questionAt);
            foreach (string rule in GroundingRules.All)
            {
                int at = free.Text.IndexOf(rule, StringComparison.Ordinal);
                Assert.InRange(at, 0, questionAt);
            }

            Assert.EndsWith(plain.Text, free.Text, StringComparison.Ordinal);
            Assert.StartsWith("freetext-", free.Id, StringComparison.Ordinal);
            Assert.NotEqual(plain.Id, free.Id);

            ComposedPrompt query = PromptComposer.Compose(LanguageKit.AbortionViolatesLove(), profile);
            Assert.True(query.Text.IndexOf(GroundingRules.All[9], StringComparison.Ordinal) < query.Text.IndexOf("Question: does this assertion hold?", StringComparison.Ordinal));
            Assert.StartsWith(profile.ToCorePrompt(), query.Text, StringComparison.Ordinal);
            Assert.StartsWith("prompt-", query.Id, StringComparison.Ordinal);
        }

        [Fact]
        public void GroundedAnswer_NeverPromotesInterpretation()
        {
            GroundingProfile profile = GroundingProfile.Current();
            FreeTextAnswer answer = new FreeTextAnswer("God loved the world.", TruthValue.True, 1.0, new[] { ScriptureReference.Parse("John 3:16") }, Array.Empty<OriginalLanguageWord>(), "freetext-1", "fake");
            QuoteCheck verified = QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("John 3:16"), John3_16);

            GroundedAnswer grounded = new GroundedAnswer(answer, profile, new[] { verified }, Array.Empty<WordCheck>());

            Assert.Equal(QuoteStatus.Verified, grounded.QuoteChecks.Single().Status);
            Assert.Equal(VerificationStatus.Unverified, grounded.InterpretationStatus);
            Assert.Same(answer, grounded.Answer);
            Assert.Equal(profile.ContentHash, grounded.ProfileHash);
            Assert.Equal(profile.Id, grounded.ProfileId);
            Assert.Equal(profile.Version, grounded.ProfileVersion);
        }

        [Fact]
        public void Lists_AreReallyReadOnly()
        {
            Assert.Null(GroundingRules.All as string[]);
            Assert.Throws<NotSupportedException>(() => ((IList<string>)GroundingRules.All)[0] = "changed");
            Assert.Throws<NotSupportedException>(() => ((IList<string>)GroundingProfile.Current().Rules)[0] = "changed");
            FreeTextAnswer answer = new FreeTextAnswer("a", TruthValue.Unknown, 0.5, Array.Empty<ScriptureReference>(), Array.Empty<OriginalLanguageWord>(), "freetext-1", "fake");
            GroundedAnswer grounded = new GroundedAnswer(answer, GroundingProfile.Current(), Array.Empty<QuoteCheck>(), Array.Empty<WordCheck>());
            Assert.Throws<NotSupportedException>(() => ((IList<QuoteCheck>)grounded.QuoteChecks).Add(null!));
            Assert.Throws<NotSupportedException>(() => ((IList<WordCheck>)grounded.WordChecks).Add(null!));
            Assert.Throws<NotSupportedException>(() => ((IList<WordCheck>)WordVerifier.Verify(Corpus(), Greek, Array.Empty<OriginalLanguageWord>())).Add(null!));
        }

        [Fact]
        public void Profile_ContainsEveryRuleAndTheCreed()
        {
            GroundingProfile profile = GroundingProfile.Current();
            string full = profile.ToPrompt();
            string core = profile.ToCorePrompt();

            Assert.Equal(10, GroundingRules.All.Count);
            foreach (string rule in GroundingRules.All)
            {
                Assert.Contains(rule, full, StringComparison.Ordinal);
                Assert.Contains(rule, core, StringComparison.Ordinal);
            }

            Assert.EndsWith(Creed.ToPrompt(), full, StringComparison.Ordinal);
            Assert.Contains("## The gospel", core, StringComparison.Ordinal);
            Assert.Contains("## Decision rules", core, StringComparison.Ordinal);
            Assert.Contains("## Conscience charter", core, StringComparison.Ordinal);
            Assert.DoesNotContain("## Moral concepts", core, StringComparison.Ordinal);
            Assert.DoesNotContain("## Virtues", core, StringComparison.Ordinal);
            Assert.True(core.Length < full.Length);
        }

        [Fact]
        public void Profile_SameBuild_SameHash()
        {
            GroundingProfile first = GroundingProfile.Current();
            GroundingProfile second = GroundingProfile.Current();

            Assert.Equal(first.ContentHash, second.ContentHash);
            Assert.Equal("christian-creed", first.Id);
            Assert.Equal(Creed.ToJson(), first.CreedJson);
            string expected = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(first.CreedJson + "\n" + string.Join("\n", GroundingRules.All))));
            Assert.Equal(expected, first.ContentHash);
            Assert.Equal(typeof(Creed).Assembly.GetName().Version!.ToString(3), first.Version);
        }

        [Fact]
        public void Reasoners_NullProfile_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new FreeTextReasoner(new StructuredModel("{}"), null!));
            Assert.Throws<ArgumentNullException>(() => FreeTextPromptComposer.Compose(new FreeTextQuestion("x", AskMode.BibleAnswer), null!));
            Assert.Throws<ArgumentNullException>(() => PromptComposer.Compose(LanguageKit.AbortionViolatesLove(), null!));
        }

        [Fact]
        public async Task Reasoners_WithProfile_SendCorePrompt()
        {
            GroundingProfile profile = GroundingProfile.Current();
            StructuredModel structured = new StructuredModel("{\"answer\":\"Love is patient (1 Corinthians 13:4).\",\"verdict\":\"unknown\",\"confidence\":0.9,\"scripture\":[\"1 Corinthians 13:4\"],\"originalLanguageWords\":[]}");
            FreeTextAnswer answer = await new FreeTextReasoner(structured, profile).Ask(new FreeTextQuestion("What is love?", AskMode.BibleAnswer), CancellationToken.None);
            Assert.StartsWith(profile.ToCorePrompt(), structured.Prompts.Single(), StringComparison.Ordinal);
            Assert.Equal(FreeTextPromptComposer.Compose(new FreeTextQuestion("What is love?", AskMode.BibleAnswer), profile).Id, answer.PromptId);

            LanguageKit.FakeLanguageModel model = new LanguageKit.FakeLanguageModel(LanguageKit.Golden("reply-valid.json"));
            await new LanguageReasoner(model, TimeProvider.System, profile).Ask(LanguageKit.AbortionViolatesLove(), CancellationToken.None);
            Assert.StartsWith(profile.ToCorePrompt(), model.Prompts.Single(), StringComparison.Ordinal);
        }

        [Fact]
        public void Verify_BlankQuote_Throws()
        {
            Assert.Throws<ArgumentException>(() => QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("John 3:16"), " "));
            Assert.Throws<ArgumentException>(() => new CorpusVerse(Web, ScriptureReference.Parse("John 3:16-17"), "x"));
        }

        [Fact]
        public void Verify_ChangedWord_WordingMismatch()
        {
            QuoteCheck check = QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("John 3:16"), "For God so loved the world, that he gave his one and only Son");
            Assert.Equal(QuoteStatus.WordingMismatch, check.Status);
            Assert.Equal(John3_16, check.StoredText);
        }

        [Fact]
        public void Verify_Clause_ReturnsVerifiedPartialAndFullVerse()
        {
            QuoteCheck check = QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("Psalm 14:1"), "There is no God");

            Assert.Equal(QuoteStatus.VerifiedPartial, check.Status);
            Assert.Equal(Psalm14_1, check.StoredText);
        }

        [Fact]
        public void Verify_CurlyQuotes_AreStraightened()
        {
            QuoteCheck check = QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("Psalm 14:1"), "\"There is no God.\"");
            Assert.Equal(QuoteStatus.VerifiedPartial, check.Status);
        }

        [Fact]
        public void Verify_ExactText_Verified()
        {
            QuoteCheck check = QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("John 3:16"), "For  God so loved the world, that he gave his only born Son, that whoever believes in him should not perish, but have eternal life. ");

            Assert.Equal(QuoteStatus.Verified, check.Status);
            Assert.Equal(John3_16, check.StoredText);
            Assert.Equal("Public Domain", check.Edition!.License);
        }

        [Fact]
        public void Verify_John3_99_VerseNotFound()
        {
            QuoteCheck check = QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("John 3:99"), "For God so loved the world");
            Assert.Equal(QuoteStatus.VerseNotFound, check.Status);
            Assert.Null(check.StoredText);
        }

        [Fact]
        public void Verify_NasbNotLoaded_EditionUnavailable()
        {
            QuoteCheck check = QuoteVerifier.Verify(Corpus(), "NASB", ScriptureReference.Parse("John 3:16"), John3_16);

            Assert.Equal(QuoteStatus.EditionUnavailable, check.Status);
            Assert.Null(check.Edition);
            Assert.Null(check.StoredText);
        }

        [Fact]
        public void Verify_PartWord_WordingMismatch()
        {
            Assert.Equal(QuoteStatus.WordingMismatch, QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("John 3:16"), "or God so lov").Status);
            Assert.Equal(QuoteStatus.WordingMismatch, QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("John 3:16"), "for god so loved").Status);
        }

        [Fact]
        public void Verify_RangeWithMissingVerse_VerseNotFound()
        {
            Assert.Equal(QuoteStatus.VerseNotFound, QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("John 3:16-17"), "For God").Status);
        }

        [Fact]
        public void Verify_WrongEditionText_WordingMismatch()
        {
            QuoteCheck check = QuoteVerifier.Verify(Corpus(), Web, ScriptureReference.Parse("John 3:16"), "For God so loved the world, that he gave his only begotten Son");
            Assert.Equal(QuoteStatus.WordingMismatch, check.Status);
        }

        [Fact]
        public void Word_LemmaNotInVerse_Removed()
        {
            ScriptureReference john = ScriptureReference.Parse("John 3:16");
            OriginalLanguageWord theos = new OriginalLanguageWord(OriginalLanguage.Greek, "θεὸς", "theos", "God", john);
            OriginalLanguageWord logos = new OriginalLanguageWord(OriginalLanguage.Greek, "λόγος", "logos", "word", john);
            OriginalLanguageWord stripped = new OriginalLanguageWord(OriginalLanguage.Greek, "θεος", "theos", "God", john);
            OriginalLanguageWord badVerse = new OriginalLanguageWord(OriginalLanguage.Greek, "θεὸς", "theos", "God", ScriptureReference.Parse("John 3:99"));

            IReadOnlyList<WordCheck> checks = WordVerifier.Verify(Corpus(), Greek, new[] { theos, logos, stripped, badVerse });

            Assert.True(checks[0].Kept);
            Assert.Equal(QuoteStatus.WordingMismatch, checks[1].Status);
            Assert.False(checks[2].Kept);
            Assert.Equal(QuoteStatus.VerseNotFound, checks[3].Status);
            Assert.Equal(QuoteStatus.EditionUnavailable, WordVerifier.Verify(Corpus(), "missing", new[] { theos }).Single().Status);
        }

        private static FakeCorpus Corpus()
        {
            FakeCorpus corpus = new FakeCorpus();
            corpus.Editions.Add(new CorpusEdition(Web, "Public domain English test edition", "en", "Public Domain", "Public domain test fixture", "https://ebible.org/bible/details.php?id=engwebp", "test"));
            corpus.Editions.Add(new CorpusEdition(Greek, "Synthetic Greek fixture", "grc", "Test only", "Synthetic", "https://example.invalid/", "test"));
            corpus.Verses.Add(new CorpusVerse(Web, ScriptureReference.Parse("John 3:16"), John3_16));
            corpus.Verses.Add(new CorpusVerse(Web, ScriptureReference.Parse("Psalm 14:1"), Psalm14_1));
            corpus.Verses.Add(new CorpusVerse(Greek, ScriptureReference.Parse("John 3:16"), GreekJohn3_16));
            return corpus;
        }

        private sealed class FakeCorpus : IScriptureCorpus
        {
            public List<CorpusEdition> Editions { get; } = new List<CorpusEdition>();

            public List<CorpusVerse> Verses { get; } = new List<CorpusVerse>();

            public CorpusEdition? FindEdition(string code)
            {
                return Editions.FirstOrDefault(e => e.Code.Equals(code, StringComparison.Ordinal));
            }

            public IReadOnlyList<CorpusVerse> FindVerses(string code, ScriptureReference reference)
            {
                int last = reference.IsRange ? reference.EndVerse : reference.Verse;
                return Verses.Where(v => v.EditionCode.Equals(code, StringComparison.Ordinal)
                    && v.Reference.Book == reference.Book
                    && v.Reference.Chapter == reference.Chapter
                    && v.Reference.Verse >= reference.Verse
                    && v.Reference.Verse <= last).ToList();
            }
        }

        private sealed class StructuredModel : IStructuredLanguageModel
        {
            private readonly string reply;

            public StructuredModel(string reply)
            {
                this.reply = reply;
            }

            public string Name => LanguageKit.ModelName;

            public List<string> Prompts { get; } = new List<string>();

            public Task<string> Complete(string prompt, CancellationToken ct)
            {
                return Complete(prompt, FreeTextPromptComposer.ReplySchema, ct);
            }

            public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
            {
                Prompts.Add(prompt);
                return Task.FromResult(reply);
            }
        }
    }
}
