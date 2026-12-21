// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.SEO.WellKnown
{
    /// <summary>
    /// Fluent builder for <c>/.well-known/security.txt</c>, the security contact file of RFC 9116. It fails fast: a file
    /// without a Contact or without exactly one Expires is refused at <see cref="Build"/>, and a value that breaks the
    /// field's rule is refused at the call that receives it. The output uses LF line endings with a trailing LF, which
    /// RFC 9116 section 2.2 allows.
    /// </summary>
    /// <remarks>
    /// Serving rules (RFC 9116 section 3): serve at <see cref="WellKnownPaths.SecurityTxt"/> over https with
    /// <see cref="WellKnownPaths.SecurityTxtContentType"/>; the RFC also allows a copy at <c>/security.txt</c>. Signing
    /// (OpenPGP clearsign) is not generated here: sign the text after <see cref="SecurityTxt.ToText"/>, or pass a signed
    /// file through <see cref="SecurityTxt.Validate(string, DateTimeOffset)"/>.
    /// </remarks>
    public sealed class SecurityTxtBuilder
    {
        /// <summary>The language tag form of RFC 5646 that the Preferred-Languages field uses, as RFC 9116 section 2.5.8 states.</summary>
        private static readonly Regex LanguageTag = new Regex(
            "^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})*$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

        private readonly List<string> _acknowledgments = new List<string>();
        private readonly List<string> _canonicals = new List<string>();
        private readonly List<string> _comments = new List<string>();
        private readonly List<string> _contacts = new List<string>();
        private readonly List<string> _encryptions = new List<string>();
        private readonly List<string> _hirings = new List<string>();
        private readonly List<string> _policies = new List<string>();
        private DateTimeOffset? _expires;
        private string[]? _preferredLanguages;

        internal IReadOnlyList<string> Acknowledgments { get { return _acknowledgments; } }

        internal IReadOnlyList<string> Canonicals { get { return _canonicals; } }

        internal IReadOnlyList<string> Comments { get { return _comments; } }

        internal IReadOnlyList<string> Contacts { get { return _contacts; } }

        internal IReadOnlyList<string> Encryptions { get { return _encryptions; } }

        internal DateTimeOffset? Expires { get { return _expires; } }

        internal IReadOnlyList<string> Hirings { get { return _hirings; } }

        internal IReadOnlyList<string> Policies { get { return _policies; } }

        internal IReadOnlyList<string> PreferredLanguages { get { return _preferredLanguages == null ? Array.Empty<string>() : _preferredLanguages; } }

        /// <summary>Adds an Acknowledgments line (RFC 9116 section 2.5.3).</summary>
        /// <param name="uri">An <c>https://</c> URI.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException">The URI is empty or is not https.</exception>
        public SecurityTxtBuilder AddAcknowledgments(string uri)
        {
            _acknowledgments.Add(RequireHttps(uri, nameof(uri), "Acknowledgments"));
            return this;
        }

        /// <summary>Adds a Canonical line (RFC 9116 section 2.5.4): the https URI where this file is served.</summary>
        /// <param name="uri">An <c>https://</c> URI.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException">The URI is empty or is not https.</exception>
        public SecurityTxtBuilder AddCanonical(string uri)
        {
            _canonicals.Add(RequireHttps(uri, nameof(uri), "Canonical"));
            return this;
        }

        /// <summary>Adds a comment line (RFC 9116 section 2.4), written above the fields with a leading <c>#</c>.</summary>
        /// <param name="text">The comment text, without the leading <c>#</c>. It cannot span lines.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException">The text is empty or contains a line break.</exception>
        public SecurityTxtBuilder AddComment(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("A comment needs text.", nameof(text));
            }

            if (text.IndexOf('\n') >= 0 || text.IndexOf('\r') >= 0)
            {
                throw new ArgumentException("A comment is one line, so it cannot contain a line break.", nameof(text));
            }

            _comments.Add(text);
            return this;
        }

        /// <summary>
        /// Adds a Contact line (RFC 9116 section 2.5.1). Contacts are written in the order added, which is the order of
        /// preference the RFC asks for. At least one is required.
        /// </summary>
        /// <param name="uri">A <c>mailto:</c>, <c>tel:</c> or <c>https://</c> URI.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException">The URI is empty or is not mailto, tel or https.</exception>
        public SecurityTxtBuilder AddContact(string uri)
        {
            if (string.IsNullOrWhiteSpace(uri))
            {
                throw new ArgumentException("A Contact needs a URI.", nameof(uri));
            }

            bool allowed = uri.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
                || uri.StartsWith("tel:", StringComparison.OrdinalIgnoreCase)
                || uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            if (!allowed)
            {
                throw new ArgumentException(
                    "A Contact must be a mailto, tel or https URI, so a researcher can reach it safely: " + uri,
                    nameof(uri));
            }

            _contacts.Add(uri);
            return this;
        }

        /// <summary>Adds an Encryption line (RFC 9116 section 2.5.2): a URI to a key, never the key itself.</summary>
        /// <param name="uri">An <c>https://</c> URI.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException">The URI is empty or is not https.</exception>
        public SecurityTxtBuilder AddEncryption(string uri)
        {
            _encryptions.Add(RequireHttps(uri, nameof(uri), "Encryption"));
            return this;
        }

        /// <summary>Adds a Hiring line (RFC 9116 section 2.5.7).</summary>
        /// <param name="uri">An <c>https://</c> URI.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException">The URI is empty or is not https.</exception>
        public SecurityTxtBuilder AddHiring(string uri)
        {
            _hirings.Add(RequireHttps(uri, nameof(uri), "Hiring"));
            return this;
        }

        /// <summary>Adds a Policy line (RFC 9116 section 2.5.6).</summary>
        /// <param name="uri">An <c>https://</c> URI.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException">The URI is empty or is not https.</exception>
        public SecurityTxtBuilder AddPolicy(string uri)
        {
            _policies.Add(RequireHttps(uri, nameof(uri), "Policy"));
            return this;
        }

        /// <summary>
        /// Builds the file. RFC 9116 section 2.5.1 requires a Contact and section 2.5.5 requires exactly one Expires.
        /// </summary>
        /// <returns>The file, ready for <see cref="SecurityTxt.ToText"/>.</returns>
        /// <exception cref="InvalidOperationException">No Contact or no Expires was added.</exception>
        public SecurityTxt Build()
        {
            if (_contacts.Count == 0)
            {
                throw new InvalidOperationException("A security.txt file needs at least one Contact (RFC 9116 section 2.5.1).");
            }

            if (!_expires.HasValue)
            {
                throw new InvalidOperationException("A security.txt file needs exactly one Expires (RFC 9116 section 2.5.5).");
            }

            return new SecurityTxt(this);
        }

        /// <summary>
        /// Sets the one Expires date-time (RFC 9116 section 2.5.5). It must be RFC 3339 form and is written in UTC.
        /// </summary>
        /// <param name="expires">When the file stops being valid.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="InvalidOperationException">Expires is already set, and RFC 9116 allows it once.</exception>
        public SecurityTxtBuilder WithExpires(DateTimeOffset expires)
        {
            if (_expires.HasValue)
            {
                throw new InvalidOperationException("Expires appears exactly once in a security.txt file.");
            }

            _expires = expires;
            return this;
        }

        /// <summary>
        /// Sets the one Preferred-Languages line (RFC 9116 section 2.5.8): a comma separated list of RFC 5646 tags.
        /// </summary>
        /// <param name="tags">The language tags, in order of preference. At least one.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException">No tag is given, or a tag is not an RFC 5646 tag.</exception>
        /// <exception cref="InvalidOperationException">Preferred-Languages is already set, and the RFC allows it once.</exception>
        public SecurityTxtBuilder WithPreferredLanguages(params string[] tags)
        {
            if (tags == null || tags.Length == 0)
            {
                throw new ArgumentException("Preferred-Languages needs at least one language tag.", nameof(tags));
            }

            for (int i = 0; i < tags.Length; i++)
            {
                string tag = tags[i];
                if (string.IsNullOrWhiteSpace(tag) || !LanguageTag.IsMatch(tag))
                {
                    throw new ArgumentException(
                        "A Preferred-Languages tag must be an RFC 5646 tag such as en or fr-CA, but it is '" + tag + "'.",
                        nameof(tags));
                }
            }

            if (_preferredLanguages != null)
            {
                throw new InvalidOperationException("Preferred-Languages appears once in a security.txt file.");
            }

            _preferredLanguages = new string[tags.Length];
            Array.Copy(tags, _preferredLanguages, tags.Length);
            return this;
        }

        /// <summary>Checks one web URI field, which RFC 9116 requires to be https.</summary>
        /// <param name="uri">The value.</param>
        /// <param name="parameterName">The parameter name, used in the error.</param>
        /// <param name="field">The field name, used in the error.</param>
        /// <returns>The value, unchanged.</returns>
        /// <exception cref="ArgumentException">The value is empty or is not https.</exception>
        private static string RequireHttps(string uri, string parameterName, string field)
        {
            if (string.IsNullOrWhiteSpace(uri))
            {
                throw new ArgumentException("A " + field + " needs a URI.", parameterName);
            }

            if (!uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("A " + field + " must be an https URI: " + uri, parameterName);
            }

            return uri;
        }
    }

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
