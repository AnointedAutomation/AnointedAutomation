// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;

namespace AnointedAutomation.AiUseGuard.Tests.Matrix
{
    /// <summary>
    /// The shared fixtures of the cross-detector matrix: one row per prompt, the categories the detectors should report
    /// for it and a note that says why. A row the heuristics are known to miss carries no expected category and a note
    /// that starts <c>Known miss:</c>, and the README limits section repeats every such note word for word, so the
    /// documented limits cannot drift away from the tested ones. Every other row expects at least one category. The data
    /// is fictional and generic; no real person, organization or number is in the list.
    /// </summary>
    public static class DetectorMatrixFixtures
    {
        /// <summary>The matrix rows as <c>(text, expectedCategories, note)</c> triples.</summary>
        public static IEnumerable<object[]> Rows
        {
            get
            {
                List<object[]> rows = new List<object[]>();

                rows.Add(Email("Write to anna@example.org about the meeting.", "A plain address at 0.95."));
                rows.Add(Email("Her address is pat.lee+news@mail.example.co.uk.", "A tagged local part and a two-label domain."));
                rows.Add(Email("Reach the intake desk at office@163.com.", "A domain label that starts with a digit."));
                rows.Add(Email("Mail jane@firma.md for the volunteer form.", "A live country ending that is also a file ending stays an address."));
                rows.Add(Email("Send your notes to kim [at] example [dot] com before Friday.", "The obfuscated form at 0.70, because the matrix turns that option on."));
                rows.Add(Email("The bulletin lists welcome@example.church.", "A long top-level domain."));
                rows.Add(Email("Forward it a.b_c%x@sub.domain.example.", "A percent, an underscore and a dot in the local part."));
                rows.Add(Email("Ask r2d2@droid.example.net for the door code.", "Digits in the local part."));

                rows.Add(Phone("Call (555) 234-5678 before noon.", "A parenthesised area code."));
                rows.Add(Phone("Call 555-234-5678 before noon.", "Hyphens as both separators."));
                rows.Add(Phone("Call 555.234.5678 before noon.", "Dots as both separators."));
                rows.Add(Phone("Call +1 555 234 5678 before noon.", "A country code and spaces."));
                rows.Add(Phone("Ring the parish line on +442071838750.", "An E.164 number at 0.90."));
                rows.Add(Phone("Text 212-555-0100 if you are late.", "A second area code."));
                rows.Add(Phone("Phone: 415 555 0111.", "Spaces after a label."));
                rows.Add(Phone("Call (212) 555-0199, then (212) 555-0100.", "Two numbers in one sentence."));
                rows.Add(Phone("Ring 555-234-5678 about the prayer request and the choir.", "One category phrase is below the pack threshold, so only the number is masked."));

                rows.Add(Ssn("Record the number 123-45-6789 in the file.", "The dashed form at 0.90."));
                rows.Add(Ssn("Her card shows 219-09-9999 today.", "A second issued area."));
                rows.Add(Ssn("The form reads 555 44 9876 on the second line.", "The spaced form at 0.85."));
                rows.Add(Ssn("SSN 078-05-1120 was filed.", "A cue raises the confidence."));
                rows.Add(Ssn("Do not read 001-01-0001 aloud.", "An area with a leading zero is still issued."));

                rows.Add(Name("Pastor Anna Hale asked for prayer.", "A name after a role cue at 0.80."));
                rows.Add(Name("Dr. Kim will visit on Thursday.", "A title cue and one name token."));
                rows.Add(Name("Rev. Thomas Reed opened the service.", "A title cue and two name tokens."));
                rows.Add(Name("Ask Deacon Ruth for the key.", "A role cue with one token."));
                rows.Add(Name("Mary Okafor leads the choir.", "A gazetteer name at 0.95."));
                rows.Add(Name("Send it to mary okafor today.", "The gazetteer ignores case."));
                rows.Add(Name("The note from John Mills arrived.", "The second gazetteer entry."));

                rows.Add(Address("She lives at 123 Main St Apt 4, Springfield, IL 62704.", "A street with a unit, a city, a state and a ZIP."));
                rows.Add(Address("Mail it to PO Box 12.", "A PO box at 0.90."));
                rows.Add(Address("The office moved to 45 Oak Avenue.", "A full suffix word."));
                rows.Add(Address("Send the form to 9 Elm Rd, Dayton, OH 45402.", "A one-digit house number and a ZIP."));
                rows.Add(Address("Deliver to 1600 Pennsylvania Ave NW.", "A direction after the suffix stays outside the match."));
                rows.Add(Address("Our depot is at 77 Cedar Boulevard, Suite 200.", "A suite is part of the match."));
                rows.Add(Address("Write to P.O. Box 99 for donations.", "The dotted PO box form."));

                rows.Add(Pastoral("Prayer request: the family asked about grief counseling.", "Two pack phrases in one sentence."));
                rows.Add(Pastoral("She shared a confession about her addiction in the session.", "A confession and an addiction."));
                rows.Add(Pastoral("He asked for marriage counseling after the affair.", "A two-word phrase and a one-word phrase."));
                rows.Add(Pastoral("The divorce and the grief hit the family at once.", "Two one-word phrases."));
                rows.Add(Pastoral("They discussed abuse and suicidal thoughts.", "The two hardest phrases of the pack."));
                rows.Add(Pastoral("A counseling session covered the addiction.", "A two-word phrase counts once, so the second phrase decides."));

                rows.Add(Medical("The diagnosis led to a prescription that day.", "Two medical phrases report the custom category."));
                rows.Add(Medical("Her chemotherapy followed the surgery.", "Two treatment words."));
                rows.Add(Medical("The medication helped the mental health review.", "A two-word phrase and a one-word phrase."));
                rows.Add(Medical("Pregnancy and HIV were both discussed.", "A short acronym counts as a whole word."));
                rows.Add(Medical("The chart notes the diagnosis and the medication.", "Two one-word medical phrases."));

                rows.Add(Both("Email Dr. Kim at kim@example.org about the retreat.", RedactionCategory.Email, RedactionCategory.PersonName, "Two detectors in one sentence."));
                rows.Add(Both("Call 555-234-5678 or write to PO Box 12.", RedactionCategory.Phone, RedactionCategory.StreetAddress, "A number and a PO box."));
                rows.Add(Both("Pastor Anna Hale lives at 123 Main St, Springfield, IL 62704.", RedactionCategory.PersonName, RedactionCategory.StreetAddress, "A name cue and an address."));
                rows.Add(Both("SSN 123-45-6789 and call 555-234-5678.", RedactionCategory.Phone, RedactionCategory.SocialSecurityNumber, "A number and a Social Security number."));
                rows.Add(Both("Dr. Kim filed 219-09-9999 on Monday.", RedactionCategory.PersonName, RedactionCategory.SocialSecurityNumber, "A title and a Social Security number."));
                rows.Add(Both("Email the office at office@example.org, then call 555-234-5678.", RedactionCategory.Email, RedactionCategory.Phone, "An address and a number."));
                rows.Add(Both("Sister Grace Lee leads the choir at 45 Oak Avenue.", RedactionCategory.PersonName, RedactionCategory.StreetAddress, "A role cue and a street."));
                rows.Add(Both("Father Michael will call (555) 234-5678.", RedactionCategory.PersonName, RedactionCategory.Phone, "A role cue and a number."));

                rows.Add(Pastoral("Write to anna@example.org about the confession and the addiction.", "The masked sentence covers the address inside it."));
                rows.Add(Custom("PO Box 12 receives the diagnosis and the prescription.", "The masked sentence covers the PO box inside it."));
                rows.Add(Custom("The office at 45 Oak Avenue handled the medication and the chemotherapy requests.", "The masked sentence covers the street address."));
                rows.Add(Custom("Ms. Ada Nwosu wrote about the diagnosis and the surgery.", "The masked sentence covers the name inside it."));
                rows.Add(Pastoral("The office at 77 Cedar Boulevard, Suite 200 handles the grief and the divorce notes.", "The masked sentence covers the suite address."));

                rows.Add(KnownMiss(
                    "jordan lee asked for the newsletter.",
                    "Known miss: a name in lower case that is not in the gazetteer is not found, because only a title cue or the gazetteer reports a name."));
                rows.Add(KnownMiss(
                    "The parish postcode is SW1A 2AA.",
                    "Known miss: a UK postcode is not a US address, so it is not masked."));
                rows.Add(KnownMiss(
                    "Call five five five, two three four, five six seven eight.",
                    "Known miss: a phone number written in words has no digits, so it is not masked."));
                rows.Add(KnownMiss(
                    "The form shows SSN 123-45-\n6789 on one line.",
                    "Known miss: a Social Security number split over a line break is not joined, so it is not masked."));

                return rows;
            }
        }

