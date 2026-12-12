// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    public class DetectorTests
    {
        /// <summary>Proves the email detector finds an address and reports its exact span.</summary>
        [Fact]
        public void EmailDetector_FindsAddressAndSpan()
        {
            EmailDetector detector = new EmailDetector(new EmailDetectorOptions(detectObfuscated: false));
            string text = "Write to mary@example.org today.";

            IReadOnlyList<RedactionMatch> matches = detector.Detect(text);

            Assert.Single(matches);
            Assert.Equal(DetectorIds.Email, matches[0].DetectorId);
            Assert.Equal(RedactionCategory.Email, matches[0].category);
            Assert.Equal("mary@example.org", matches[0].Value);
            Assert.Equal(text.IndexOf("mary@example.org", StringComparison.Ordinal), matches[0].start);
            Assert.Equal(16, matches[0].length);
        }

        /// <summary>Proves each detector rejects a null prompt instead of guessing.</summary>
        [Fact]
        public void Detect_NullText_ThrowsArgumentNullException()
        {
            EmailDetector email = new EmailDetector(new EmailDetectorOptions(detectObfuscated: false));
            PhoneDetector phone = new PhoneDetector();
            SsnDetector ssn = new SsnDetector(new SsnDetectorOptions(allowUndashed: false, useContextKeywords: true));

            Assert.Throws<ArgumentNullException>(() => email.Detect(null!));
            Assert.Throws<ArgumentNullException>(() => phone.Detect(null!));
            Assert.Throws<ArgumentNullException>(() => ssn.Detect(null!));
        }

        /// <summary>Proves the phone detector finds the common written forms and not a shorter number.</summary>
        [Fact]
        public void PhoneDetector_FindsCommonForms()
        {
            PhoneDetector detector = new PhoneDetector();

            Assert.Single(detector.Detect("Call (555) 234-5678."));
            Assert.Single(detector.Detect("Call 555-234-5678."));
            Assert.Single(detector.Detect("Call +1 555 234 5678."));
            Assert.Empty(detector.Detect("Call 555-1234."));
        }

        /// <summary>Proves the Social Security detector accepts an issued number and rejects each unissued group.</summary>
        [Fact]
        public void SocialSecurityDetector_AppliesTheIssuedRules()
        {
            SsnDetector detector = new SsnDetector(new SsnDetectorOptions(allowUndashed: false, useContextKeywords: true));

            Assert.Single(detector.Detect("SSN 123-45-6789."));
            Assert.Empty(detector.Detect("SSN 000-45-6789."));
            Assert.Empty(detector.Detect("SSN 666-45-6789."));
            Assert.Empty(detector.Detect("SSN 912-45-6789."));
            Assert.Empty(detector.Detect("SSN 123-00-6789."));
            Assert.Empty(detector.Detect("SSN 123-45-0000."));
        }

        /// <summary>Proves the name detector finds a gazetteer name in any case and a name after a title.
        /// </summary>
        [Fact]
        public void NameDetector_FindsGazetteerAndTitledNames()
        {
            NameDetector detector = new NameDetector(
                new string[] { "Mary Johnson" },
                detectCueNames: true,
                detectCapitalisedSequences: false);
            string text = "Pastor Anna Hale met mary johnson.";

            IReadOnlyList<RedactionMatch> matches = detector.Detect(text);

            Assert.Equal(2, matches.Count);
            Assert.Contains(matches, match => string.Equals(match.Value, "Anna Hale", StringComparison.Ordinal));
            Assert.Contains(matches, match => string.Equals(match.Value, "mary johnson", StringComparison.Ordinal));
            Assert.All(matches, match => Assert.Equal(RedactionCategory.PersonName, match.category));
        }

        /// <summary>Proves a name without a title or a gazetteer entry is not masked, so ordinary capitalized words survive.
        /// </summary>
        [Fact]
        public void NameDetector_LeavesBareNamesAlone()
        {
            NameDetector detector = new NameDetector(
                Array.Empty<string>(),
                detectCueNames: true,
                detectCapitalisedSequences: false);

            Assert.Empty(detector.Detect("Grace Church meets on Sunday."));
        }

        /// <summary>Proves the name detector rejects a blank gazetteer entry and a null gazetteer.</summary>
        [Fact]
        public void NameDetector_RejectsBlankGazetteerEntry()
        {
            Assert.Throws<ArgumentException>(() => new NameDetector(
                new string[] { "Mary Johnson", " " },
                detectCueNames: true,
                detectCapitalisedSequences: false));
            Assert.Throws<ArgumentNullException>(() => new NameDetector(
                null!,
                detectCueNames: true,
                detectCapitalisedSequences: false));
        }

        /// <summary>Proves the address detector finds a house number and street suffix.</summary>
        [Fact]
        public void AddressDetector_FindsStreetAddress()
        {
            AddressDetector detector = new AddressDetector();
            string text = "She lives at 12 Chapel Lane, Brookfield.";

            IReadOnlyList<RedactionMatch> matches = detector.Detect(text);

            Assert.Single(matches);
            Assert.Equal("12 Chapel Lane", matches[0].Value);
            Assert.Equal(RedactionCategory.StreetAddress, matches[0].category);
        }

        /// <summary>Proves the pastoral pack masks the whole sentence that holds the keyword, not only the keyword.</summary>
        [Fact]
        public void SensitiveCategoryDetector_MasksWholeSentence()
        {
            SensitiveCategoryDetector detector = new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes);
            string text = "We had a pastoral visit on Tuesday. The weather was fine.";

            IReadOnlyList<RedactionMatch> matches = detector.Detect(text);

            Assert.Single(matches);
            Assert.Equal("We had a pastoral visit on Tuesday.", matches[0].Value);
            Assert.Equal(RedactionCategory.PastoralNote, matches[0].category);
            Assert.Equal("pastoral-notes", matches[0].DetectorId);
        }

        /// <summary>Proves two keywords in one sentence give one match, so a sentence is masked once.</summary>
        [Fact]
        public void SensitiveCategoryDetector_DeduplicatesOneSentence()
        {
            SensitiveCategoryDetector detector = new SensitiveCategoryDetector(SensitiveCategoryPack.CounselingNotes);
            string text = "A counseling session and a therapy session were booked.";

            Assert.Single(detector.Detect(text));
        }

        /// <summary>
        /// Proves a stop inside a word does not end the sentence, so an address in a sensitive sentence stays inside the
        /// one span the mask covers instead of leaving the rest of the value in the prompt.
        /// </summary>
        [Fact]
        public void SensitiveCategoryDetector_DoesNotEndAtAStopInsideAWord()
        {
            SensitiveCategoryDetector detector = new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes);

            IReadOnlyList<RedactionMatch> matches = detector.Detect("Pastoral visit: mary@example.org asked for prayer. Next item.");

            RedactionMatch match = Assert.Single(matches);
            Assert.Equal("Pastoral visit: mary@example.org asked for prayer.", match.Value);
        }

        /// <summary>Proves a pack rejects a missing id, category or keyword.</summary>
        [Fact]
        public void SensitiveCategoryPack_ValidatesItsInputs()
        {
            Assert.Throws<ArgumentException>(() => new SensitiveCategoryPack(" ", RedactionCategory.PastoralNote, new string[] { "visit" }));
            Assert.Throws<ArgumentException>(() => new SensitiveCategoryPack("pack", RedactionCategory.None, new string[] { "visit" }));
            Assert.Throws<ArgumentException>(() => new SensitiveCategoryPack("pack", RedactionCategory.Custom, Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => new SensitiveCategoryPack("pack", RedactionCategory.Custom, new string[] { " " }));
        }

        /// <summary>Proves the default set covers every built-in category once and runs the name and address detectors.
        /// </summary>
        [Fact]
        public void BuiltInDetectors_CoverEveryCategoryOnce()
        {
            IReadOnlyList<IPiiDetector> detectors = BuiltInDetectors.All();

            Assert.Equal(7, detectors.Count);
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            Assert.All(detectors, detector => Assert.True(ids.Add(detector.Id)));
            Assert.Contains(detectors, detector => string.Equals(detector.Id, DetectorIds.Name, StringComparison.Ordinal));
            Assert.Contains(detectors, detector => string.Equals(detector.Id, DetectorIds.Address, StringComparison.Ordinal));
            Assert.DoesNotContain(detectors, detector => string.Equals(detector.Id, "name", StringComparison.Ordinal));
            Assert.DoesNotContain(detectors, detector => string.Equals(detector.Id, "address", StringComparison.Ordinal));
            Assert.Contains(detectors, detector => detector.category == RedactionCategory.Email);
            Assert.Contains(detectors, detector => detector.category == RedactionCategory.Phone);
            Assert.Contains(detectors, detector => detector.category == RedactionCategory.SocialSecurityNumber);
            Assert.Contains(detectors, detector => detector.category == RedactionCategory.PersonName);
            Assert.Contains(detectors, detector => detector.category == RedactionCategory.StreetAddress);
            Assert.Contains(detectors, detector => detector.category == RedactionCategory.PastoralNote);
            Assert.Contains(detectors, detector => detector.category == RedactionCategory.CounselingNote);
        }

        /// <summary>
        /// Proves the default detectors leave nine bare digits alone, so an order number or a ZIP+4 code is not masked
        /// as a Social Security number without the caller turning that form on.
        /// </summary>
        [Fact]
        public void BuiltInDetectors_LeaveBareNineDigitsAlone()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default());

            Assert.Empty(redactor.Redact("Order 123456789 shipped to ZIP 62704-1234.").Matches);
            Assert.Single(new PromptRedactor(TestGuards.Default()).Redact("SSN 123-45-6789 on file.").Matches);
        }

        /// <summary>Proves a match rejects a category of None, a negative start, a non-positive length and a wrong value length.</summary>
        [Fact]
        public void RedactionMatch_ValidatesItsSpan()
        {
            Assert.Throws<ArgumentException>(() => new RedactionMatch("email", RedactionCategory.None, 0, 5, "a@b.c"));
            Assert.Throws<ArgumentException>(() => new RedactionMatch("email", RedactionCategory.Email, -1, 5, "a@b.c"));
            Assert.Throws<ArgumentException>(() => new RedactionMatch("email", RedactionCategory.Email, 0, 0, "a@b.c"));
            Assert.Throws<ArgumentException>(() => new RedactionMatch("email", RedactionCategory.Email, 0, 5, "a@b.cc"));
            Assert.Throws<ArgumentException>(() => new RedactionMatch(" ", RedactionCategory.Email, 0, 5, "a@b.c"));
        }

        /// <summary>Proves the Social Security detector finds the spaced form and a bare number that follows an SSN cue.</summary>
        [Fact]
        public void SocialSecurityDetector_FindsSpacedAndCuedBareForms()
        {
            SsnDetector separated = new SsnDetector(new SsnDetectorOptions(allowUndashed: false, useContextKeywords: true));
            SsnDetector undashed = new SsnDetector(new SsnDetectorOptions(allowUndashed: true, useContextKeywords: true));

            Assert.Single(separated.Detect("SSN 123 45 6789."));
            Assert.Single(undashed.Detect("SSN: 123456789."));
            Assert.Single(undashed.Detect("Social Security number 123456789."));
            Assert.Empty(undashed.Detect("SSN 000 45 6789."));
            Assert.Empty(undashed.Detect("SSN 666456789."));
        }

        /// <summary>Proves a pack keyword must be a whole word, so a longer word that holds it is not masked.</summary>
        [Fact]
        public void SensitiveCategoryDetector_RequiresAWholeWord()
        {
            SensitiveCategoryPack pack = new SensitiveCategoryPack("notes", RedactionCategory.CounselingNote, new string[] { "confession" });
            SensitiveCategoryDetector detector = new SensitiveCategoryDetector(pack);

            Assert.Empty(detector.Detect("The confessional was quiet."));
            Assert.Empty(detector.Detect("A preconfession chat."));
            Assert.Single(detector.Detect("The confession was long."));
        }

        /// <summary>Proves a sentence below the pack's minHits is not masked and one at the threshold is.</summary>
        [Fact]
        public void SensitiveCategoryDetector_AppliesMinimumHits()
        {
            SensitiveCategoryPack pack = new SensitiveCategoryPack(
                "notes",
                RedactionCategory.CounselingNote,
                new string[] { "counseling session", "therapy session" },
                2,
                SensitiveContentAction.Mask);
            SensitiveCategoryDetector detector = new SensitiveCategoryDetector(pack);

            Assert.Empty(detector.Detect("We booked a counseling session."));
            Assert.Single(detector.Detect("We booked a counseling session and a therapy session."));
        }

        /// <summary>Proves a malformed pack names the pack and the field in its error.</summary>
        [Fact]
        public void SensitiveCategoryPack_NamesThePackAndFieldInAnError()
        {
            ArgumentException threshold = Assert.Throws<ArgumentException>(() => new SensitiveCategoryPack(
                "notes", RedactionCategory.CounselingNote, new string[] { "confession" }, 0, SensitiveContentAction.Mask));
            Assert.Contains("notes", threshold.Message);
            Assert.Contains("minHits", threshold.Message);

            ArgumentException action = Assert.Throws<ArgumentException>(() => new SensitiveCategoryPack(
                "notes", RedactionCategory.CounselingNote, new string[] { "confession" }, 1, SensitiveContentAction.None));
            Assert.Contains("notes", action.Message);
            Assert.Contains("action", action.Message);
        }
    }
}
