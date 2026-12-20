// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Dkim
{
    /// <summary>
    /// Checks the DKIM key records of a domain per RFC 6376 section 3.6.1. DKIM keys are not discoverable without a
    /// selector, so the caller supplies the selectors it signs with, or opts into
    /// <see cref="CommonSelectors"/>. For each selector the checker follows a CNAME chain of at most eight hops, reads
    /// the TXT record at <c>&lt;selector&gt;._domainkey.&lt;domain&gt;</c>, and reports a missing record, a revoked key,
    /// an unknown key type, an RSA key under 1024 bits, an RSA key under 2048 bits, a test-mode key, a SHA-1-only
    /// <c>h=</c> tag, a bad base64 or DER key, or a DNS failure as a typed finding. A normal audit outcome is a
    /// finding; only a blank domain, a blank selector, a missing resolver or an empty selector list without discovery
    /// throws.
    /// </summary>
    public static class DkimChecker
    {
        private const int Ed25519KeyBits = 256;
        private const int Ed25519KeyBytes = 32;
        private const string KeyRecordPrefix = "The key record of ";
        private const int MaxCnameHops = 8;
        private const string SelectorPrefix = "The selector ";

        /// <summary>
        /// Generic selector names worth probing when the caller does not know them: <c>default</c>,
        /// <c>selector1</c>, <c>selector2</c>, <c>s1</c>, <c>s2</c>, <c>k1</c>, <c>google</c>, <c>mail</c> and
        /// <c>dkim</c>. Discovery is opt-in through <see cref="DkimCheckOptions.DiscoverCommonSelectors"/>.
        /// </summary>
        public static readonly IReadOnlyList<string> CommonSelectors = new ReadOnlyCollection<string>(new string[]
        {
            "default",
            "selector1",
            "selector2",
            "s1",
            "s2",
            "k1",
            "google",
            "mail",
            "dkim"
        });

        private static readonly string KeyRecordDocUrl = new UriBuilder(
            Uri.UriSchemeHttps,
            "www.rfc-editor.org") { Path = "/rfc/rfc6376", Fragment = "section-3.6.1" }.Uri.AbsoluteUri;

        private static readonly string Sha1DocUrl = new UriBuilder(
            Uri.UriSchemeHttps,
            "www.rfc-editor.org") { Path = "/rfc/rfc8301", Fragment = "section-3.1" }.Uri.AbsoluteUri;

        /// <summary>Checks every given selector of a domain.</summary>
        /// <param name="domain">The domain, for example <c>example.com</c>.</param>
        /// <param name="selectors">
        /// The selectors the caller signs with. An empty list is rejected unless
        /// <paramref name="options"/> enables common-selector discovery.
        /// </param>
        /// <param name="options">The check options. Required, so the caller states its choice.</param>
        /// <param name="resolver">The resolver every DNS read goes through.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>One result per selector and the findings.</returns>
        /// <exception cref="ArgumentException">
        /// The domain is blank, a selector is blank, or the selector list is empty and discovery is off.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="selectors"/>, <paramref name="options"/> or <paramref name="resolver"/> is null.
        /// </exception>
        public static Task<DkimResult> CheckAsync(
            string domain,
            IReadOnlyList<string> selectors,
            DkimCheckOptions options,
            IDnsResolver resolver,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("A domain is required.", nameof(domain));
            }
            if (selectors == null)
            {
                throw new ArgumentNullException(nameof(selectors));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (resolver == null)
            {
                throw new ArgumentNullException(nameof(resolver));
            }

            List<string> requested = NormalizeSelectors(selectors);
            bool discovered = false;
            List<string> checkedSelectors;
            if (requested.Count == 0)
            {
                if (!options.DiscoverCommonSelectors)
                {
                    throw new ArgumentException("Pass at least one selector or enable common-selector discovery.");
                }
                checkedSelectors = new List<string>(CommonSelectors);
                discovered = true;
            }
            else
            {
                checkedSelectors = requested;
            }

            return CheckCoreAsync(NormalizeName(domain), checkedSelectors, discovered, resolver, ct);
        }

        /// <summary>Checks each selector and builds the result.</summary>
        /// <param name="domain">The normalized domain.</param>
        /// <param name="selectors">The selectors to check, in order.</param>
        /// <param name="discovered">True when the selectors came from discovery, so a missing one is not reported.</param>
        /// <param name="resolver">The resolver.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>The result.</returns>
        private static async Task<DkimResult> CheckCoreAsync(
            string domain,
            List<string> selectors,
            bool discovered,
            IDnsResolver resolver,
            CancellationToken ct)
        {
            DeliverabilityReport report = new DeliverabilityReport();
            List<DkimSelectorResult> results = new List<DkimSelectorResult>(selectors.Count);
            int foundCount = 0;

            for (int i = 0; i < selectors.Count; i++)
            {
                DkimSelectorResult result = await CheckSelectorAsync(domain, selectors[i], discovered, resolver, report, ct);
                if (result.Found)
                {
                    foundCount++;
                }
                results.Add(result);
            }

            if (foundCount == 0)
            {
                report.Add(Finding(
                    "dkim.none-found",
                    DeliverabilitySeverity.Error,
                    "No DKIM key was found for " + domain + " under the selectors that were checked, so receivers cannot verify a signature.",
                    "selectors: " + string.Join(", ", selectors),
                    KeyRecordDocUrl));
            }

            return new DkimResult(domain, results, report.Findings);
        }

        /// <summary>Checks one selector: follows its CNAME chain, reads its key record and validates it.</summary>
        /// <param name="domain">The normalized domain.</param>
        /// <param name="selector">The selector to check.</param>
        /// <param name="discovered">True when the selector came from discovery.</param>
        /// <param name="resolver">The resolver.</param>
        /// <param name="report">The report that collects findings.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>The selector result.</returns>
        private static async Task<DkimSelectorResult> CheckSelectorAsync(
            string domain,
            string selector,
            bool discovered,
            IDnsResolver resolver,
            DeliverabilityReport report,
            CancellationToken ct)
        {
            string start = selector + "._domainkey." + domain;
            string current = start;
            List<string> chain = new List<string>(MaxCnameHops + 2);
            chain.Add(current);
            bool tooLong = false;

            while (true)
            {
                DnsResult alias = await resolver.QueryCnameAsync(current, ct);
                if (alias.Status != DnsStatus.Ok)
                {
                    break;
                }
                if (chain.Count > MaxCnameHops)
                {
                    tooLong = true;
                    break;
                }
                current = NormalizeName(alias.Records[0]);
                chain.Add(current);
            }

            if (tooLong)
            {
                report.Add(Finding(
                    "dkim.cname-chain-too-long",
                    DeliverabilitySeverity.Error,
                    "The CNAME chain for " + selector + " at " + domain + " is longer than " + MaxCnameHops.ToString(CultureInfo.InvariantCulture) + " hops, so its key record was not read.",
                    string.Join(" -> ", chain),
                    KeyRecordDocUrl));
                return new DkimSelectorResult(selector, false, null, null, false, false);
            }

            DnsResult answer = await resolver.QueryTxtAsync(current, ct);
            if (answer.Status == DnsStatus.Timeout || answer.Status == DnsStatus.ServerFail)
            {
                report.Add(Finding(
                    "dkim.dns-error",
                    DeliverabilitySeverity.Warning,
                    "The DNS TXT query for " + current + " returned " + answer.Status + ", so the selector was not checked.",
                    "TXT " + current + " returned " + answer.Status,
                    KeyRecordDocUrl));
                return new DkimSelectorResult(selector, false, null, null, false, false);
            }
            if (answer.Status != DnsStatus.Ok)
            {
                if (!discovered)
                {
                    report.Add(Finding(
                        "dkim.selector-missing",
                        DeliverabilitySeverity.Error,
                        SelectorPrefix + selector + " has no key record at " + current + ", so a signature made with it cannot be verified.",
                        "no TXT record at " + current,
                        KeyRecordDocUrl));
                }
                return new DkimSelectorResult(selector, false, null, null, false, false);
            }

            if (answer.Records.Count > 1)
            {
                // The evidence sorts the records, so the answer order a resolver returns never changes the finding.
                List<string> ordered = new List<string>(answer.Records);
                ordered.Sort(StringComparer.Ordinal);
                report.Add(Finding(
                    "dkim.syntax",
                    DeliverabilitySeverity.Error,
                    SelectorPrefix + selector + " publishes " + answer.Records.Count.ToString(CultureInfo.InvariantCulture) + " TXT records, and RFC 6376 allows one key record per selector.",
                    string.Join(" | ", ordered),
                    KeyRecordDocUrl));
                return new DkimSelectorResult(selector, true, null, null, false, false);
            }

            return ParseRecord(selector, answer.Records[0], report);
        }

        /// <summary>Checks a decoded base64 key and adds the key-type and key-length findings.</summary>
        /// <param name="selector">The selector the record belongs to.</param>
        /// <param name="record">The TXT record.</param>
        /// <param name="keyType">The k= value, or rsa when absent.</param>
        /// <param name="publicKey">The p= value.</param>
        /// <param name="testMode">True when t= sets y.</param>
        /// <param name="report">The report that collects findings.</param>
        /// <returns>The selector result.</returns>
        private static DkimSelectorResult EvaluatePublicKey(string selector, string record, string keyType, string publicKey, bool testMode, DeliverabilityReport report)
        {
            byte[] keyBytes = new byte[(publicKey.Length / 4 + 1) * 3];
            int keyByteCount;
            if (!Convert.TryFromBase64String(publicKey, keyBytes, out keyByteCount))
            {
                report.Add(Syntax("The p= of " + selector + " is not valid base64.", record));
                return new DkimSelectorResult(selector, true, keyType, null, false, testMode);
            }

            if (string.Equals(keyType, "ed25519", StringComparison.Ordinal))
            {
                if (keyByteCount != Ed25519KeyBytes)
                {
                    report.Add(Syntax(
                        "The ed25519 key of " + selector + " is " + keyByteCount.ToString(CultureInfo.InvariantCulture) + " bytes, and RFC 8463 defines 32.",
                        record));
                    return new DkimSelectorResult(selector, true, keyType, null, false, testMode);
                }
                return new DkimSelectorResult(selector, true, keyType, Ed25519KeyBits, false, testMode);
            }

            byte[] der = new byte[keyByteCount];
            Array.Copy(keyBytes, der, keyByteCount);
            int? keyBits = DerReader.ReadRsaModulusBits(der);
            if (!keyBits.HasValue)
            {
                report.Add(Syntax("The p= of " + selector + " is not a readable DER RSA public key.", record));
                return new DkimSelectorResult(selector, true, keyType, null, false, testMode);
            }

            int bits = keyBits.Value;
            if (bits < 1024)
            {
                report.Add(Finding(
                    "dkim.key-too-short",
                    DeliverabilitySeverity.Error,
                    "The RSA key of " + selector + " is " + bits.ToString(CultureInfo.InvariantCulture) + " bits, under the 1024-bit minimum receivers accept.",
                    record,
                    KeyRecordDocUrl));
            }
            else if (bits < 2048)
            {
                report.Add(Finding(
                    "dkim.key-short",
                    DeliverabilitySeverity.Info,
                    "The RSA key of " + selector + " is " + bits.ToString(CultureInfo.InvariantCulture) + " bits, and 2048 is the recommended size.",
                    record,
                    KeyRecordDocUrl));
            }

            return new DkimSelectorResult(selector, true, keyType, bits, false, testMode);
        }

        /// <summary>Builds a finding with a stable code, a severity and the RFC 6376 key record URL.</summary>
        /// <param name="code">The stable dotted code.</param>
        /// <param name="severity">How much it matters.</param>
        /// <param name="message">The explanation.</param>
        /// <param name="evidence">The record, name or value it is about.</param>
        /// <param name="docUrl">The RFC section that explains the rule.</param>
        /// <returns>The finding.</returns>
        private static DeliverabilityFinding Finding(string code, DeliverabilitySeverity severity, string message, string evidence, string docUrl)
        {
            return new DeliverabilityFinding(code, severity, message, evidence, docUrl);
        }

        /// <summary>Removes the folding white space RFC 6376 section 3.2 allows between tag characters.</summary>
        /// <param name="value">The record text.</param>
        /// <returns>The record without spaces, tabs, carriage returns or line feeds.</returns>
        private static string FoldWhitespace(string value)
        {
            StringBuilder builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c != ' ' && c != '\t' && c != '\r' && c != '\n')
                {
                    builder.Append(c);
                }
            }
            return builder.ToString();
        }

        /// <summary>Checks whether the h= tag names only the deprecated sha1 hash.</summary>
        /// <param name="tags">The record tags.</param>
        /// <returns>True when h= is present and names only sha1.</returns>
        private static bool HasSha1Only(Dictionary<string, string> tags)
        {
            string? algorithms;
            return tags.TryGetValue("h", out algorithms) && algorithms != null && IsSha1Only(algorithms);
        }

        /// <summary>Reads the t= flags and reports whether the testing flag y is set.</summary>
        /// <param name="tags">The record tags.</param>
        /// <returns>True when t= contains y.</returns>
        private static bool HasTestFlag(Dictionary<string, string> tags)
        {
            string? flags;
            if (!tags.TryGetValue("t", out flags) || flags == null)
            {
                return false;
            }

            string[] values = flags.Split(':');
            for (int i = 0; i < values.Length; i++)
            {
                if (string.Equals(values[i], "y", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Checks whether the h= tag names only sha1, the deprecated hash.</summary>
        /// <param name="algorithms">The h= value, a colon separated list.</param>
        /// <returns>True when the list is not empty and every entry is sha1.</returns>
        private static bool IsSha1Only(string algorithms)
        {
            string[] values = algorithms.Split(':');
            bool any = false;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i].Length == 0)
                {
                    continue;
                }
                if (!string.Equals(values[i], "sha1", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
                any = true;
            }
            return any;
        }

        /// <summary>Tells whether a DKIM key type is one RFC 6376 defines.</summary>
        /// <param name="keyType">The k= value, or rsa when absent.</param>
        /// <returns>True for rsa and ed25519.</returns>
        private static bool IsSupportedKeyType(string keyType)
        {
            return string.Equals(keyType, "rsa", StringComparison.Ordinal)
                || string.Equals(keyType, "ed25519", StringComparison.Ordinal);
        }

        /// <summary>Normalizes a DNS name: trimmed, one trailing dot removed, lower case.</summary>
        /// <param name="name">The name.</param>
        /// <returns>The normalized name.</returns>
        private static string NormalizeName(string name)
        {
            string trimmed = name.Trim();
            if (trimmed.EndsWith(".", StringComparison.Ordinal))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }
            return trimmed.ToLowerInvariant();
        }

        /// <summary>Normalizes selector names: trimmed, lower case, no duplicates, in the caller's order.</summary>
        /// <param name="selectors">The selectors to normalize.</param>
        /// <returns>The normalized selectors.</returns>
        /// <exception cref="ArgumentException">A selector is null, empty or white space.</exception>
        private static List<string> NormalizeSelectors(IReadOnlyList<string> selectors)
        {
            List<string> normalized = new List<string>(selectors.Count);
            for (int i = 0; i < selectors.Count; i++)
            {
                string selector = selectors[i];
                if (string.IsNullOrWhiteSpace(selector))
                {
                    throw new ArgumentException("A selector must not be empty.", nameof(selectors));
                }

                string name = selector.Trim().ToLowerInvariant();
                if (!normalized.Contains(name))
                {
                    normalized.Add(name);
                }
            }
            return normalized;
        }

        /// <summary>Parses one DKIM key record and adds the findings it deserves.</summary>
        /// <param name="selector">The selector the record belongs to.</param>
        /// <param name="record">The TXT record.</param>
        /// <param name="report">The report that collects findings.</param>
        /// <returns>The selector result.</returns>
        private static DkimSelectorResult ParseRecord(string selector, string record, DeliverabilityReport report)
        {
            string folded = FoldWhitespace(record);
            DkimSelectorResult? headerFailure = ReadHeader(selector, record, folded, report, out Dictionary<string, string> tags, out string keyType, out string publicKey);
            if (headerFailure != null)
            {
                return headerFailure;
            }

            bool testMode = HasTestFlag(tags);
            if (testMode)
            {
                report.Add(Finding(
                    "dkim.test-mode",
                    DeliverabilitySeverity.Warning,
                    SelectorPrefix + selector + " sets t=y, so receivers may treat the key as a test key and ignore its signatures.",
                    record,
                    KeyRecordDocUrl));
            }

            if (HasSha1Only(tags))
            {
                report.Add(Finding(
                    "dkim.sha1-only",
                    DeliverabilitySeverity.Warning,
                    SelectorPrefix + selector + " allows only the sha1 hash in h=, which RFC 8301 deprecates.",
                    record,
                    Sha1DocUrl));
            }

            if (publicKey.Length == 0)
            {
                report.Add(Finding(
                    "dkim.key-revoked",
                    DeliverabilitySeverity.Warning,
                    SelectorPrefix + selector + " publishes an empty p=, which revokes the key.",
                    record,
                    KeyRecordDocUrl));
                return new DkimSelectorResult(selector, true, keyType, null, true, testMode);
            }

            return EvaluatePublicKey(selector, record, keyType, publicKey, testMode, report);
        }

        /// <summary>Reads the record header: tags, version, key type and public key.</summary>
        /// <param name="selector">The selector the record belongs to.</param>
        /// <param name="record">The TXT record.</param>
        /// <param name="folded">The record without folding white space.</param>
        /// <param name="report">The report that collects findings.</param>
        /// <param name="tags">The parsed tags.</param>
        /// <param name="keyType">The k= value, or rsa when absent.</param>
        /// <param name="publicKey">The p= value.</param>
        /// <returns>A result when the header has a problem, or null when parsing can continue.</returns>
        private static DkimSelectorResult? ReadHeader(
            string selector,
            string record,
            string folded,
            DeliverabilityReport report,
            out Dictionary<string, string> tags,
            out string keyType,
            out string publicKey)
        {
            tags = new Dictionary<string, string>(StringComparer.Ordinal);
            keyType = "rsa";
            publicKey = string.Empty;
            if (folded.Length == 0)
            {
                report.Add(Syntax(KeyRecordPrefix + selector + " is empty.", record));
                return new DkimSelectorResult(selector, true, null, null, false, false);
            }
            if (!TryParseTags(selector, folded, record, report, out tags, out List<string> order))
            {
                return new DkimSelectorResult(selector, true, null, null, false, false);
            }
            if (!ValidateVersion(selector, record, tags, order, report))
            {
                return new DkimSelectorResult(selector, true, null, null, false, false);
            }

            keyType = ResolveKeyType(tags);
            if (!IsSupportedKeyType(keyType))
            {
                report.Add(Finding(
                    "dkim.key-type",
                    DeliverabilitySeverity.Error,
                    SelectorPrefix + selector + " states k=" + keyType + ", and RFC 6376 defines rsa and ed25519.",
                    record,
                    KeyRecordDocUrl));
                return new DkimSelectorResult(selector, true, keyType, null, false, false);
            }

            string? publicKeyValue;
            if (!tags.TryGetValue("p", out publicKeyValue) || publicKeyValue == null)
            {
                report.Add(Syntax(KeyRecordPrefix + selector + " has no p= tag.", record));
                return new DkimSelectorResult(selector, true, keyType, null, false, false);
            }

            publicKey = publicKeyValue;
            return null;
        }

        /// <summary>Takes the k= key type or the default rsa type.</summary>
        /// <param name="tags">The record tags.</param>
        /// <returns>The key type.</returns>
        private static string ResolveKeyType(Dictionary<string, string> tags)
        {
            string? statedType;
            if (tags.TryGetValue("k", out statedType) && statedType != null)
            {
                return statedType;
            }
            return "rsa";
        }

        /// <summary>Builds the finding for a key record that RFC 6376 section 3.6.1 does not allow.</summary>
        /// <param name="message">The explanation.</param>
        /// <param name="evidence">The record text.</param>
        /// <returns>The error finding.</returns>
        private static DeliverabilityFinding Syntax(string message, string evidence)
        {
            return Finding("dkim.syntax", DeliverabilitySeverity.Error, message, evidence, KeyRecordDocUrl);
        }

        /// <summary>Parses one tag part of a key record.</summary>
        /// <param name="selector">The selector the record belongs to.</param>
        /// <param name="part">The tag text.</param>
        /// <param name="record">The TXT record.</param>
        /// <param name="report">The report that collects findings.</param>
        /// <param name="tags">The parsed tags.</param>
        /// <param name="order">The tag names in record order.</param>
        /// <returns>False when the tag is malformed or repeated.</returns>
        private static bool TryParseTag(string selector, string part, string record, DeliverabilityReport report, Dictionary<string, string> tags, List<string> order)
        {
            int equals = part.IndexOf('=');
            string name = equals < 1 ? string.Empty : part.Substring(0, equals);
            if (name.Length == 0)
            {
                report.Add(Syntax(KeyRecordPrefix + selector + " has a tag without name=value.", record));
                return false;
            }
            if (tags.ContainsKey(name))
            {
                report.Add(Syntax(KeyRecordPrefix + selector + " repeats the tag " + name + ".", record));
                return false;
            }
            tags.Add(name, part.Substring(equals + 1));
            order.Add(name);
            return true;
        }

        /// <summary>Splits a key record into its non-empty tag parts.</summary>
        /// <param name="selector">The selector the record belongs to.</param>
        /// <param name="folded">The record without folding white space.</param>
        /// <param name="record">The TXT record.</param>
        /// <param name="report">The report that collects findings.</param>
        /// <param name="tags">The parsed tags.</param>
        /// <param name="order">The tag names in record order.</param>
        /// <returns>False when the record has no tags or a malformed or repeated tag.</returns>
        private static bool TryParseTags(string selector, string folded, string record, DeliverabilityReport report, out Dictionary<string, string> tags, out List<string> order)
        {
            tags = new Dictionary<string, string>(StringComparer.Ordinal);
            order = new List<string>();
            string[] parts = folded.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length == 0)
                {
                    continue;
                }
                if (!TryParseTag(selector, part, record, report, tags, order))
                {
                    return false;
                }
            }
            if (order.Count == 0)
            {
                report.Add(Syntax(KeyRecordPrefix + selector + " has no tags.", record));
                return false;
            }
            return true;
        }

        /// <summary>Checks the v= tag position and version when the tag is present.</summary>
        /// <param name="selector">The selector the record belongs to.</param>
        /// <param name="record">The TXT record.</param>
        /// <param name="tags">The parsed tags.</param>
        /// <param name="order">The tag names in record order.</param>
        /// <param name="report">The report that collects findings.</param>
        /// <returns>False when the v= tag is misplaced or names another version.</returns>
        private static bool ValidateVersion(string selector, string record, Dictionary<string, string> tags, List<string> order, DeliverabilityReport report)
        {
            string? version;
            if (!tags.TryGetValue("v", out version) || version == null)
            {
                return true;
            }
            if (!string.Equals(order[0], "v", StringComparison.Ordinal))
            {
                report.Add(Syntax("The v= tag of " + selector + " is not the first tag, which RFC 6376 section 3.6.1 requires.", record));
                return false;
            }
            if (!string.Equals(version, "DKIM1", StringComparison.Ordinal))
            {
                report.Add(Syntax("The v= tag of " + selector + " is not DKIM1.", record));
                return false;
            }
            return true;
        }
    }
}
