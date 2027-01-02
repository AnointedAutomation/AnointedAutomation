// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.SEO.WellKnown
{

    /// <summary>
    /// A <c>/.well-known/security.txt</c> file (RFC 9116), built by <see cref="SecurityTxtBuilder"/>. Field names and
    /// rules come from RFC 9116 sections 2.4 and 2.5.
    /// </summary>
    public sealed class SecurityTxt
    {
        /// <summary>
        /// The strict RFC 3339 shape with an offset or <c>Z</c>: a date-time with no offset fails the match, so the
        /// result never depends on the host time zone.
        /// </summary>
        private static readonly Regex Rfc3339 = new Regex(
            "^\\d{4}-\\d{2}-\\d{2}T\\d{2}:\\d{2}:\\d{2}(?:\\.\\d{1,7})?(?:Z|[+-]\\d{2}:\\d{2})$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

        /// <summary>The RFC 3339 forms <see cref="Rfc3339"/> allows, with whole seconds or up to seven fractional digits.</summary>
        private static readonly string[] Rfc3339Formats = new string[]
        {
            "yyyy-MM-dd'T'HH:mm:ssK",
            "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"
        };

        private readonly List<string> _acknowledgments;
        private readonly List<string> _canonicals;
        private readonly List<string> _comments;
        private readonly List<string> _contacts;
        private readonly List<string> _encryptions;
        private readonly List<string> _hirings;
        private readonly List<string> _policies;
        private readonly string[] _preferredLanguages;

        /// <summary>Creates the file. The builder is the public way in, so the required fields are always present.</summary>
        /// <param name="builder">The builder whose fields have been validated.</param>
        internal SecurityTxt(SecurityTxtBuilder builder)
        {
            _contacts = new List<string>(builder.Contacts);
            expires = builder.Expires ?? throw new InvalidOperationException("A security.txt file needs exactly one Expires (RFC 9116 section 2.5.5).");
            _encryptions = new List<string>(builder.Encryptions);
            _acknowledgments = new List<string>(builder.Acknowledgments);
            _preferredLanguages = new string[builder.PreferredLanguages.Count];
            for (int i = 0; i < builder.PreferredLanguages.Count; i++)
            {
                _preferredLanguages[i] = builder.PreferredLanguages[i];
            }
            _canonicals = new List<string>(builder.Canonicals);
            _policies = new List<string>(builder.Policies);
            _hirings = new List<string>(builder.Hirings);
            _comments = new List<string>(builder.Comments);
        }

        /// <summary>The Acknowledgments values (RFC 9116 section 2.5.3).</summary>
        public IReadOnlyList<string> Acknowledgments { get { return _acknowledgments; } }

        /// <summary>The Canonical values (RFC 9116 section 2.5.4).</summary>
        public IReadOnlyList<string> Canonicals { get { return _canonicals; } }

        /// <summary>The comment lines, without the leading <c>#</c>.</summary>
        public IReadOnlyList<string> Comments { get { return _comments; } }

        /// <summary>The Contact values (RFC 9116 section 2.5.1), in the order added.</summary>
        public IReadOnlyList<string> Contacts { get { return _contacts; } }

        /// <summary>The Encryption values (RFC 9116 section 2.5.2).</summary>
        public IReadOnlyList<string> Encryptions { get { return _encryptions; } }

        /// <summary>The Expires date-time (RFC 9116 section 2.5.5), written in UTC.</summary>
        public DateTimeOffset expires { get; }

        /// <summary>The Hiring values (RFC 9116 section 2.5.7).</summary>
        public IReadOnlyList<string> Hirings { get { return _hirings; } }

        /// <summary>The Policy values (RFC 9116 section 2.5.6).</summary>
        public IReadOnlyList<string> Policies { get { return _policies; } }

        /// <summary>The Preferred-Languages tags (RFC 9116 section 2.5.8), or an empty list when the field is absent.</summary>
        public IReadOnlyList<string> PreferredLanguages { get { return _preferredLanguages; } }

        /// <summary>
        /// Renders the file: comments first, then Contact, Expires, Encryption, Acknowledgments, Preferred-Languages,
        /// Canonical, Policy and Hiring, one <c>Field: value</c> per line, LF line endings and a trailing LF.
        /// </summary>
        /// <returns>The file text.</returns>
        public string ToText()
        {
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < _comments.Count; i++)
            {
                text.Append("# ").Append(_comments[i]).Append('\n');
            }

            AppendAll(text, "Contact", _contacts);
            text.Append("Expires: ")
                .Append(expires.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture))
                .Append('\n');
            AppendAll(text, "Encryption", _encryptions);
            AppendAll(text, "Acknowledgments", _acknowledgments);
            if (_preferredLanguages.Length > 0)
            {
                text.Append("Preferred-Languages: ")
                    .Append(string.Join(", ", _preferredLanguages))
                    .Append('\n');
            }

            AppendAll(text, "Canonical", _canonicals);
            AppendAll(text, "Policy", _policies);
            AppendAll(text, "Hiring", _hirings);
            return text.ToString();
        }

        /// <summary>
        /// Checks this file against RFC 9116 with <see cref="Validate(string, DateTimeOffset)"/>, using the text it would
        /// serve.
        /// </summary>
        /// <param name="now">The moment to judge Expires against.</param>
        /// <returns>The findings as a report.</returns>
        public SeoReport Validate(DateTimeOffset now)
        {
            return Validate(ToText(), now);
        }

        /// <summary>
        /// Checks a security.txt file, for example one read from a site. It never throws: every problem is a finding with
        /// a stable code. Field names are compared without regard to case, and unknown fields are ignored, as RFC 9116
        /// section 2.4 asks of a parser.
        /// </summary>
        /// <param name="text">The file text, with LF or CRLF line endings.</param>
        /// <param name="now">The moment to judge Expires against.</param>
        /// <returns>The findings as a report.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public static SeoReport Validate(string text, DateTimeOffset now)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            SeoReport report = new SeoReport();
            string[] lines = text.Split('\n');
            int contactCount = 0;
            List<string> expiresValues = new List<string>();
            int preferredLanguagesCount = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                string trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                int colon = trimmed.IndexOf(':');
                if (colon <= 0)
                {
                    continue;
                }

                string name = trimmed.Substring(0, colon).Trim();
                string value = trimmed.Substring(colon + 1).Trim();
                if (string.Equals(name, "Contact", StringComparison.OrdinalIgnoreCase))
                {
                    contactCount++;
                    if (!IsContactUri(value))
                    {
                        report.Add(InsecureUri("Contact", value));
                    }
                }
                else if (string.Equals(name, "Expires", StringComparison.OrdinalIgnoreCase))
                {
                    expiresValues.Add(value);
                }
                else if (string.Equals(name, "Preferred-Languages", StringComparison.OrdinalIgnoreCase))
                {
                    preferredLanguagesCount++;
                }
                else
                {
                    CheckOptionalWebUri(report, name, value);
                }
            }

            ReportSummary(report, contactCount, expiresValues, preferredLanguagesCount, now);
            return report;
        }

        /// <summary>Appends one repeatable field, one line per value.</summary>
        /// <param name="text">The text being built.</param>
        /// <param name="field">The field name.</param>
        /// <param name="values">The values, in order.</param>
        private static void AppendAll(StringBuilder text, string field, IReadOnlyList<string> values)
        {
            for (int i = 0; i < values.Count; i++)
            {
                text.Append(field).Append(": ").Append(values[i]).Append('\n');
            }
        }

        /// <summary>Checks the single Expires value (RFC 9116 section 2.5.5): readable, not past, and not over a year out.</summary>
        /// <param name="report">The report to fill.</param>
        /// <param name="value">The Expires text.</param>
        /// <param name="now">The moment to judge it against.</param>
        private static void CheckExpires(SeoReport report, string value, DateTimeOffset now)
        {
            DateTimeOffset expires = default;
            bool parsed = Rfc3339.IsMatch(value) && DateTimeOffset.TryParseExact(
                value,
                Rfc3339Formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out expires);
            if (!parsed)
            {
                report.Add(new SeoFinding(
                    "wellknown.security.expires-unparseable",
                    SeoSeverity.Error,
                    "Expires must be an RFC 3339 date-time such as 2027-01-01T00:00:00Z, but it is '" + value + "'.",
                    WellKnownPaths.SecurityTxt));
                return;
            }

            if (expires <= now)
            {
                report.Add(new SeoFinding(
                    "wellknown.security.expired",
                    SeoSeverity.Error,
                    "Expires is in the past, so the file is no longer valid: " + value + ".",
                    WellKnownPaths.SecurityTxt));
            }
            else if (expires > now.AddDays(365))
            {
                report.Add(new SeoFinding(
                    "wellknown.security.expires-too-far",
                    SeoSeverity.Warning,
                    "Expires is more than a year ahead, and RFC 9116 section 2.5.5 recommends under a year: " + value + ".",
                    WellKnownPaths.SecurityTxt));
            }
        }

        /// <summary>Checks one of the optional https-only fields and ignores an unknown field name.</summary>
        /// <param name="report">The report to fill.</param>
        /// <param name="name">The field name as written.</param>
        /// <param name="value">The field value.</param>
        private static void CheckOptionalWebUri(SeoReport report, string name, string value)
        {
            if (string.Equals(name, "Encryption", StringComparison.OrdinalIgnoreCase))
            {
                CheckWebUri(report, "Encryption", value);
            }
            else if (string.Equals(name, "Acknowledgments", StringComparison.OrdinalIgnoreCase))
            {
                CheckWebUri(report, "Acknowledgments", value);
            }
            else if (string.Equals(name, "Canonical", StringComparison.OrdinalIgnoreCase))
            {
                CheckWebUri(report, "Canonical", value);
            }
            else if (string.Equals(name, "Policy", StringComparison.OrdinalIgnoreCase))
            {
                CheckWebUri(report, "Policy", value);
            }
            else if (string.Equals(name, "Hiring", StringComparison.OrdinalIgnoreCase))
            {
                CheckWebUri(report, "Hiring", value);
            }
        }

        /// <summary>Checks one https-only field and reports a web URI that is not https.</summary>
        /// <param name="report">The report to fill.</param>
        /// <param name="field">The field name.</param>
        /// <param name="value">The field value.</param>
        private static void CheckWebUri(SeoReport report, string field, string value)
        {
            if (!value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                report.Add(InsecureUri(field, value));
            }
        }

        /// <summary>Makes the finding for a web URI that is not https (RFC 9116 section 2.5).</summary>
        /// <param name="field">The field name.</param>
        /// <param name="value">The value.</param>
        /// <returns>The finding.</returns>
        private static SeoFinding InsecureUri(string field, string value)
        {
            return new SeoFinding(
                "wellknown.security.insecure-uri",
                SeoSeverity.Error,
                "A " + field + " must be https, or a Contact may be mailto or tel, but it is '" + value + "'.",
                WellKnownPaths.SecurityTxt);
        }

        /// <summary>Tells whether a Contact value is one of the URI forms RFC 9116 section 2.5.1 allows.</summary>
        /// <param name="value">The Contact value.</param>
        /// <returns>True for mailto, tel and https.</returns>
        private static bool IsContactUri(string value)
        {
            return value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("tel:", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Adds the findings for the required fields, the Expires value and the single Preferred-Languages line.</summary>
        /// <param name="report">The report to fill.</param>
        /// <param name="contactCount">The number of Contact lines.</param>
        /// <param name="expiresValues">The Expires values.</param>
        /// <param name="preferredLanguagesCount">The number of Preferred-Languages lines.</param>
        /// <param name="now">The moment to judge Expires against.</param>
        private static void ReportSummary(SeoReport report, int contactCount, List<string> expiresValues, int preferredLanguagesCount, DateTimeOffset now)
        {
            if (contactCount == 0)
            {
                report.Add(new SeoFinding(
                    "wellknown.security.missing-contact",
                    SeoSeverity.Error,
                    "A security.txt file needs at least one Contact (RFC 9116 section 2.5.1).",
                    WellKnownPaths.SecurityTxt));
            }

            if (expiresValues.Count == 0)
            {
                report.Add(new SeoFinding(
                    "wellknown.security.missing-expires",
                    SeoSeverity.Error,
                    "A security.txt file needs exactly one Expires (RFC 9116 section 2.5.5).",
                    WellKnownPaths.SecurityTxt));
            }
            else if (expiresValues.Count > 1)
            {
                report.Add(new SeoFinding(
                    "wellknown.security.duplicate-expires",
                    SeoSeverity.Error,
                    "Expires appears " + expiresValues.Count.ToString(CultureInfo.InvariantCulture)
                    + " times, and RFC 9116 section 2.5.5 allows it once.",
                    WellKnownPaths.SecurityTxt));
            }
            else
            {
                CheckExpires(report, expiresValues[0], now);
            }

            if (preferredLanguagesCount > 1)
            {
                report.Add(new SeoFinding(
                    "wellknown.security.duplicate-preferred-languages",
                    SeoSeverity.Error,
                    "Preferred-Languages appears " + preferredLanguagesCount.ToString(CultureInfo.InvariantCulture)
                    + " times, and RFC 9116 section 2.5.8 allows it once.",
                    WellKnownPaths.SecurityTxt));
            }
        }
    }
}