        /// <summary>Builds a row that expects exactly one category.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="category">The one category the detectors should report.</param>
        /// <param name="note">Why the row expects that category.</param>
        /// <returns>The row.</returns>
        private static object[] Row(string text, RedactionCategory category, string note)
        {
            return new object[] { text, new RedactionCategory[] { category }, note };
        }

        /// <summary>Builds a row that expects one email address.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="note">Why the row expects an address.</param>
        /// <returns>The row.</returns>
        private static object[] Email(string text, string note)
        {
            return Row(text, RedactionCategory.Email, note);
        }

        /// <summary>Builds a row that expects one phone number.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="note">Why the row expects a number.</param>
        /// <returns>The row.</returns>
        private static object[] Phone(string text, string note)
        {
            return Row(text, RedactionCategory.Phone, note);
        }

        /// <summary>Builds a row that expects one Social Security number.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="note">Why the row expects a number.</param>
        /// <returns>The row.</returns>
        private static object[] Ssn(string text, string note)
        {
            return Row(text, RedactionCategory.SocialSecurityNumber, note);
        }

        /// <summary>Builds a row that expects one person name.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="note">Why the row expects a name.</param>
        /// <returns>The row.</returns>
        private static object[] Name(string text, string note)
        {
            return Row(text, RedactionCategory.PersonName, note);
        }

