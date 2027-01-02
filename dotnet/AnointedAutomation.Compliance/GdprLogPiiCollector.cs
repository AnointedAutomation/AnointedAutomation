// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that log calls never write raw personal data, which would spread it beyond the systems that need it.
    /// </summary>
    internal sealed class GdprLogPiiCollector : GdprCollector
    {

        /// <summary>
        /// Matches an identifier chain such as <c>user.Email</c>, <c>request?.RemoteIp</c> or <c>ex.GetType().FullName</c>.
        /// </summary>
        private static readonly Regex IdentifierChainPattern = new Regex(
            @"[A-Za-z_][A-Za-z0-9_]*(?:\(\))?(?:\s*\??\.\s*[A-Za-z_][A-Za-z0-9_]*(?:\(\))?)*",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches a logging call, built from the markers in the embedded <c>Resources/logging-markers.json</c> data file.
        /// </summary>
        private static readonly Regex LogCallPattern = LoggingMarkers.LogCallPattern;

        /// <summary>
        /// Splits a member name into its words: camel-case humps, upper-case runs and digits.
        /// </summary>
        private static readonly Regex NameWordPattern = new Regex(
            @"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|[0-9]+",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The last words of an owner whose <c>FullName</c> member is a person's name. Elsewhere <c>x.FullName</c> is the
        /// .NET path or qualified name of a file, directory, type, assembly or collection namespace, not personal data.
        /// </summary>
        private static readonly string[] PersonOwnerWords =
        {
            "user", "customer", "member", "person", "contact", "recipient", "profile", "account", "buyer", "ticket", "employee",
            "patient", "student", "owner", "subscriber", "applicant", "sender", "signer"
        };

        /// <summary>
        /// The personal data names a logged value can end with, written as joined lower-case words. A value counts when the
        /// last words of its last member spell one of them: <c>user.Email</c>, <c>customerEmail</c>, <c>RemoteIp</c>,
        /// <c>ShippingAddress</c>; never <c>EmailSent</c>, <c>email.Length</c> or <c>Ship</c>.
        /// </summary>
        private static readonly string[] PiiNames =
        {
            "email", "emailaddress", "phone", "phonenumber", "ssn", "socialsecuritynumber", "dateofbirth", "dob", "fullname",
            "firstname", "lastname", "address", "ipaddress", "ip", "remoteip", "clientip", "passport", "iban", "nationalid"
        };

        /// <summary>
        /// Matches a call that hides the value before it is written, which is the compliant pattern: a pseudonymising,
        /// masking or hashing helper, or a project <c>*ForLog</c> helper that renders a value safe for the log.
        /// </summary>
        private static readonly Regex PseudonymisationPattern = new Regex(
            @"(pseudonym|redact|mask|hash|anonymi|tokeni|sha256|hmac|ForLog\b)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprLogPiiCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-LOG-PII";

        /// <summary>
        /// Reports every log call that carries a personal data word without hiding it first.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int total = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (!LogsPersonalData(line))
                    {
                        continue;
                    }

                    total++;
                    if (result.Findings.Count < MaxFindings)
                    {
                        result.Findings.Add(InFile(
                            file.Path,
                            i + 1,
                            FindingSeverity.High,
                            "A log call writes personal data without pseudonymising it first."));
                    }
                }
            }

            if (total > MaxFindings)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The scan stopped listing log calls after " + MaxFindings + "; " + (total - MaxFindings) + " more were found.",
                    null));
            }

            if (total > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            Pass(result, "No log call in the " + CountCodeFiles() + " source file(s) writes raw personal data.");
        }

        /// <summary>
        /// Tells whether a source line hands raw personal data to a log call. Only logged values count: the holes of an
        /// interpolated or structured message (<c>{email}</c>, <c>${user.email}</c>) and the code outside string literals
        /// from the log call to the end of the line (format arguments and concatenated values). A word inside the message
        /// text, such as "the alert email was not sent", is prose and never counts.
        /// </summary>
        /// <param name="line">The source line.</param>
        /// <returns>True when the line logs a personal data value without hiding it first.</returns>
        internal static bool LogsPersonalData(string line)
        {
            Match call = LogCallPattern.CheckedMatch(line);
            if (!call.Success || PseudonymisationPattern.CheckedIsMatch(line))
            {
                return false;
            }

            string values = LoggedValues(line.Substring(call.Index));
            foreach (Match chain in IdentifierChainPattern.ReadMatches(values))
            {
                int next = chain.Index + chain.Length;
                bool endsInCall = next < values.Length && values[next] == '(';
                if (IsPiiValue(chain.Value, endsInCall))
                {
                    return true;
                }
            }

            return false;
        }

        private static int CopyHole(string line, int index, StringBuilder values)
        {
            if (index + 1 < line.Length && line[index + 1] == '{')
            {
                return index + 2;
            }
            int close = line.IndexOf('}', index);
            int end = close < 0 ? line.Length : close;
            values.Append(' ').Append(line, index + 1, end - index - 1).Append(' ');
            return close < 0 ? line.Length : close + 1;
        }

        /// <summary>
        /// Copies the interpolation holes of one literal into the logged values and skips its prose.
        /// </summary>
        /// <param name="line">The source line.</param>
        /// <param name="index">The index of the opening quote.</param>
        /// <param name="verbatim">Whether the literal is verbatim, where a doubled quote is escaped and a backslash is not.</param>
        /// <param name="quote">The quote character of the literal.</param>
        /// <param name="values">The logged values to append to.</param>
        /// <returns>The index just past the closing quote, or the line length when the literal does not close.</returns>
        private static int CopyHolesAndSkipProse(string line, int index, bool verbatim, char quote, StringBuilder values)
        {
            index++;
            while (index < line.Length)
            {
                char current = line[index];
                if (!verbatim && current == '\\')
                {
                    index += 2;
                    continue;
                }

                if (current == quote)
                {
                    if (verbatim && Doubled(line, index, quote))
                    {
                        index += 2;
                        continue;
                    }

                    return index + 1;
                }

                if (current == '{')
                {
                    index = CopyHole(line, index, values);
                    continue;
                }

                if (current == '}' && Doubled(line, index, '}'))
                {
                    index += 2;
                    continue;
                }

                index++;
            }

            return index;
        }

        /// <summary>
        /// Counts the source files the control inspected.
        /// </summary>
        /// <returns>The number of source files.</returns>
        private int CountCodeFiles()
        {
            int count = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                count++;
            }

            return count;
        }

        private static bool Doubled(string line, int index, char value)
        {
            return index + 1 < line.Length && line[index + 1] == value;
        }

        /// <summary>
        /// Tells whether a member access is a <c>FullName</c> whose owner is not a person, such as
        /// <c>file.FullName</c> or <c>GetType().FullName</c>.
        /// </summary>
        /// <param name="words">The words of the last member.</param>
        /// <param name="ownerWords">The words of the member before it.</param>
        /// <returns>True when the value is a path or qualified name.</returns>
        private static bool IsNonPersonFullName(List<string> words, List<string> ownerWords)
        {
            if (words.Count != 2 || !string.Equals(words[0] + words[1], "fullname", StringComparison.Ordinal))
            {
                return false;
            }

            return ownerWords.All(ownerWord =>
                !PersonOwnerWords.Any(person => string.Equals(ownerWord, person, StringComparison.Ordinal)));
        }

        /// <summary>
        /// Tells whether one member of an identifier chain names personal data: its last words spell one of
        /// <see cref="PiiNames"/>, and it is not a <c>FullName</c> that is a path or a qualified name.
        /// </summary>
        /// <param name="members">The members of the chain.</param>
        /// <param name="index">The index of the member to read.</param>
        /// <returns>True when the member is personal data.</returns>
        private static bool IsPiiMember(string[] members, int index)
        {
            List<string> words = MemberWords(members[index]);
            if (index > 0 && IsNonPersonFullName(words, MemberWords(members[index - 1])))
            {
                return false;
            }

            StringBuilder suffixBuilder = new StringBuilder();
            for (int i = words.Count - 1; i >= 0; i--)
            {
                suffixBuilder.Insert(0, words[i]);
                string suffix = suffixBuilder.ToString();
                if (PiiNames.Any(name => string.Equals(suffix, name, StringComparison.Ordinal)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Tells whether an identifier chain names a personal data value: the last words of its last member spell one of
        /// <see cref="PiiNames"/>. When the chain ends in a method call, <c>user.Email.ToLower()</c>, the member the call is
        /// made on is read as well, so a transformed value is still the personal data it was.
        /// </summary>
        /// <param name="chain">The identifier chain, for example <c>user.Email</c>.</param>
        /// <param name="endsInCall">Whether the last member of the chain is the name of a method being called.</param>
        /// <returns>True when the value is personal data.</returns>
        private static bool IsPiiValue(string chain, bool endsInCall)
        {
            string[] members = chain.Split('.');
            int last = members.Length - 1;
            if (IsPiiMember(members, last))
            {
                return true;
            }

            return (endsInCall || members[last].EndsWith("()", StringComparison.Ordinal)) && last > 0 && IsPiiMember(members, last - 1);
        }

        /// <summary>
        /// Takes the logged values out of a line: every interpolation hole, which holds the value the message writes, and
        /// the code outside the literal text, which holds a format argument or a concatenated identifier. The prose of the
        /// message is left out, so the word <c>email</c> in a sentence such as "the alert email was NOT sent" is not a
        /// logged value.
        /// </summary>
        /// <param name="line">The source line.</param>
        /// <returns>The logged values, separated by spaces.</returns>
        private static string LoggedValues(string line)
        {
            StringBuilder values = new StringBuilder(line.Length);
            int index = 0;
            while (index < line.Length)
            {
                char current = line[index];
                if (current == '"' || current == '\'' || current == '`')
                {
                    bool verbatim = current == '"' && index > 0 && line[index - 1] == '@';
                    index = CopyHolesAndSkipProse(line, index, verbatim, current, values);
                    continue;
                }

                values.Append(current);
                index++;
            }

            return values.ToString();
        }

        /// <summary>
        /// Splits one member of an identifier chain into lower-case words.
        /// </summary>
        /// <param name="member">The member, for example <c>RemoteIp</c> or <c>GetType()</c>.</param>
        /// <returns>The words.</returns>
        private static List<string> MemberWords(string member)
        {
            List<string> words = new List<string>();
            foreach (Match word in NameWordPattern.ReadMatches(member))
            {
                words.Add(word.Value.ToLowerInvariant());
            }

            return words;
        }
    }
}
