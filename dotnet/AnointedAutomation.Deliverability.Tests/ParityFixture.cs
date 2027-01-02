// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability;
using AnointedAutomation.Deliverability.Dkim;
using AnointedAutomation.Deliverability.Dmarc;
using AnointedAutomation.Deliverability.Spf;
using AnointedAutomation.Deliverability.TenDlc;
using AnointedAutomation.Deliverability.Unsubscribe;

namespace AnointedAutomation.Deliverability.Tests
{

    /// <summary>
    /// One shared parity fixture (#846): the DNS answers, headers or registration a check reads, and the exact report
    /// JSON both stacks must print for it. The file is strict: an unknown or missing key is an error, so a typo cannot
    /// pass as an untouched default.
    /// </summary>
    internal sealed class ParityFixture
    {
        private ParityFixture(
            string path,
            string check,
            (string Domain, string Organization, IReadOnlyList<string> Selectors, JsonElement Records) dns,
            (string Headers, MessageKind Kind) message,
            JsonElement registration,
            ParityProfile? profile,
            JsonElement expected)
        {
            Path = path;
            Check = check;
            Domain = dns.Domain;
            OrganizationalDomain = dns.Organization;
            Selectors = dns.Selectors;
            Records = dns.Records;
            Headers = message.Headers;
            Kind = message.Kind;
            Registration = registration;
            Profile = profile;
            Expected = expected;
        }

        /// <summary>Which check the fixture runs: <c>spf</c>, <c>dkim</c>, <c>dmarc</c>, <c>headers</c> or <c>sms</c>.</summary>
        internal string Check { get; }

        /// <summary>The domain, for a DNS fixture.</summary>
        internal string Domain { get; }

        /// <summary>The exact report JSON the fixture expects, as written in the file.</summary>
        internal JsonElement Expected { get; }

        /// <summary>The raw header block, for a header fixture.</summary>
        internal string Headers { get; }

        /// <summary>Marketing or transactional, for a header fixture.</summary>
        internal MessageKind Kind { get; }

        /// <summary>The organizational domain, for a DMARC fixture.</summary>
        internal string OrganizationalDomain { get; }

        /// <summary>The fixture path, for a failure message.</summary>
        internal string Path { get; }

        /// <summary>The declared sending profile, for a DNS fixture.</summary>
        internal ParityProfile? Profile { get; }

        /// <summary>The DNS answers, for a DNS fixture.</summary>
        internal JsonElement Records { get; }

        /// <summary>The registration, for an SMS fixture.</summary>
        internal JsonElement Registration { get; }

        /// <summary>The selectors, for a DKIM fixture.</summary>
        internal IReadOnlyList<string> Selectors { get; }

        /// <summary>True when the fixture needs a DNS resolver.</summary>
        internal bool UsesDns
        {
            get
            {
                return string.Equals(Check, "spf", StringComparison.Ordinal)
                    || string.Equals(Check, "dkim", StringComparison.Ordinal)
                    || string.Equals(Check, "dmarc", StringComparison.Ordinal);
            }
        }

        /// <summary>Builds the fake resolver a DNS fixture needs.</summary>
        /// <returns>The resolver, or an empty one for a fixture that does not read DNS.</returns>
        internal FakeDnsResolver CreateResolver()
        {
            if (!UsesDns)
            {
                return new FakeDnsResolver();
            }
            return FakeDnsResolver.FromFixture(Records);
        }

        /// <summary>Reads the finding codes the fixture expects.</summary>
        /// <returns>The codes, in report order.</returns>
        internal IEnumerable<string> ExpectedCodes()
        {
            JsonElement findings = Required(Expected, "findings", Path);
            foreach (JsonElement finding in findings.EnumerateArray())
            {
                yield return Text(Required(finding, "code", Path), "code", Path);
            }
        }