        /// <summary>Builds a row that expects one street address.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="note">Why the row expects an address.</param>
        /// <returns>The row.</returns>
        private static object[] Address(string text, string note)
        {
            return Row(text, RedactionCategory.StreetAddress, note);
        }

        /// <summary>Builds a row that expects one pastoral sentence.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="note">Why the row expects a pastoral note.</param>
        /// <returns>The row.</returns>
        private static object[] Pastoral(string text, string note)
        {
            return Row(text, RedactionCategory.PastoralNote, note);
        }

        /// <summary>Builds a row that expects one custom-category sentence.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="note">Why the row expects a custom category.</param>
        /// <returns>The row.</returns>
        private static object[] Medical(string text, string note)
        {
            return Row(text, RedactionCategory.Custom, note);
        }

        /// <summary>Builds a row that expects exactly two categories.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="first">The first expected category.</param>
        /// <param name="second">The second expected category.</param>
        /// <param name="note">Why the row expects both categories.</param>
        /// <returns>The row.</returns>
        private static object[] Both(
            string text,
            RedactionCategory first,
            RedactionCategory second,
            string note)
        {
            return new object[] { text, new RedactionCategory[] { first, second }, note };
        }

        /// <summary>Builds a row that expects the custom category for the medical example pack.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="note">Why the row expects a custom category.</param>
        /// <returns>The row.</returns>
        private static object[] Custom(string text, string note)
        {
            return Row(text, RedactionCategory.Custom, note);
        }

        /// <summary>Builds a row the heuristics are known to miss, so it expects no category.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="note">The note, which starts <c>Known miss:</c> and is repeated in the README.</param>
        /// <returns>The row.</returns>
        private static object[] KnownMiss(string text, string note)
        {
            return new object[] { text, new RedactionCategory[0], note };
        }
    }
}
