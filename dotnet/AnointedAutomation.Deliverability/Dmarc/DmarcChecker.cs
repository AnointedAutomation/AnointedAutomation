// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Dmarc
{
    /// <summary>
    /// Checks a domain's DMARC publication against RFC 7489: the record at <c>_dmarc.&lt;domain&gt;</c>, the fall back
    /// to the organizational domain (section 6.6.3), the <c>v</c>, <c>p</c>, <c>sp</c>, <c>pct</c>, <c>adkim</c>,
    /// <c>aspf</c>, <c>rua</c> and <c>ruf</c> tags (section 6.3) and the external reporting destination authorization
    /// (section 7.1), and reports the effective policy the readiness score reads. The organizational domain is the
    /// caller's registrable domain: this check bundles no Public Suffix List, so the caller says where the
    /// organizational domain is. A normal audit outcome, including a missing or broken record, is a finding; only a
    /// blank domain, an organizational domain that is not the domain or a subdomain of it, or a null resolver throws.
    /// </summary>
    public static class DmarcChecker
    {
        private const string RecordPrefix = "The DMARC record at ";
        private const string SyntaxCode = "dmarc.syntax";
        private const string VersionTag = "v";
        private const string VersionValue = "DMARC1";

        private static readonly string DiscoveryDoc = new UriBuilder(
            Uri.UriSchemeHttps,
            "www.rfc-editor.org") { Path = "/rfc/rfc7489", Fragment = "section-6.6.3" }.Uri.AbsoluteUri;

        private static readonly string ExternalDoc = new UriBuilder(
            Uri.UriSchemeHttps,
            "www.rfc-editor.org") { Path = "/rfc/rfc7489", Fragment = "section-7.1" }.Uri.AbsoluteUri;

        private static readonly string TagDoc = new UriBuilder(
            Uri.UriSchemeHttps,
            "www.rfc-editor.org") { Path = "/rfc/rfc7489", Fragment = "section-6.3" }.Uri.AbsoluteUri;

        /// <summary>Checks the DMARC policy of a domain.</summary>
        /// <param name="domain">The domain to check, for example <c>mail.example.com</c>.</param>
        /// <param name="organizationalDomain">
        /// The registrable domain the caller knows the domain belongs to, for example <c>example.com</c>. It must equal
        /// <paramref name="domain"/> or be a dot-suffix of it; this check never guesses it, because a guessed boundary
        /// is wrong for suffixes such as <c>co.uk</c>.
        /// </param>
        /// <param name="resolver">The resolver every DNS read goes through.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>The record, where it was found, the effective policy and the findings.</returns>
        /// <exception cref="ArgumentException">
        /// <paramref name="domain"/> or <paramref name="organizationalDomain"/> is null, empty or white space, or the
        /// organizational domain is neither the domain nor one of its dot-suffixes.
        /// </exception>
        /// <exception cref="ArgumentNullException"><paramref name="resolver"/> is null.</exception>
        public static Task<DmarcResult> CheckAsync(string domain, string organizationalDomain, IDnsResolver resolver, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("A domain is required.", nameof(domain));
            }
            if (string.IsNullOrWhiteSpace(organizationalDomain))
            {
                throw new ArgumentException("The organizational domain is required.", nameof(organizationalDomain));
            }
            if (resolver == null)
            {
                throw new ArgumentNullException(nameof(resolver));
            }

            string checkedDomain = NormalizeName(domain);
            string organization = NormalizeName(organizationalDomain);
            if (!IsSameOrSubdomain(checkedDomain, organization))
            {
                throw new ArgumentException(
                    "The organizational domain " + organization + " must equal " + checkedDomain + " or be one of its dot-suffixes.",
                    nameof(organizationalDomain));
            }

            return CheckCoreAsync(checkedDomain, organization, resolver, ct);
        }

        /// <summary>Splits one <c>rua</c> or <c>ruf</c> value into URIs and reports a scheme that cannot receive a report.</summary>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="tagName">The tag name, <c>rua</c> or <c>ruf</c>.</param>
        /// <param name="value">The tag value.</param>
        /// <param name="target">The list the URIs go into.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void AddReportUris(string publishingDomain, string tagName, string value, List<string> target, DeliverabilityReport report)
        {
            string[] entries = value.Split(',');
            for (int i = 0; i < entries.Length; i++)
            {
                string entry = entries[i].Trim();
                if (entry.Length == 0)
                {
                    continue;
                }

                // A trailing !size sets the report size limit (RFC 7489 section 6.3); the URI itself is what matters here.
                int bang = entry.IndexOf('!');
                string uri = entry;
                if (bang >= 0)
                {
                    uri = entry.Substring(0, bang).Trim();
                }
                if (uri.Length == 0)
                {
                    continue;
                }

                target.Add(uri);
                string? scheme = SchemeOf(uri);
                if (!string.Equals(scheme, "mailto", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(scheme, "https", StringComparison.OrdinalIgnoreCase))
                {
                    report.Add(Finding(
                        "dmarc.report-uri-scheme",
                        DeliverabilitySeverity.Error,
                        "The " + tagName + " URI " + uri + " at " + publishingDomain + " does not use mailto or https, so receivers cannot send a report to it.",
                        uri,
                        TagDoc));
                }
            }
        }

        /// <summary>Takes the alignment mode of an <c>adkim</c> or <c>aspf</c> value.</summary>
        /// <param name="value">The tag value.</param>
        /// <returns><c>r</c> or <c>s</c>, or null when the value is neither.</returns>
        private static char? Alignment(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }
            char mode = char.ToLowerInvariant(value[0]);
            if (value.Length == 1 && (mode == 'r' || mode == 's'))
            {
                return mode;
            }
            return null;
        }

        /// <summary>Applies an <c>adkim</c> or <c>aspf</c> tag value to the parsed record.</summary>
        /// <param name="parsed">The parsed record.</param>
        /// <param name="tag">The tag.</param>
        /// <param name="name">The lower-cased tag name.</param>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void ApplyAlignment(DmarcParsed parsed, DmarcTag tag, string name, string publishingDomain, DeliverabilityReport report)
        {
            char? alignment = Alignment(tag.Value);
            if (!alignment.HasValue)
            {
                report.Add(Finding(
                    "dmarc.alignment-invalid",
                    DeliverabilitySeverity.Error,
                    RecordPrefix + publishingDomain + " sets " + name + "=" + tag.Value + ", which is neither r (relaxed) nor s (strict).",
                    tag.Raw,
                    TagDoc));
            }
            else if (string.Equals(name, "adkim", StringComparison.Ordinal))
            {
                parsed.Adkim = alignment;
            }
            else
            {
                parsed.Aspf = alignment;
            }
        }

        /// <summary>Applies a <c>pct</c> tag value to the parsed record.</summary>
        /// <param name="parsed">The parsed record.</param>
        /// <param name="tag">The tag.</param>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void ApplyPct(DmarcParsed parsed, DmarcTag tag, string publishingDomain, DeliverabilityReport report)
        {
            int pct;
            if (!int.TryParse(tag.Value, NumberStyles.None, CultureInfo.InvariantCulture, out pct) || pct < 0 || pct > 100)
            {
                report.Add(Finding(
                    SyntaxCode,
                    DeliverabilitySeverity.Error,
                    RecordPrefix + publishingDomain + " sets pct=" + tag.Value + ", which is not a whole number from 0 to 100.",
                    tag.Raw,
                    TagDoc));
            }
            else
            {
                parsed.Pct = pct;
            }
        }

        /// <summary>Applies an <c>sp</c> tag value to the parsed record.</summary>
        /// <param name="parsed">The parsed record.</param>
        /// <param name="tag">The tag.</param>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void ApplySubdomainPolicy(DmarcParsed parsed, DmarcTag tag, string publishingDomain, DeliverabilityReport report)
        {
            string? subdomain = PolicyName(tag.Value);
            if (subdomain == null)
            {
                report.Add(Finding(
                    "dmarc.policy-invalid",
                    DeliverabilitySeverity.Error,
                    RecordPrefix + publishingDomain + " sets sp=" + tag.Value + ", which is not none, quarantine or reject.",
                    tag.Raw,
                    TagDoc));
            }
            else
            {
                parsed.SubdomainPolicy = subdomain;
            }
        }

        /// <summary>Applies the tags after the policy tag to the parsed record.</summary>
        /// <param name="parsed">The parsed record.</param>
        /// <param name="tags">The record tags.</param>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void ApplyTags(DmarcParsed parsed, List<DmarcTag> tags, string publishingDomain, DeliverabilityReport report)
        {
            for (int i = 1; i < tags.Count; i++)
            {
                DmarcTag tag = tags[i];
                string name = tag.Name.ToLowerInvariant();
                if (string.Equals(name, "p", StringComparison.Ordinal))
                {
                    continue;
                }
                if (string.Equals(name, "sp", StringComparison.Ordinal))
                {
                    ApplySubdomainPolicy(parsed, tag, publishingDomain, report);
                    continue;
                }
                if (string.Equals(name, "pct", StringComparison.Ordinal))
                {
                    ApplyPct(parsed, tag, publishingDomain, report);
                    continue;
                }
                if (string.Equals(name, "adkim", StringComparison.Ordinal) || string.Equals(name, "aspf", StringComparison.Ordinal))
                {
                    ApplyAlignment(parsed, tag, name, publishingDomain, report);
                    continue;
                }
                if (string.Equals(name, "rua", StringComparison.Ordinal))
                {
                    parsed.RuaPresent = true;
                    AddReportUris(publishingDomain, "rua", tag.Value, parsed.Rua, report);
                    continue;
                }
                if (string.Equals(name, "ruf", StringComparison.Ordinal))
                {
                    AddReportUris(publishingDomain, "ruf", tag.Value, parsed.Ruf, report);
                }
            }
        }

        /// <summary>Parses the record, checks its report destinations and computes the effective policy.</summary>
        /// <param name="domain">The normalized domain that was checked.</param>
        /// <param name="organizationalDomain">The normalized organizational domain.</param>
        /// <param name="record">The DMARC record text.</param>
        /// <param name="source">Where the record was read.</param>
        /// <param name="report">The report the findings go into.</param>
        /// <param name="resolver">The resolver.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>The result.</returns>
        private static async Task<DmarcResult> BuildAsync(
            string domain,
            string organizationalDomain,
            string record,
            DmarcRecordSource source,
            DeliverabilityReport report,
            IDnsResolver resolver,
            CancellationToken ct)
        {
            // The record belongs to the domain that published it: a subdomain falls back to the organizational record,
            // and RFC 7489 section 7.1 names the publishing domain, not the checked one, in the authorization query.
            bool useSubdomainPolicy = source == DmarcRecordSource.Organizational;
            string publishingDomain = useSubdomainPolicy ? organizationalDomain : domain;

            DmarcParsed parsed = Parse(publishingDomain, record, report);

            await CheckAuthorizationAsync(publishingDomain, organizationalDomain, parsed.Rua, "rua", report, resolver, ct);
            await CheckAuthorizationAsync(publishingDomain, organizationalDomain, parsed.Ruf, "ruf", report, resolver, ct);

            DmarcPolicy policy = ResolveEffectivePolicy(parsed, publishingDomain, useSubdomainPolicy, report);
            ReportSubdomainPolicy(parsed, publishingDomain, report);
            ReportReportingFindings(parsed, publishingDomain, record, report);

            return new DmarcResult(
                domain,
                record,
                source,
                policy,
                parsed.Pct,
                parsed.Adkim,
                parsed.Aspf,
                parsed.Rua,
                parsed.Ruf,
                report.Findings);
        }

        /// <summary>Tells whether a TXT record carries the <c>v=DMARC1</c> tag in any position.</summary>
        /// <param name="record">The TXT record, trimmed.</param>
        /// <returns>True when one part is the version tag.</returns>
        private static bool CarriesVersionTag(string record)
        {
            string[] parts = record.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string segment = parts[i].Trim();
                int equals = segment.IndexOf('=');
                if (equals <= 0)
                {
                    continue;
                }
                string tagName = segment.Substring(0, equals).Trim();
                string tagValue = segment.Substring(equals + 1).Trim();
                if (string.Equals(tagName, VersionTag, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(tagValue, VersionValue, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Checks that every external <c>mailto</c> destination authorizes the domain, by reading the
        /// <c>&lt;domain&gt;._report._dmarc.&lt;target&gt;</c> TXT record (RFC 7489 section 7.1).
        /// </summary>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="organizationalDomain">The organizational domain, whose addresses need no authorization.</param>
        /// <param name="uris">The report URIs of one tag.</param>
        /// <param name="tagName">The tag name, <c>rua</c> or <c>ruf</c>.</param>
        /// <param name="report">The report the findings go into.</param>
        /// <param name="resolver">The resolver.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>A task that ends when every destination is checked.</returns>
        private static async Task CheckAuthorizationAsync(
            string publishingDomain,
            string organizationalDomain,
            IReadOnlyList<string> uris,
            string tagName,
            DeliverabilityReport report,
            IDnsResolver resolver,
            CancellationToken ct)
        {
            for (int i = 0; i < uris.Count; i++)
            {
                string uri = uris[i];
                if (!string.Equals(SchemeOf(uri), "mailto", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string? target = MailtoDomain(uri);
                if (target == null)
                {
                    report.Add(Finding(
                        SyntaxCode,
                        DeliverabilitySeverity.Error,
                        "The " + tagName + " URI " + uri + " at " + publishingDomain + " names no destination domain.",
                        uri,
                        TagDoc));
                    continue;
                }
                if (IsSameOrSubdomain(target, organizationalDomain))
                {
                    continue;
                }

                string authorizationName = publishingDomain + "._report._dmarc." + target;
                DnsResult answer = await resolver.QueryTxtAsync(authorizationName, ct);
                if (answer.Status == DnsStatus.Timeout || answer.Status == DnsStatus.ServerFail)
                {
                    report.Add(DnsError("TXT", authorizationName, answer.Status));
                    continue;
                }
                if (answer.Status == DnsStatus.Ok && HasVersionRecord(answer.Records))
                {
                    continue;
                }

                report.Add(Finding(
                    "dmarc.report-uri-unauthorized",
                    DeliverabilitySeverity.Warning,
                    "The " + tagName + " URI " + uri + " at " + publishingDomain + " sends reports to " + target + ", which publishes no v=DMARC1 TXT record at " + authorizationName + " to authorize them.",
                    uri,
                    ExternalDoc));
            }
        }

        /// <summary>Reads the record at the domain, falls back to the organizational domain, then builds the result.</summary>
        /// <param name="domain">The normalized domain.</param>
        /// <param name="organizationalDomain">The normalized organizational domain.</param>
        /// <param name="resolver">The resolver.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>The result.</returns>
        private static async Task<DmarcResult> CheckCoreAsync(string domain, string organizationalDomain, IDnsResolver resolver, CancellationToken ct)
        {
            DeliverabilityReport report = new DeliverabilityReport();
            string name = "_dmarc." + domain;
            DnsResult answer = await resolver.QueryTxtAsync(name, ct);

            if (answer.Status == DnsStatus.Timeout || answer.Status == DnsStatus.ServerFail)
            {
                report.Add(DnsError("TXT", name, answer.Status));
                return Unusable(domain, DmarcPolicy.None, report);
            }

            ReportMisplacedRecords(name, answer.Records, report);
            List<string> records = SelectRecords(answer.Records);
            if (records.Count > 1)
            {
                report.Add(MultipleRecords(name, records));
                return Unusable(domain, DmarcPolicy.Missing, report);
            }
            if (records.Count == 1)
            {
                return await BuildAsync(domain, organizationalDomain, records[0], DmarcRecordSource.Domain, report, resolver, ct);
            }

            if (string.Equals(domain, organizationalDomain, StringComparison.Ordinal))
            {
                report.Add(Missing(domain, null));
                return Unusable(domain, DmarcPolicy.Missing, report);
            }

            // RFC 7489 section 6.6.3: no record at the subdomain means the organizational domain's record applies.
            string organizationalName = "_dmarc." + organizationalDomain;
            DnsResult organizationalAnswer = await resolver.QueryTxtAsync(organizationalName, ct);
            if (organizationalAnswer.Status == DnsStatus.Timeout || organizationalAnswer.Status == DnsStatus.ServerFail)
            {
                report.Add(DnsError("TXT", organizationalName, organizationalAnswer.Status));
                return Unusable(domain, DmarcPolicy.None, report);
            }

            ReportMisplacedRecords(organizationalName, organizationalAnswer.Records, report);
            List<string> organizationalRecords = SelectRecords(organizationalAnswer.Records);
            if (organizationalRecords.Count > 1)
            {
                report.Add(MultipleRecords(organizationalName, organizationalRecords));
                return Unusable(domain, DmarcPolicy.Missing, report);
            }
            if (organizationalRecords.Count == 1)
            {
                return await BuildAsync(domain, organizationalDomain, organizationalRecords[0], DmarcRecordSource.Organizational, report, resolver, ct);
            }

            report.Add(Missing(domain, organizationalDomain));
            return Unusable(domain, DmarcPolicy.Missing, report);
        }

        /// <summary>Builds the finding for a DNS answer that leaves the policy undetermined.</summary>
        /// <param name="type">The record type queried.</param>
        /// <param name="name">The name queried.</param>
        /// <param name="status">The answer status.</param>
        /// <returns>The warning finding.</returns>
        private static DeliverabilityFinding DnsError(string type, string name, DnsStatus status)
        {
            return Finding(
                "dmarc.dns-error",
                DeliverabilitySeverity.Warning,
                "The DNS " + type + " query for " + name + " returned " + status + ", so the DMARC policy is undetermined.",
                type + " " + name + " returned " + status,
                DiscoveryDoc);
        }

        /// <summary>Builds a finding.</summary>
        /// <param name="code">The stable dotted code.</param>
        /// <param name="severity">How much it matters.</param>
        /// <param name="message">The explanation.</param>
        /// <param name="evidence">The record, tag or name it is about.</param>
        /// <param name="docUrl">The RFC 7489 section that explains the rule.</param>
        /// <returns>The finding.</returns>
        private static DeliverabilityFinding Finding(string code, DeliverabilitySeverity severity, string message, string evidence, string docUrl)
        {
            return new DeliverabilityFinding(code, severity, message, evidence, docUrl);
        }

        /// <summary>Finds the first <c>p</c> tag in record order.</summary>
        /// <param name="tags">The record tags.</param>
        /// <returns>The tag index, or -1 when the record has no <c>p</c> tag.</returns>
        private static int FindPolicyIndex(List<DmarcTag> tags)
        {
            for (int i = 0; i < tags.Count; i++)
            {
                if (string.Equals(tags[i].Name, "p", StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// Tells whether an authorization answer carries the version tag, which is all RFC 7489 section 7.1 requires of
        /// the record.
        /// </summary>
        /// <param name="records">The TXT records of the authorization name.</param>
        /// <returns>True when one record starts with <c>v=DMARC1</c>.</returns>
        private static bool HasVersionRecord(IReadOnlyList<string> records)
        {
            for (int i = 0; i < records.Count; i++)
            {
                if (IsDmarcRecord(records[i].Trim()))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Tells whether a TXT record is a DMARC record: its first tag is <c>v=DMARC1</c> (RFC 7489 section 6.6.3 step
        /// 3 discards a record that does not begin with it), with the tag name compared ignoring case and the value
        /// exactly as section 6.4 requires.
        /// </summary>
        /// <param name="record">The TXT record.</param>
        /// <returns>True when the record begins with the version tag.</returns>
        private static bool IsDmarcRecord(string record)
        {
            string[] parts = record.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string segment = parts[i].Trim();
                if (segment.Length == 0)
                {
                    continue;
                }
                int equals = segment.IndexOf('=');
                if (equals <= 0)
                {
                    return false;
                }
                string name = segment.Substring(0, equals).Trim();
                string value = segment.Substring(equals + 1).Trim();
                return string.Equals(name, VersionTag, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(value, VersionValue, StringComparison.Ordinal);
            }
            return false;
        }

        /// <summary>Tells whether a name is a domain or one of its subdomains.</summary>
        /// <param name="name">The normalized name.</param>
        /// <param name="parent">The normalized parent domain.</param>
        /// <returns>True when the name equals the parent or ends with a dot and the parent.</returns>
        private static bool IsSameOrSubdomain(string name, string parent)
        {
            if (string.Equals(name, parent, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return name.EndsWith("." + parent, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Takes the destination domain of a <c>mailto</c> URI.</summary>
        /// <param name="uri">The URI.</param>
        /// <returns>The lower-cased domain after the last at sign, or null when the URI names none.</returns>
        private static string? MailtoDomain(string uri)
        {
            int colon = uri.IndexOf(':');
            if (colon < 0)
            {
                return null;
            }
            string rest = uri.Substring(colon + 1);
            int cut = rest.IndexOf('?');
            if (cut >= 0)
            {
                rest = rest.Substring(0, cut);
            }
            cut = rest.IndexOf('#');
            if (cut >= 0)
            {
                rest = rest.Substring(0, cut);
            }
            int at = rest.LastIndexOf('@');
            if (at < 0 || at == rest.Length - 1)
            {
                return null;
            }
            string target = rest.Substring(at + 1).Trim().TrimEnd('.');
            if (target.Length == 0)
            {
                return null;
            }
            return target.ToLowerInvariant();
        }

        /// <summary>Builds the finding for a domain with no DMARC record anywhere it was looked for.</summary>
        /// <param name="domain">The domain with no record.</param>
        /// <param name="organizationalDomain">The organizational domain that was tried, or null when it was not.</param>
        /// <returns>The error finding.</returns>
        private static DeliverabilityFinding Missing(string domain, string? organizationalDomain)
        {
            if (organizationalDomain == null)
            {
                return Finding(
                    "dmarc.missing",
                    DeliverabilitySeverity.Error,
                    "The domain " + domain + " publishes no DMARC record, so receivers have no policy for it and its subdomains.",
                    "no v=DMARC1 TXT record at _dmarc." + domain,
                    DiscoveryDoc);
            }
            return Finding(
                "dmarc.missing",
                DeliverabilitySeverity.Error,
                "The domain " + domain + " and its organizational domain " + organizationalDomain + " publish no DMARC record, so receivers have no policy for it.",
                "no v=DMARC1 TXT record at _dmarc." + domain + " or _dmarc." + organizationalDomain,
                DiscoveryDoc);
        }

        /// <summary>Builds the finding for a name that publishes more than one DMARC record.</summary>
        /// <param name="name">The name that holds the records.</param>
        /// <param name="records">The DMARC records found.</param>
        /// <returns>The error finding.</returns>
        private static DeliverabilityFinding MultipleRecords(string name, List<string> records)
        {
            // The evidence sorts the records, so the answer order a resolver returns never changes the finding.
            List<string> ordered = new List<string>(records);
            ordered.Sort(StringComparer.Ordinal);
            return Finding(
                "dmarc.multiple-records",
                DeliverabilitySeverity.Error,
                "The name " + name + " publishes " + records.Count.ToString(CultureInfo.InvariantCulture)
                + " DMARC records, and RFC 7489 allows one, so receivers treat the domain as having none.",
                string.Join(" | ", ordered),
                DiscoveryDoc);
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

        /// <summary>Reads the tags of one record and reports the tag-level problems.</summary>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="record">The record text.</param>
        /// <param name="report">The report the findings go into.</param>
        /// <returns>The parsed tags and whether they name a usable policy.</returns>
        private static DmarcParsed Parse(string publishingDomain, string record, DeliverabilityReport report)
        {
            DmarcParsed parsed = new DmarcParsed();
            List<DmarcTag> tags = ParseTags(publishingDomain, record, report);
            int policyIndex = FindPolicyIndex(tags);
            bool policyValid = ValidatePolicy(parsed, tags, policyIndex, publishingDomain, record, report);
            ApplyTags(parsed, tags, publishingDomain, report);
            parsed.HasPolicy = policyValid;
            return parsed;
        }

        /// <summary>Splits a record into trimmed <c>tag=value</c> entries and reports malformed parts.</summary>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="record">The record text.</param>
        /// <param name="report">The report the findings go into.</param>
        /// <returns>The parsed tags in record order.</returns>
        private static List<DmarcTag> ParseTags(string publishingDomain, string record, DeliverabilityReport report)
        {
            List<DmarcTag> tags = new List<DmarcTag>();
            string[] parts = record.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string segment = parts[i].Trim();
                if (segment.Length == 0)
                {
                    continue;
                }
                int equals = segment.IndexOf('=');
                if (equals <= 0)
                {
                    report.Add(Finding(
                        SyntaxCode,
                        DeliverabilitySeverity.Error,
                        RecordPrefix + publishingDomain + " has a part that is not tag=value: " + segment + ".",
                        segment,
                        TagDoc));
                    continue;
                }

                DmarcTag tag = new DmarcTag();
                tag.Name = segment.Substring(0, equals).Trim();
                tag.Value = segment.Substring(equals + 1).Trim();
                tag.Raw = segment;
                tags.Add(tag);
            }
            return tags;
        }

        /// <summary>Takes the lower-cased policy name of a valid <c>p</c> or <c>sp</c> value.</summary>
        /// <param name="value">The tag value.</param>
        /// <returns><c>none</c>, <c>quarantine</c> or <c>reject</c>, or null when the value names no policy.</returns>
        private static string? PolicyName(string value)
        {
            string lower = value.ToLowerInvariant();
            if (string.Equals(lower, "none", StringComparison.Ordinal)
                || string.Equals(lower, "quarantine", StringComparison.Ordinal)
                || string.Equals(lower, "reject", StringComparison.Ordinal))
            {
                return lower;
            }
            return null;
        }

        /// <summary>
        /// Reports a TXT record that carries <c>v=DMARC1</c> outside the first tag position. Discovery discards such a
        /// record (RFC 7489 section 6.6.3), so it never decides the policy, but the order is still the publisher's
        /// mistake and the record is reported as <c>dmarc.syntax</c>.
        /// </summary>
        /// <param name="name">The name that was queried.</param>
        /// <param name="records">The TXT records of that name.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void ReportMisplacedRecords(string name, IReadOnlyList<string> records, DeliverabilityReport report)
        {
            for (int i = 0; i < records.Count; i++)
            {
                string record = records[i].Trim();
                if (record.Length == 0 || IsDmarcRecord(record))
                {
                    continue;
                }
                if (!CarriesVersionTag(record))
                {
                    continue;
                }
                report.Add(Finding(
                    SyntaxCode,
                    DeliverabilitySeverity.Error,
                    "The TXT record at " + name + " carries v=DMARC1 but not as its first tag, so receivers discard it as a DMARC record.",
                    record,
                    TagDoc));
            }
        }

        /// <summary>Reports findings about the reporting tags of a parsed record.</summary>
        /// <param name="parsed">The parsed record.</param>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="record">The record text.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void ReportReportingFindings(DmarcParsed parsed, string publishingDomain, string record, DeliverabilityReport report)
        {
            if (!parsed.RuaPresent)
            {
                report.Add(Finding(
                    "dmarc.no-rua",
                    DeliverabilitySeverity.Warning,
                    RecordPrefix + publishingDomain + " names no rua, so receivers send no aggregate reports and the domain owner cannot see who sends as it.",
                    record,
                    TagDoc));
            }

            if (parsed.Pct.HasValue && parsed.Pct.Value < 100)
            {
                string pct = parsed.Pct.Value.ToString(CultureInfo.InvariantCulture);
                report.Add(Finding(
                    "dmarc.pct-partial",
                    DeliverabilitySeverity.Warning,
                    RecordPrefix + publishingDomain + " applies its policy to " + pct + " percent of messages, so the other "
                    + (100 - parsed.Pct.Value).ToString(CultureInfo.InvariantCulture) + " percent is monitored only.",
                    "pct=" + pct,
                    TagDoc));
            }
        }

        /// <summary>Reports a subdomain policy that is weaker than the domain policy.</summary>
        /// <param name="parsed">The parsed record.</param>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="report">The report the findings go into.</param>
        private static void ReportSubdomainPolicy(DmarcParsed parsed, string publishingDomain, DeliverabilityReport report)
        {
            string? published = parsed.Policy;
            string? subdomain = parsed.SubdomainPolicy;
            if (parsed.HasPolicy && published != null && subdomain != null && Strength(subdomain) < Strength(published))
            {
                report.Add(Finding(
                    "dmarc.subdomain-weaker",
                    DeliverabilitySeverity.Info,
                    RecordPrefix + publishingDomain + " asks for " + published + " on the domain but only " + subdomain + " on its subdomains, so a subdomain is easier to spoof than the domain itself.",
                    "p=" + published + " sp=" + subdomain,
                    TagDoc));
            }
        }

        /// <summary>Resolves the effective policy and reports the p=none finding.</summary>
        /// <param name="parsed">The parsed record.</param>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="useSubdomainPolicy">True when the record is the organizational one that covers a subdomain.</param>
        /// <param name="report">The report the findings go into.</param>
        /// <returns>The effective policy, or missing when no valid policy was parsed.</returns>
        private static DmarcPolicy ResolveEffectivePolicy(DmarcParsed parsed, string publishingDomain, bool useSubdomainPolicy, DeliverabilityReport report)
        {
            string? published = parsed.Policy;
            string? subdomain = parsed.SubdomainPolicy;
            DmarcPolicy policy = DmarcPolicy.Missing;
            if (parsed.HasPolicy && published != null)
            {
                string effective = published;
                if (useSubdomainPolicy && subdomain != null)
                {
                    effective = subdomain;
                }
                policy = ToPolicy(effective);

                if (string.Equals(published, "none", StringComparison.Ordinal))
                {
                    report.Add(Finding(
                        "dmarc.policy-none",
                        DeliverabilitySeverity.Info,
                        RecordPrefix + publishingDomain + " asks receivers to take no action on a failed message (p=none), which meets the Gmail and Yahoo minimum for bulk senders; quarantine or reject protects the domain.",
                        "p=none",
                        TagDoc));
                }
            }
            return policy;
        }

        /// <summary>Takes the scheme of a URI, or null when it has none.</summary>
        /// <param name="uri">The URI.</param>
        /// <returns>The text before the first colon, or null.</returns>
        private static string? SchemeOf(string uri)
        {
            int colon = uri.IndexOf(':');
            if (colon <= 0)
            {
                return null;
            }
            return uri.Substring(0, colon);
        }

        /// <summary>Keeps the TXT records that carry a <c>v=DMARC1</c> tag, trimmed, in answer order.</summary>
        /// <param name="records">The TXT records of one name.</param>
        /// <returns>The DMARC records.</returns>
        private static List<string> SelectRecords(IReadOnlyList<string> records)
        {
            List<string> dmarc = new List<string>();
            for (int i = 0; i < records.Count; i++)
            {
                string record = records[i].Trim();
                if (IsDmarcRecord(record))
                {
                    dmarc.Add(record);
                }
            }
            return dmarc;
        }

        /// <summary>Ranks a policy from weakest to strongest: none, quarantine, reject.</summary>
        /// <param name="name">The policy name.</param>
        /// <returns>0, 1 or 2.</returns>
        private static int Strength(string name)
        {
            if (string.Equals(name, "none", StringComparison.Ordinal))
            {
                return 0;
            }
            if (string.Equals(name, "quarantine", StringComparison.Ordinal))
            {
                return 1;
            }
            return 2;
        }

        /// <summary>Maps a policy name to the reported policy.</summary>
        /// <param name="name">The policy name.</param>
        /// <returns>The policy.</returns>
        private static DmarcPolicy ToPolicy(string name)
        {
            if (string.Equals(name, "none", StringComparison.Ordinal))
            {
                return DmarcPolicy.NoneMonitor;
            }
            if (string.Equals(name, "quarantine", StringComparison.Ordinal))
            {
                return DmarcPolicy.Quarantine;
            }
            return DmarcPolicy.Reject;
        }

        /// <summary>Builds a result for a record that could not be used.</summary>
        /// <param name="domain">The checked domain.</param>
        /// <param name="policy">The policy to report.</param>
        /// <param name="report">The report whose findings the result carries.</param>
        /// <returns>The result.</returns>
        private static DmarcResult Unusable(string domain, DmarcPolicy policy, DeliverabilityReport report)
        {
            return new DmarcResult(
                domain,
                null,
                DmarcRecordSource.None,
                policy,
                null,
                null,
                null,
                Array.Empty<string>(),
                Array.Empty<string>(),
                report.Findings);
        }

        /// <summary>Validates the p tag position and value and reports any problem.</summary>
        /// <param name="parsed">The parsed record.</param>
        /// <param name="tags">The record tags.</param>
        /// <param name="policyIndex">The index of the first p tag, or -1.</param>
        /// <param name="publishingDomain">The domain that publishes the record.</param>
        /// <param name="record">The record text.</param>
        /// <param name="report">The report the findings go into.</param>
        /// <returns>True when the record has a valid p tag.</returns>
        private static bool ValidatePolicy(DmarcParsed parsed, List<DmarcTag> tags, int policyIndex, string publishingDomain, string record, DeliverabilityReport report)
        {
            if (policyIndex < 0)
            {
                report.Add(Finding(
                    "dmarc.policy-invalid",
                    DeliverabilitySeverity.Error,
                    RecordPrefix + publishingDomain + " has no p tag, and RFC 7489 requires one that names the policy.",
                    record,
                    TagDoc));
                return false;
            }
            if (policyIndex != 1)
            {
                report.Add(Finding(
                    SyntaxCode,
                    DeliverabilitySeverity.Error,
                    RecordPrefix + publishingDomain + " does not put the p tag second, which the RFC 7489 section 6.3 grammar requires.",
                    tags[policyIndex].Raw,
                    TagDoc));
                return false;
            }

            string? policy = PolicyName(tags[policyIndex].Value);
            if (policy == null)
            {
                report.Add(Finding(
                    "dmarc.policy-invalid",
                    DeliverabilitySeverity.Error,
                    RecordPrefix + publishingDomain + " sets p=" + tags[policyIndex].Value + ", which is not none, quarantine or reject.",
                    tags[policyIndex].Raw,
                    TagDoc));
                return false;
            }

            parsed.Policy = policy;
            return true;
        }

        /// <summary>One parsed record: the tags the checks read and whether they name a usable policy.</summary>
        private sealed class DmarcParsed
        {
            public char? Adkim { get; set; }

            public char? Aspf { get; set; }

            public bool HasPolicy { get; set; }

            public int? Pct { get; set; }

            public string? Policy { get; set; }

            public List<string> Rua { get; } = new List<string>();

            public bool RuaPresent { get; set; }

            public List<string> Ruf { get; } = new List<string>();

            public string? SubdomainPolicy { get; set; }
        }

        /// <summary>One <c>tag=value</c> pair of a record.</summary>
        private sealed class DmarcTag
        {
            public string Name { get; set; } = string.Empty;

            public string Raw { get; set; } = string.Empty;

            public string Value { get; set; } = string.Empty;
        }
    }
}