        /// <summary>Reads and validates one fixture file.</summary>
        /// <param name="path">The fixture path.</param>
        /// <returns>The fixture.</returns>
        /// <exception cref="InvalidDataException">A key is missing, unknown or the wrong type.</exception>
        internal static ParityFixture Load(string path)
        {
            using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path)))
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new InvalidDataException("The fixture " + path + " must be a JSON object.");
                }

                JsonElement checkElement = Required(root, "check", path);
                string check = Text(checkElement, "check", path);

                if (string.Equals(check, "headers", StringComparison.Ordinal))
                {
                    Allowed(root, path, new string[] { "check", "kind", "headers", "expected" });
                    JsonElement expected = Required(root, "expected", path).Clone();
                    string headers = Text(Required(root, "headers", path), "headers", path);
                    MessageKind kind = KindOf(Text(Required(root, "kind", path), "kind", path), path);
                    return new ParityFixture(path, check, (string.Empty, string.Empty, new string[0], default(JsonElement)), (headers, kind), default(JsonElement), null, expected);
                }

                if (string.Equals(check, "sms", StringComparison.Ordinal))
                {
                    Allowed(root, path, new string[] { "check", "registration", "expected" });
                    JsonElement expected = Required(root, "expected", path).Clone();
                    JsonElement registration = Required(root, "registration", path).Clone();
                    if (registration.ValueKind != JsonValueKind.Object)
                    {
                        throw new InvalidDataException("The fixture " + path + " registration must be an object.");
                    }
                    return new ParityFixture(path, check, (string.Empty, string.Empty, new string[0], default(JsonElement)), (string.Empty, MessageKind.None), registration, null, expected);
                }

                if (string.Equals(check, "spf", StringComparison.Ordinal))
                {
                    Allowed(root, path, new string[] { "check", "domain", "profile", "records", "expected" });
                    return DnsFixture(root, path, check, false, false);
                }
                if (string.Equals(check, "dkim", StringComparison.Ordinal))
                {
                    Allowed(root, path, new string[] { "check", "domain", "selectors", "profile", "records", "expected" });
                    return DnsFixture(root, path, check, false, true);
                }
                if (string.Equals(check, "dmarc", StringComparison.Ordinal))
                {
                    Allowed(root, path, new string[] { "check", "domain", "organizationalDomain", "profile", "records", "expected" });
                    return DnsFixture(root, path, check, true, false);
                }

                throw new InvalidDataException("The fixture " + path + " names no known check: " + check + ".");
            }
        }

        /// <summary>Runs the fixture's check and returns the report JSON.</summary>
        /// <param name="resolver">The resolver the check reads.</param>
        /// <returns>The report JSON the checker prints.</returns>
        internal async Task<string> ReportJsonAsync(FakeDnsResolver resolver)
        {
            DeliverabilityReport report = new DeliverabilityReport();

            if (string.Equals(Check, "spf", StringComparison.Ordinal))
            {
                SpfResult result = await SpfChecker.CheckAsync(Domain, resolver);
                report.AddRange(result.Findings);
            }
            else if (string.Equals(Check, "dkim", StringComparison.Ordinal))
            {
                DkimCheckOptions options = new DkimCheckOptions();
                DkimResult result = await DkimChecker.CheckAsync(Domain, Selectors, options, resolver);
                report.AddRange(result.Findings);
            }
            else if (string.Equals(Check, "dmarc", StringComparison.Ordinal))
            {
                DmarcResult result = await DmarcChecker.CheckAsync(Domain, OrganizationalDomain, resolver);
                report.AddRange(result.Findings);
            }
            else if (string.Equals(Check, "headers", StringComparison.Ordinal))
            {
                UnsubscribeResult result = UnsubscribeHeaderChecker.Check(Headers, Kind);
                report.AddRange(result.Findings);
            }
            else if (string.Equals(Check, "sms", StringComparison.Ordinal))
            {
                CampaignRegistration registration = CampaignRegistrationJson.Load(Registration.GetRawText());
                TenDlcPreflight preflight = TenDlcPreflight.LoadDefault();
                TenDlcResult result = preflight.Check(registration);
                report.AddRange(result.Findings);
            }
            else
            {
                throw new InvalidDataException("The fixture " + Path + " names no known check: " + Check + ".");
            }

            return report.ToJson();
        }

        private static void Allowed(JsonElement root, string path, string[] allowed)
        {
            foreach (JsonProperty property in root.EnumerateObject())
            {
                bool known = false;
                for (int i = 0; i < allowed.Length; i++)
                {
                    if (string.Equals(property.Name, allowed[i], StringComparison.Ordinal))
                    {
                        known = true;
                        break;
                    }
                }
                if (!known)
                {
                    throw new InvalidDataException(
                        "The fixture " + path + " has an unknown key: " + property.Name + ".");
                }
            }
        }

        private static ParityFixture DnsFixture(JsonElement root, string path, string check, bool needsOrganization, bool needsSelectors)
        {
            JsonElement expected = Required(root, "expected", path).Clone();
            JsonElement records = Required(root, "records", path).Clone();
            if (records.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("The fixture " + path + " records must be an object.");
            }
            string domain = Text(Required(root, "domain", path), "domain", path);
            ParityProfile profile = ParityProfile.Parse(Required(root, "profile", path));

            string organization = string.Empty;
            if (needsOrganization)
            {
                organization = Text(Required(root, "organizationalDomain", path), "organizationalDomain", path);
            }

            List<string> selectors = new List<string>();
            if (needsSelectors)
            {
                JsonElement list = Required(root, "selectors", path);
                foreach (JsonElement item in list.EnumerateArray())
                {
                    selectors.Add(Text(item, "selectors", path));
                }
            }
            IReadOnlyList<string> selectorList = selectors.AsReadOnly();
            return new ParityFixture(path, check, (domain, organization, selectorList, records), (string.Empty, MessageKind.None), default(JsonElement), profile, expected);
        }

        private static MessageKind KindOf(string kind, string path)
        {
            if (string.Equals(kind, "marketing", StringComparison.Ordinal))
            {
                return MessageKind.Marketing;
            }
            if (string.Equals(kind, "transactional", StringComparison.Ordinal))
            {
                return MessageKind.Transactional;
            }
            throw new InvalidDataException("The fixture " + path + " kind is marketing or transactional: " + kind + ".");
        }

        private static JsonElement Required(JsonElement element, string name, string path)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value))
            {
                throw new InvalidDataException("The fixture " + path + " needs the key " + name + ".");
            }
            return value;
        }

        private static string Text(JsonElement element, string name, string path)
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException("The fixture " + path + " key " + name + " must be a string.");
            }
            string? value = element.GetString();
            if (value == null)
            {
                throw new InvalidDataException("The fixture " + path + " key " + name + " must not be null.");
            }
            return value;
        }
    }
}
