// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Spf
{
    /// <summary>
    /// Checks a domain's SPF publication against RFC 7208: that a record exists and is alone, that every token is valid,
    /// that the tree of <c>include</c> and <c>redirect</c> terms stays inside the 10-lookup and 2-void-lookup limits,
    /// that it has no loop, and that the record that decides the policy gives receivers a usable verdict. That record is
    /// the checked domain's own record and, when a <c>redirect</c> is followed, the record it names, because a
    /// <c>redirect</c> target replaces the root's verdict (RFC 7208 section 6.1); an <c>include</c> never does. It also
    /// flattens the tree to the IPv4 and IPv6 ranges it authorizes. A normal audit outcome, including a missing or broken record, is a
    /// finding; only a blank domain or a null resolver throws.
    /// </summary>
    public static class SpfChecker
    {
        private const int MaxLookups = 10;
        private const int MaxMxHosts = 10;
        private const int MaxRanges = 500;
        private const int MaxRecordBytes = 450;
        private const int MaxTraversalLookups = 50;
        private const int MaxVoidLookups = 2;
        private const string RecordPrefix = "The SPF record at ";
        private const string SectionLookupLimit = "4.6.4";
        private const string SpfVersion = "v=spf1";
        private const string TreePrefix = "The SPF tree for ";

        private static readonly string RfcDocument = new UriBuilder(Uri.UriSchemeHttps, "www.rfc-editor.org")
        {
            Path = "/rfc/rfc7208"
        }.Uri.AbsoluteUri;

        /// <summary>Checks the SPF record of a domain.</summary>
        /// <param name="domain">The domain, for example <c>example.com</c>.</param>
        /// <param name="resolver">The resolver every DNS read goes through.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>The record, the counts, the authorized ranges and the findings.</returns>
        /// <exception cref="ArgumentException"><paramref name="domain"/> is null, empty or white space.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="resolver"/> is null.</exception>
        public static Task<SpfResult> CheckAsync(string domain, IDnsResolver resolver, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("A domain is required.", nameof(domain));
            }
            if (resolver == null)
            {
                throw new ArgumentNullException(nameof(resolver));
            }
            return CheckCoreAsync(NormalizeName(domain), resolver, ct);
        }

        /// <summary>Reads the record and walks it.</summary>
        /// <param name="domain">The normalized domain.</param>
        /// <param name="resolver">The resolver.</param>
        /// <param name="ct">Cancels the DNS reads.</param>
        /// <returns>The result.</returns>
        private static async Task<SpfResult> CheckCoreAsync(string domain, IDnsResolver resolver, CancellationToken ct)
        {
            DnsResult answer = await resolver.QueryTxtAsync(domain, ct);
            if (answer.Status != DnsStatus.Ok)
            {
                DeliverabilityReport report = new DeliverabilityReport();
                if (answer.Status == DnsStatus.Timeout || answer.Status == DnsStatus.ServerFail)
                {
                    report.Add(DnsError("TXT", domain, answer.Status));
                }
                else
                {
                    report.Add(Missing(domain));
                }
                return new SpfResult(domain, null, 0, 0, Array.Empty<string>(), Array.Empty<string>(), report.Findings);
            }

            List<string> records = SelectRecords(answer.Records);
            if (records.Count == 1)
            {
                SpfWalker walker = new SpfWalker(resolver);
                List<string> path = new List<string>();
                path.Add(domain);
                await walker.WalkAsync(domain, records[0], path, true, ct);
                return walker.Build(domain, records[0]);
            }

            DeliverabilityReport one = new DeliverabilityReport();
            if (records.Count == 0)
            {
                one.Add(Missing(domain));
            }
            else
            {
                one.Add(MultipleRecords(domain, records));
            }
            return new SpfResult(domain, null, 0, 0, Array.Empty<string>(), Array.Empty<string>(), one.Findings);
        }

        /// <summary>Builds the finding for a DNS answer that stops a branch of the tree.</summary>
        /// <param name="type">The record type queried.</param>
        /// <param name="name">The name queried.</param>
        /// <param name="status">The answer status.</param>
        /// <returns>The warning finding.</returns>
        private static DeliverabilityFinding DnsError(string type, string name, DnsStatus status)
        {
            return Finding(
                "spf.dns-error",
                DeliverabilitySeverity.Warning,
                "The DNS " + type + " query for " + name + " returned " + status + ", so that branch of the SPF tree is not followed.",
                type + " " + name + " returned " + status,
                "4.4");
        }

        /// <summary>Builds a finding whose documentation is a section of RFC 7208.</summary>
        /// <param name="code">The stable dotted code.</param>
        /// <param name="severity">How much it matters.</param>
        /// <param name="message">The explanation.</param>
        /// <param name="evidence">The record, token or name it is about.</param>
        /// <param name="section">The RFC 7208 section number.</param>
        /// <returns>The finding.</returns>
        private static DeliverabilityFinding Finding(string code, DeliverabilitySeverity severity, string message, string evidence, string section)
        {
            return new DeliverabilityFinding(code, severity, message, evidence, RfcDocument + "#section-" + section);
        }

        /// <summary>Builds the finding for a domain that publishes no SPF record.</summary>
        /// <param name="domain">The domain with no record.</param>
        /// <returns>The error finding.</returns>
        private static DeliverabilityFinding Missing(string domain)
        {
            return Finding(
                "spf.missing",
                DeliverabilitySeverity.Error,
                "The domain " + domain + " publishes no SPF record, so receivers cannot check which hosts may send as it.",
                "no " + SpfVersion + " TXT record at " + domain,
                "4.5");
        }

        /// <summary>Builds the finding for a domain that publishes more than one SPF record.</summary>
        /// <param name="domain">The domain with several records.</param>
        /// <param name="records">The SPF records found.</param>
        /// <returns>The error finding.</returns>
        private static DeliverabilityFinding MultipleRecords(string domain, List<string> records)
        {
            // The evidence sorts the records, so the answer order a resolver returns never changes the finding.
            List<string> ordered = new List<string>(records);
            ordered.Sort(StringComparer.Ordinal);
            return Finding(
                "spf.multiple-records",
                DeliverabilitySeverity.Error,
                "The domain " + domain + " publishes " + records.Count.ToString(CultureInfo.InvariantCulture)
                + " SPF records, and RFC 7208 allows one, so receivers return permerror.",
                string.Join(" | ", ordered),
                "4.5");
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

        /// <summary>Keeps the TXT records that are SPF records, trimmed, in answer order.</summary>
        /// <param name="records">The TXT records of one name.</param>
        /// <returns>The SPF records.</returns>
        private static List<string> SelectRecords(IReadOnlyList<string> records)
        {
            List<string> spf = new List<string>();
            for (int i = 0; i < records.Count; i++)
            {
                string record = records[i].Trim();
                if (SpfRecordParser.IsVersion(record))
                {
                    spf.Add(record);
                }
            }
            return spf;
        }

        /// <summary>Walks one tree and collects its counts, ranges and findings.</summary>
        private sealed class SpfWalker
        {
            private readonly DeliverabilityReport _findings = new DeliverabilityReport();
            private readonly List<string> _lookupPath = new List<string>();
            private readonly SortedSet<string> _ranges = new SortedSet<string>(StringComparer.Ordinal);
            private readonly IDnsResolver _resolver;
            private bool _capped;
            private int _lookupCount;
            private int _voidCount;

            /// <summary>Creates a walker.</summary>
            /// <param name="resolver">The resolver every read goes through.</param>
            internal SpfWalker(IDnsResolver resolver)
            {
                _resolver = resolver;
            }

            /// <summary>Builds the result once the tree has been walked.</summary>
            /// <param name="domain">The domain that was checked.</param>
            /// <param name="record">The record that was read.</param>
            /// <returns>The result, with every finding sorted.</returns>
            internal SpfResult Build(string domain, string record)
            {
                List<string> ranges = new List<string>();
                foreach (string range in _ranges)
                {
                    if (ranges.Count == MaxRanges)
                    {
                        _findings.Add(Finding(
                            "spf.ranges-truncated",
                            DeliverabilitySeverity.Info,
                            TreePrefix + domain + " authorizes more than " + MaxRanges.ToString(CultureInfo.InvariantCulture)
                            + " address ranges, so the list stops at " + MaxRanges.ToString(CultureInfo.InvariantCulture) + ".",
                            MaxRanges.ToString(CultureInfo.InvariantCulture) + " ranges",
                            "5.6"));
                        break;
                    }
                    ranges.Add(range);
                }

                if (_lookupCount > MaxLookups)
                {
                    _findings.Add(Finding(
                        "spf.too-many-lookups",
                        DeliverabilitySeverity.Error,
                        TreePrefix + domain + " needs " + _lookupCount.ToString(CultureInfo.InvariantCulture)
                        + " DNS lookups, over the RFC 7208 limit of " + MaxLookups.ToString(CultureInfo.InvariantCulture) + ", so receivers return permerror.",
                        _lookupCount.ToString(CultureInfo.InvariantCulture) + " lookups: " + string.Join(", ", _lookupPath),
                        SectionLookupLimit));
                }
                if (_voidCount > MaxVoidLookups)
                {
                    _findings.Add(Finding(
                        "spf.too-many-void-lookups",
                        DeliverabilitySeverity.Error,
                        TreePrefix + domain + " has " + _voidCount.ToString(CultureInfo.InvariantCulture)
                        + " void lookups, over the RFC 7208 limit of " + MaxVoidLookups.ToString(CultureInfo.InvariantCulture) + ".",
                        _voidCount.ToString(CultureInfo.InvariantCulture) + " void lookups",
                        SectionLookupLimit));
                }
                if (_capped)
                {
                    _findings.Add(Finding(
                        "spf.lookup-traversal-capped",
                        DeliverabilitySeverity.Info,
                        TreePrefix + domain + " was not followed past " + MaxTraversalLookups.ToString(CultureInfo.InvariantCulture)
                        + " lookups, so the counts and the ranges are a lower bound.",
                        MaxTraversalLookups.ToString(CultureInfo.InvariantCulture) + " lookups",
                        SectionLookupLimit));
                }

                return new SpfResult(domain, record, _lookupCount, _voidCount, _lookupPath, ranges, _findings.Findings);
            }

            /// <summary>Walks one record, then follows its includes and redirect.</summary>
            /// <param name="domain">The domain that publishes the record.</param>
            /// <param name="record">The record text.</param>
            /// <param name="path">The domains on the current include and redirect path, including this one.</param>
            /// <param name="isPolicyRecord">
            /// True for the record that decides the policy: the checked domain's own record and any record reached by a
            /// redirect, because a redirect target replaces the root's verdict (RFC 7208 section 6.1).
            /// </param>
            /// <param name="ct">Cancels the DNS reads.</param>
            /// <returns>A task that ends when the branch is walked.</returns>
            internal async Task WalkAsync(string domain, string record, IReadOnlyList<string> path, bool isPolicyRecord, CancellationToken ct)
            {
                ReportRecordLength(domain, record);
                SpfParsed parsed = SpfRecordParser.Parse(record);
                ReportParsed(domain, record, parsed);
                TermState state = new TermState();
                if (!await WalkTermsAsync(domain, parsed, path, isPolicyRecord, state, ct))
                {
                    return;
                }

                if (state.HasAll)
                {
                    string? ignoredRedirect = parsed.Redirect;
                    if (ignoredRedirect != null)
                    {
                        _findings.Add(Finding(
                            "spf.redirect-ignored",
                            DeliverabilitySeverity.Info,
                            RecordPrefix + domain + " has both all and redirect, so redirect is ignored (RFC 7208 section 6.1).",
                            "redirect=" + ignoredRedirect,
                            "6.1"));
                    }
                    if (isPolicyRecord)
                    {
                        AddAllFinding(domain, state.AllQualifier, record);
                    }
                    return;
                }

                string? redirect = parsed.Redirect;
                if (redirect != null)
                {
                    if (!TakeLookup("redirect:" + NormalizeName(redirect)))
                    {
                        return;
                    }
                    if (redirect.IndexOf('%') >= 0)
                    {
                        return;
                    }
                    await FollowAsync(NormalizeName(redirect), path, true, isPolicyRecord, ct);
                    return;
                }

                if (isPolicyRecord)
                {
                    _findings.Add(Finding(
                        "spf.no-all",
                        DeliverabilitySeverity.Warning,
                        RecordPrefix + domain + " has no all mechanism and no redirect, so receivers get no verdict for a sender the record does not name.",
                        record,
                        "4.7"));
                }
            }

            /// <summary>Adds resolved addresses as /32 or /128 ranges.</summary>
            /// <param name="records">The addresses as text.</param>
            /// <param name="ipv4">True for IPv4 answers.</param>
            private void AddAddresses(IReadOnlyList<string> records, bool ipv4)
            {
                for (int i = 0; i < records.Count; i++)
                {
                    IPAddress? address;
                    if (!IPAddress.TryParse(records[i].Trim(), out address) || address == null)
                    {
                        continue;
                    }
                    bool isV4 = address.AddressFamily == AddressFamily.InterNetwork;
                    if (isV4 != ipv4)
                    {
                        continue;
                    }
                    if (ipv4)
                    {
                        _ranges.Add(address.ToString() + "/32");
                    }
                    else
                    {
                        _ranges.Add(address.ToString() + "/128");
                    }
                }
            }

            /// <summary>Reports the verdict an <c>all</c> term gives.</summary>
            /// <param name="domain">The checked domain.</param>
            /// <param name="qualifier">The qualifier of the <c>all</c> term.</param>
            /// <param name="record">The record, for evidence.</param>
            private void AddAllFinding(string domain, char qualifier, string record)
            {
                if (qualifier == '-')
                {
                    return;
                }
                if (qualifier == '~')
                {
                    _findings.Add(Finding(
                        "spf.all-softfail",
                        DeliverabilitySeverity.Info,
                        RecordPrefix + domain + " ends with ~all, so unlisted senders are a soft failure that receivers may still deliver.",
                        record,
                        "5.1"));
                    return;
                }
                if (qualifier == '?')
                {
                    _findings.Add(Finding(
                        "spf.all-neutral",
                        DeliverabilitySeverity.Warning,
                        RecordPrefix + domain + " ends with ?all, so receivers get no verdict about unlisted senders.",
                        record,
                        "5.1"));
                    return;
                }
                _findings.Add(Finding(
                    "spf.all-pass",
                    DeliverabilitySeverity.Error,
                    RecordPrefix + domain + " ends with +all or a bare all, which authorizes every sender in the world to send as the domain.",
                    record,
                    "5.1"));
            }

            /// <summary>Adds the range an <c>ip4</c> or <c>ip6</c> term names.</summary>
            /// <param name="term">The term.</param>
            private void AddNetwork(SpfTerm term)
            {
                IPAddress? address = term.Address;
                if (address == null)
                {
                    throw new InvalidOperationException("The SPF parser produced an " + term.Name + " term without an address.");
                }
                _ranges.Add(address.ToString() + "/" + term.PrefixLength.ToString(CultureInfo.InvariantCulture));
            }

            /// <summary>Tells whether the path already holds a domain.</summary>
            /// <param name="path">The normalized domains on the current path.</param>
            /// <param name="domain">The normalized domain.</param>
            /// <returns>True when the domain is already on the path.</returns>
            private static bool ContainsDomain(IReadOnlyList<string> path, string domain)
            {
                for (int i = 0; i < path.Count; i++)
                {
                    if (string.Equals(path[i], domain, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
                return false;
            }

            /// <summary>Renders the path a loop closes.</summary>
            /// <param name="path">The normalized domains on the current path.</param>
            /// <param name="domain">The domain that closes the loop.</param>
            /// <returns>The path as <c>a -&gt; b -&gt; a</c>.</returns>
            private static string DescribePath(IReadOnlyList<string> path, string domain)
            {
                return string.Join(" -> ", path) + " -> " + domain;
            }

            /// <summary>Takes the domain a term names, or the record's own domain when it names none.</summary>
            /// <param name="term">The term.</param>
            /// <param name="domain">The domain that publishes the record.</param>
            /// <returns>The target domain.</returns>
            private static string EffectiveDomain(SpfTerm term, string domain)
            {
                string? target = term.Domain;
                if (target == null)
                {
                    return domain;
                }
                return target;
            }

            /// <summary>Reads the addresses an <c>a</c> mechanism selects, and counts a void lookup when none exists.</summary>
            /// <param name="target">The normalized target domain.</param>
            /// <param name="ct">Cancels the DNS reads.</param>
            /// <returns>A task that ends when the answers are read.</returns>
            private async Task FollowAddressAsync(string target, CancellationToken ct)
            {
                DnsResult v4 = await _resolver.QueryAAsync(target, ct);
                DnsResult v6 = await _resolver.QueryAaaaAsync(target, ct);
                bool resolved = false;

                if (v4.Status == DnsStatus.Ok)
                {
                    resolved = true;
                    AddAddresses(v4.Records, true);
                }
                else if (v4.Status == DnsStatus.Timeout || v4.Status == DnsStatus.ServerFail)
                {
                    _findings.Add(DnsError("A", target, v4.Status));
                }

                if (v6.Status == DnsStatus.Ok)
                {
                    resolved = true;
                    AddAddresses(v6.Records, false);
                }
                else if (v6.Status == DnsStatus.Timeout || v6.Status == DnsStatus.ServerFail)
                {
                    _findings.Add(DnsError("AAAA", target, v6.Status));
                }

                if (!resolved)
                {
                    _voidCount++;
                }
            }

            /// <summary>Follows an <c>include</c> or a <c>redirect</c> to its target record.</summary>
            /// <param name="target">The normalized target domain.</param>
            /// <param name="path">The domains on the current path.</param>
            /// <param name="isRedirect">True for a redirect, false for an include.</param>
            /// <param name="isPolicyRecord">True when the record that names this term decides the policy.</param>
            /// <param name="ct">Cancels the DNS reads.</param>
            /// <returns>A task that ends when the branch is walked.</returns>
            private async Task FollowAsync(string target, IReadOnlyList<string> path, bool isRedirect, bool isPolicyRecord, CancellationToken ct)
            {
                if (ContainsDomain(path, target))
                {
                    _findings.Add(Finding(
                        "spf.include-loop",
                        DeliverabilitySeverity.Error,
                        "The " + TermName(isRedirect) + " of " + target + " closes a loop in the SPF tree (" + DescribePath(path, target)
                        + "), so evaluation would never end.",
                        TermName(isRedirect) + ":" + target,
                        SectionLookupLimit));
                    return;
                }

                DnsResult answer = await _resolver.QueryTxtAsync(target, ct);
                if (answer.Status != DnsStatus.Ok)
                {
                    if (answer.Status == DnsStatus.NxDomain || answer.Status == DnsStatus.NoData)
                    {
                        _voidCount++;
                        if (isRedirect)
                        {
                            _findings.Add(Finding(
                                "spf.missing",
                                DeliverabilitySeverity.Error,
                                "The redirect target " + target + " publishes no SPF record, so the redirect cannot be followed.",
                                "redirect:" + target,
                                "4.5"));
                        }
                        else
                        {
                            _findings.Add(Finding(
                                "spf.include-missing",
                                DeliverabilitySeverity.Error,
                                "The include target " + target + " publishes no TXT record, which is a permanent error for the domain.",
                                "include:" + target,
                                "5.2"));
                        }
                        return;
                    }
                    _findings.Add(DnsError("TXT", target, answer.Status));
                    return;
                }

                List<string> records = SelectRecords(answer.Records);
                if (records.Count == 0)
                {
                    if (isRedirect)
                    {
                        _findings.Add(Finding(
                            "spf.missing",
                            DeliverabilitySeverity.Error,
                            "The redirect target " + target + " publishes no SPF record, so the redirect cannot be followed.",
                            "redirect:" + target,
                            "4.5"));
                    }
                    else
                    {
                        _findings.Add(Finding(
                            "spf.include-missing",
                            DeliverabilitySeverity.Error,
                            "The include target " + target + " publishes no SPF record, which is a permanent error for the domain.",
                            "include:" + target,
                            "5.2"));
                    }
                    return;
                }
                if (records.Count > 1)
                {
                    _findings.Add(MultipleRecords(target, records));
                    return;
                }

                List<string> next = new List<string>(path);
                next.Add(target);
                // A redirect replaces the verdict of the record that names it, but an include never sets the root's
                // verdict (RFC 7208 section 5.2), so a redirect inside an include stays off the policy path.
                await WalkAsync(target, records[0], next, isPolicyRecord && isRedirect, ct);
            }

            /// <summary>Reads an <c>exists</c> name, and counts a void lookup when it does not exist.</summary>
            /// <param name="target">The normalized target name.</param>
            /// <param name="ct">Cancels the DNS read.</param>
            /// <returns>A task that ends when the answer is read.</returns>
            private async Task FollowExistsAsync(string target, CancellationToken ct)
            {
                DnsResult answer = await _resolver.QueryAAsync(target, ct);
                if (answer.Status == DnsStatus.NxDomain || answer.Status == DnsStatus.NoData)
                {
                    _voidCount++;
                    return;
                }
                if (answer.Status != DnsStatus.Ok)
                {
                    _findings.Add(DnsError("A", target, answer.Status));
                }
            }

            /// <summary>Reads the MX hosts an <c>mx</c> mechanism selects and their addresses.</summary>
            /// <param name="target">The normalized target domain.</param>
            /// <param name="ct">Cancels the DNS reads.</param>
            /// <returns>A task that ends when the answers are read.</returns>
            private async Task FollowMxAsync(string target, CancellationToken ct)
            {
                DnsResult answer = await _resolver.QueryMxAsync(target, ct);
                if (answer.Status == DnsStatus.NxDomain || answer.Status == DnsStatus.NoData)
                {
                    _voidCount++;
                    return;
                }
                if (answer.Status != DnsStatus.Ok)
                {
                    _findings.Add(DnsError("MX", target, answer.Status));
                    return;
                }

                if (answer.Records.Count > MaxMxHosts)
                {
                    _findings.Add(Finding(
                        "spf.too-many-mx-hosts",
                        DeliverabilitySeverity.Error,
                        "The mx term for " + target + " names " + answer.Records.Count.ToString(CultureInfo.InvariantCulture)
                        + " hosts, over the RFC 7208 limit of " + MaxMxHosts.ToString(CultureInfo.InvariantCulture) + ".",
                        "mx:" + target,
                        SectionLookupLimit));
                }

                for (int i = 0; i < answer.Records.Count; i++)
                {
                    string host = HostOf(answer.Records[i]);
                    if (host.Length == 0)
                    {
                        continue;
                    }
                    await FollowMxHostAsync(host, ct);
                }
            }

            private async Task FollowMxHostAsync(string host, CancellationToken ct)
            {
                DnsResult v4 = await _resolver.QueryAAsync(host, ct);
                if (v4.Status == DnsStatus.Ok)
                {
                    AddAddresses(v4.Records, true);
                }
                else if (v4.Status == DnsStatus.Timeout || v4.Status == DnsStatus.ServerFail)
                {
                    _findings.Add(DnsError("A", host, v4.Status));
                }
                DnsResult v6 = await _resolver.QueryAaaaAsync(host, ct);
                if (v6.Status == DnsStatus.Ok)
                {
                    AddAddresses(v6.Records, false);
                }
                else if (v6.Status == DnsStatus.Timeout || v6.Status == DnsStatus.ServerFail)
                {
                    _findings.Add(DnsError("AAAA", host, v6.Status));
                }
            }

            /// <summary>Takes the host out of an MX record such as <c>10 mail.example.com</c>.</summary>
            /// <param name="record">The MX record.</param>
            /// <returns>The host, or the whole record when it has no preference.</returns>
            private static string HostOf(string record)
            {
                string trimmed = record.Trim();
                int space = trimmed.IndexOf(' ');
                if (space < 0)
                {
                    return trimmed;
                }
                return trimmed.Substring(space + 1).Trim();
            }

            private async Task<bool> ProcessAddressAsync(SpfTerm term, string domain, CancellationToken ct)
            {
                string addressTarget = NormalizeName(EffectiveDomain(term, domain));
                if (!TakeLookup("a:" + addressTarget))
                {
                    return false;
                }
                if (!term.HasMacro)
                {
                    await FollowAddressAsync(addressTarget, ct);
                }
                return true;
            }

            private async Task<bool> ProcessExistsAsync(SpfTerm term, CancellationToken ct)
            {
                string existsTarget = NormalizeName(RequiredDomain(term));
                if (!TakeLookup("exists:" + existsTarget))
                {
                    return false;
                }
                if (!term.HasMacro)
                {
                    await FollowExistsAsync(existsTarget, ct);
                }
                return true;
            }

            private async Task<bool> ProcessIncludeAsync(SpfTerm term, IReadOnlyList<string> path, bool isPolicyRecord, CancellationToken ct)
            {
                string includeTarget = NormalizeName(RequiredDomain(term));
                if (!TakeLookup("include:" + includeTarget))
                {
                    return false;
                }
                if (!term.HasMacro)
                {
                    await FollowAsync(includeTarget, path, false, isPolicyRecord, ct);
                }
                return true;
            }

            private async Task<bool> ProcessMxAsync(SpfTerm term, string domain, CancellationToken ct)
            {
                string mxTarget = NormalizeName(EffectiveDomain(term, domain));
                if (!TakeLookup("mx:" + mxTarget))
                {
                    return false;
                }
                if (!term.HasMacro)
                {
                    await FollowMxAsync(mxTarget, ct);
                }
                return true;
            }

            private bool ProcessPtr(SpfTerm term, string domain)
            {
                string ptrTarget = NormalizeName(EffectiveDomain(term, domain));
                if (!TakeLookup("ptr:" + ptrTarget))
                {
                    return false;
                }
                _findings.Add(Finding(
                    "spf.ptr-used",
                    DeliverabilitySeverity.Warning,
                    RecordPrefix + domain + " uses ptr, which RFC 7208 discourages because the lookup is slow and easy to fool.",
                    term.Raw,
                    "5.5"));
                return true;
            }

            private async Task<bool> ProcessTermAsync(SpfTerm term, string domain, IReadOnlyList<string> path, bool isPolicyRecord, TermState state, CancellationToken ct)
            {
                if (string.Equals(term.Name, "all", StringComparison.Ordinal))
                {
                    state.HasAll = true;
                    state.AllQualifier = term.Qualifier;
                    return true;
                }
                if (string.Equals(term.Name, "ip4", StringComparison.Ordinal) || string.Equals(term.Name, "ip6", StringComparison.Ordinal))
                {
                    AddNetwork(term);
                    return true;
                }
                if (string.Equals(term.Name, "ptr", StringComparison.Ordinal))
                {
                    return ProcessPtr(term, domain);
                }
                if (string.Equals(term.Name, "include", StringComparison.Ordinal))
                {
                    return await ProcessIncludeAsync(term, path, isPolicyRecord, ct);
                }
                if (string.Equals(term.Name, "exists", StringComparison.Ordinal))
                {
                    return await ProcessExistsAsync(term, ct);
                }
                if (string.Equals(term.Name, "a", StringComparison.Ordinal))
                {
                    return await ProcessAddressAsync(term, domain, ct);
                }
                if (string.Equals(term.Name, "mx", StringComparison.Ordinal))
                {
                    return await ProcessMxAsync(term, domain, ct);
                }
                return true;
            }

            private void ReportParsed(string domain, string record, SpfParsed parsed)
            {
                for (int i = 0; i < parsed.SyntaxErrors.Count; i++)
                {
                    string token = parsed.SyntaxErrors[i];
                    _findings.Add(Finding(
                        "spf.syntax",
                        DeliverabilitySeverity.Error,
                        RecordPrefix + domain + " has a token that is not valid SPF: " + token + ".",
                        token,
                        "4.6"));
                }
                if (parsed.HasMacro)
                {
                    _findings.Add(Finding(
                        "spf.macros-not-evaluated",
                        DeliverabilitySeverity.Info,
                        RecordPrefix + domain + " uses a macro, which is checked for syntax only, so the terms that use it are not followed.",
                        record,
                        "7"));
                }
            }

            private void ReportRecordLength(string domain, string record)
            {
                if (record.Length > MaxRecordBytes)
                {
                    _findings.Add(Finding(
                        "spf.record-large",
                        DeliverabilitySeverity.Info,
                        RecordPrefix + domain + " is " + record.Length.ToString(CultureInfo.InvariantCulture)
                        + " bytes, over 450, so it can exceed a UDP answer and need a TCP retry.",
                        record,
                        "3.4"));
                }
            }

            /// <summary>Takes the domain an <c>include</c> or <c>exists</c> term must name.</summary>
            /// <param name="term">The term.</param>
            /// <returns>The target domain.</returns>
            /// <exception cref="InvalidOperationException">The parser produced a term without a domain.</exception>
            private static string RequiredDomain(SpfTerm term)
            {
                string? domain = term.Domain;
                if (domain == null)
                {
                    throw new InvalidOperationException("The SPF parser produced an " + term.Name + " term without a domain.");
                }
                return domain;
            }

            /// <summary>Counts one lookup, or stops the walk when the traversal cap is reached.</summary>
            /// <param name="step">The lookup as a path step, for example <c>include:_spf.example.net</c>.</param>
            /// <returns>True when the lookup was counted and its branch may be followed.</returns>
            private bool TakeLookup(string step)
            {
                if (_lookupCount >= MaxTraversalLookups)
                {
                    _capped = true;
                    return false;
                }
                _lookupCount++;
                _lookupPath.Add(step);
                return true;
            }

            /// <summary>The term name, for a message.</summary>
            /// <param name="isRedirect">True for a redirect.</param>
            /// <returns><c>redirect</c> or <c>include</c>.</returns>
            private static string TermName(bool isRedirect)
            {
                if (isRedirect)
                {
                    return "redirect";
                }
                return "include";
            }

            private async Task<bool> WalkTermsAsync(string domain, SpfParsed parsed, IReadOnlyList<string> path, bool isPolicyRecord, TermState state, CancellationToken ct)
            {
                for (int i = 0; i < parsed.Terms.Count; i++)
                {
                    if (!await ProcessTermAsync(parsed.Terms[i], domain, path, isPolicyRecord, state, ct))
                    {
                        return false;
                    }
                }
                return true;
            }

            private sealed class TermState
            {
                internal char AllQualifier { get; set; } = '+';

                internal bool HasAll { get; set; }
            }
        }
    }
}
