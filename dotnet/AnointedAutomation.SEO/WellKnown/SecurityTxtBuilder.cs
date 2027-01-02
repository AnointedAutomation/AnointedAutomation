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
}
