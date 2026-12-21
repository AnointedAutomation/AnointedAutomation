// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit;
using AnointedAutomation.GrantKit.Bank;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #873: the versioned answer bank, its tag search and its tag rename and merge.</summary>
    public class AnswerBankTests
    {

        /// <summary>Proves a version added after a rollback takes the highest number plus one and becomes latest.</summary>
        [Fact]
        public void AddVersionAfterRollback_CreatesNextNumber()
        {
            AnswerBank bank = NewBank();
            bank.Add("mission", "Mission", new List<string> { "mission" }, "One.", "AF", null);
            bank.AddVersion("mission", "Two.", "AF", null);
            bank.AddVersion("mission", "Three.", "AF", null);
            bank.Rollback("mission", 1);

            AnswerVersion added = bank.AddVersion("mission", "Four.", "AF", null);

            Assert.Equal(4, added.version);
            Assert.Equal(4, bank.Latest("mission").version);
            Assert.Equal("Four.", bank.Get("mission", 4).Text);
        }

        /// <summary>Proves a version counts its own words and keeps the note of where the wording was used.</summary>
        [Fact]
        public void AddVersion_CountsWordsAndKeepsNote()
        {
            AnswerBank bank = NewBank();
            bank.Add("need", "Need", new List<string> { "need" }, "One two three four.", "AF", null);

            AnswerVersion version = bank.AddVersion("need", "One two three.", "AF", "Example Trust, page 2");

            Assert.Equal(3, version.wordCount);
            Assert.Equal("Example Trust, page 2", version.UsedForNote);
        }
        /// <summary>Proves a new version leaves every earlier version retrievable, so no wording is ever lost.</summary>
        [Fact]
        public void AddVersion_KeepsEarlierVersionsRetrievable()
        {
            AnswerBank bank = NewBank();
            bank.Add("mission", "Mission", new List<string> { "mission" }, "We help people in need.", "AF", null);

            bank.AddVersion("mission", "We help neighbours in need.", "AF", "Example Trust");

            Assert.Equal("We help people in need.", bank.Get("mission", 1).Text);
            Assert.Equal("We help neighbours in need.", bank.Get("mission", 2).Text);
            Assert.Equal(2, bank.Latest("mission").version);
        }

        /// <summary>Proves a retired answer takes no new version until it is un-retired.</summary>
        [Fact]
        public void AddVersion_Retired_Throws()
        {
            AnswerBank bank = NewBank();
            bank.Add("mission", "Mission", new List<string> { "mission" }, "One.", "AF", null);
            bank.Retire("mission");

            Assert.Throws<InvalidOperationException>(() => bank.AddVersion("mission", "Two.", "AF", null));

            bank.Unretire("mission");
            bank.AddVersion("mission", "Two.", "AF", null);
            Assert.Equal(2, bank.Latest("mission").version);
        }

        /// <summary>Proves an id that is already in the bank cannot be added a second time.</summary>
        [Fact]
        public void Add_DuplicateId_Throws()
        {
            AnswerBank bank = NewBank();
            bank.Add("mission", "Mission", new List<string> { "mission" }, "One.", "AF", null);

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => bank.Add("mission", "Mission again", new List<string> { "mission" }, "Two.", "AF", null));

            Assert.Contains("mission", error.Message);
        }

        /// <summary>Proves tags are stored trimmed, lower-case, distinct and sorted.</summary>
        [Fact]
        public void Add_NormalizesTags()
        {
            AnswerBank bank = NewBank();

            Answer answer = bank.Add(
                "mission",
                "Mission",
                new List<string> { " Mission ", "MISSION", "Board" },
                "One.",
                "AF",
                null);

            Assert.Equal(new List<string> { "board", "mission" }, new List<string>(answer.Tags));
        }

        /// <summary>Proves All returns only the answers that carry every tag, in id order, and never a retired one.</summary>
        [Fact]
        public void FindByTags_All_ReturnsOnlyAnswersWithEveryTag()
        {
            AnswerBank bank = FourAnswers();

            IReadOnlyList<Answer> found = bank.FindByTags(new List<string> { "mission", "board" }, TagMatch.All);

            Assert.Equal(new List<string> { "a" }, Ids(found));
        }

        /// <summary>Proves Any returns the union of the answers that carry at least one tag, retired answers excluded.</summary>
        [Fact]
        public void FindByTags_Any_ReturnsUnion()
        {
            AnswerBank bank = FourAnswers();

            IReadOnlyList<Answer> found = bank.FindByTags(new List<string> { "mission", "outcomes" }, TagMatch.Any);

            Assert.Equal(new List<string> { "a", "b", "c" }, Ids(found));
        }

        /// <summary>Proves a tag query matches whatever case the caller wrote, because both sides are lower-case.</summary>
        [Fact]
        public void FindByTags_CaseInsensitive()
        {
            AnswerBank bank = FourAnswers();

            IReadOnlyList<Answer> found = bank.FindByTags(new List<string> { " MISSION " }, TagMatch.All);

            Assert.Equal(new List<string> { "a", "b" }, Ids(found));
        }

        /// <summary>Proves a tag search without tags or with the undetermined match is refused, not answered with all.</summary>
        [Fact]
        public void FindByTags_EmptyOrNone_Throws()
        {
            AnswerBank bank = FourAnswers();

            Assert.Throws<ArgumentException>(() => bank.FindByTags(new List<string>(), TagMatch.All));
            Assert.Throws<ArgumentException>(() => bank.FindByTags(new List<string> { "mission" }, TagMatch.None));
            Assert.Throws<ArgumentException>(() => bank.FindByTags(new List<string> { " " }, TagMatch.All));
        }

        /// <summary>Proves an id the bank does not hold is refused rather than answered with nothing.</summary>
        [Fact]
        public void Get_UnknownId_Throws()
        {
            AnswerBank bank = NewBank();

            Assert.Throws<KeyNotFoundException>(() => bank.Get("nothing", null));
        }

        /// <summary>Proves a version that does not exist is refused with the id and the number in the message.</summary>
        [Fact]
        public void Get_UnknownVersion_Throws()
        {
            AnswerBank bank = NewBank();
            bank.Add("mission", "Mission", new List<string> { "mission" }, "One.", "AF", null);

            KeyNotFoundException error = Assert.Throws<KeyNotFoundException>(() => bank.Get("mission", 2));

            Assert.Contains("mission", error.Message);
            Assert.Contains("2", error.Message);
        }

        /// <summary>Proves a merge removes the absorbed tag and keeps the target once, even when an answer had both.</summary>
        [Fact]
        public void MergeTags_DeduplicatesTarget()
        {
            AnswerBank bank = NewBank();
            bank.Add("both", "Both", new List<string> { "mission", "board" }, "One.", "AF", null);

            int changed = bank.MergeTags(new List<string> { "mission" }, "board");

            Assert.Equal(1, changed);
            Answer answer = bank.FindByTags(new List<string> { "board" }, TagMatch.All)[0];
            Assert.Equal(new List<string> { "board" }, new List<string>(answer.Tags));
        }

        /// <summary>Proves a rename replaces the old tag on every answer that has it and counts those answers.</summary>
        [Fact]
        public void RenameTag_ReturnsCountAndReplaces()
        {
            AnswerBank bank = FourAnswers();

            int changed = bank.RenameTag("Mission", "core");

            Assert.Equal(3, changed);
            Assert.Equal(new List<string> { "a", "b" }, Ids(bank.FindByTags(new List<string> { "core" }, TagMatch.All)));
            Assert.Empty(bank.FindByTags(new List<string> { "mission" }, TagMatch.All));
            Assert.Contains("core", bank.ToJson());
        }

        /// <summary>Proves a rename to the same tag is refused, because it cannot change anything.</summary>
        [Fact]
        public void RenameTag_SameTag_Throws()
        {
            AnswerBank bank = FourAnswers();

            Assert.Throws<ArgumentException>(() => bank.RenameTag("mission", "MISSION"));
        }

        /// <summary>Proves retiring takes an answer out of the tag search and un-retiring brings it back.</summary>
        [Fact]
        public void Retire_ThenUnretire_ReturnsToSearch()
        {
            AnswerBank bank = NewBank();
            bank.Add("mission", "Mission", new List<string> { "mission" }, "One.", "AF", null);

            bank.Retire("mission");
            Assert.Empty(bank.FindByTags(new List<string> { "mission" }, TagMatch.All));
            Assert.True(bank.Get("mission", null) != null);

            bank.Unretire("mission");
            Assert.Single(bank.FindByTags(new List<string> { "mission" }, TagMatch.All));
        }

        /// <summary>Proves a rollback makes an earlier version latest without deleting the later ones.</summary>
        [Fact]
        public void Rollback_MakesEarlierLatest_HistoryKept()
        {
            AnswerBank bank = NewBank();
            bank.Add("need", "Need", new List<string> { "need" }, "First.", "AF", null);
            bank.AddVersion("need", "Second.", "AF", null);
            bank.AddVersion("need", "Third.", "AF", null);

            Answer rolled = bank.Rollback("need", 1);

            Assert.Equal(1, rolled.latestVersion);
            Assert.Equal("First.", bank.Latest("need").Text);
            Assert.Equal(3, rolled.Versions.Count);
            Assert.Equal("Third.", bank.Get("need", 3).Text);
        }

        /// <summary>Proves a rollback to the current or a later version is refused, so it can only go back.</summary>
        [Fact]
        public void Rollback_ToCurrentOrHigher_Throws()
        {
            AnswerBank bank = NewBank();
            bank.Add("mission", "Mission", new List<string> { "mission" }, "One.", "AF", null);
            bank.AddVersion("mission", "Two.", "AF", null);

            Assert.Throws<ArgumentException>(() => bank.Rollback("mission", 2));
            Assert.Throws<ArgumentException>(() => bank.Rollback("mission", 3));
            Assert.Throws<ArgumentException>(() => bank.Rollback("mission", 0));
        }

        private static AnswerBank FourAnswers()
        {
            AnswerBank bank = NewBank();
            bank.Add("a", "Mission and board", new List<string> { "mission", "board" }, "One.", "AF", null);
            bank.Add("b", "Mission", new List<string> { "mission" }, "Two.", "AF", null);
            bank.Add("c", "Outcomes", new List<string> { "outcomes" }, "Three.", "AF", null);
            bank.Add("d", "Old mission", new List<string> { "mission" }, "Four.", "AF", null);
            bank.Retire("d");
            return bank;
        }

        private static IReadOnlyList<string> Ids(IReadOnlyList<Answer> answers)
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < answers.Count; i++)
            {
                ids.Add(answers[i].Id);
            }
            return ids;
        }

        private static AnswerBank NewBank()
        {
            return new AnswerBank(
                new InMemoryAnswerBankStore(),
                new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)));
        }
    }
}
