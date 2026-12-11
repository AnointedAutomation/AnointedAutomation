// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Checks
{
    /// <summary>
    /// Checks DKIM selector records against RFC 6376: each selector has a record at
    /// <c>&lt;selector&gt;._domainkey.&lt;domain&gt;</c>, the record names a key that is not revoked or only for
    /// testing, and an RSA key is long enough for the bulk senders.
    /// </summary>
    public static class DkimCheck
    {
        /// <summary>Checks every selector of one domain.</summary>
        /// <param name="domain">The signing domain, for example <c>example.com</c>.</param>
        /// <param name="selectors">The selectors to read, for example <c>selector1</c>.</param>
        /// <param name="resolver">The resolver every TXT lookup goes through.</param>
        /// <param name="ct">Cancels the checks.</param>
        /// <returns>The findings. A valid record reports <c>dkim.valid</c> with the info severity.</returns>
        /// <exception cref="ArgumentException">The domain or a selector is null or empty.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="resolver"/> or <paramref name="selectors"/> is null.</exception>
        public static async Task<DeliverabilityReport> CheckAsync(
            string domain,
            IReadOnlyList<string> selectors,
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
            if (selectors.Count == 0)
            {
                throw new ArgumentException("At least one selector is required.", nameof(selectors));
            }
            if (resolver == null)
            {
                throw new ArgumentNullException(nameof(resolver));
            }

            string name = SpfCheck.NormalizeName(domain);
            DeliverabilityReport report = new DeliverabilityReport();

            for (int i = 0; i < selectors.Count; i++)
            {
                string selector = selectors[i];
                if (string.IsNullOrWhiteSpace(selector))
                {
                    throw new ArgumentException("A selector is required.", nameof(selectors));
                }

                await CheckSelectorAsync(name, selector.Trim().ToLowerInvariant(), resolver, report, ct);
            }

            return report;
        }

        /// <summary>Checks one selector and adds its findings.</summary>
        /// <param name="domain">The normalized signing domain.</param>
        /// <param name="selector">The normalized selector.</param>
        /// <param name="resolver">The resolver.</param>
        /// <param name="report">The report to add to.</param>
        /// <param name="ct">Cancels the checks.</param>
        private static async Task CheckSelectorAsync(
            string domain,
            string selector,
            IDnsResolver resolver,
            DeliverabilityReport report,
            CancellationToken ct)
        {
            string queryName = selector + "._domainkey." + domain;
            DnsResult answer = await resolver.QueryTxtAsync(queryName, ct);

            List<string> records = new List<string>();
            for (int i = 0; i < answer.Records.Count; i++)
            {
                records.Add(answer.Records[i].Trim());
            }

            if (records.Count == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "dkim.record.missing",
                    DeliverabilitySeverity.Error,
                    "The DKIM selector record does not exist.",
                    queryName,
                    Docs.Dkim));
                return;
            }

            string record = SelectKeyRecord(records);
            if (record.StartsWith("v=", StringComparison.OrdinalIgnoreCase)
                && !record.StartsWith("v=DKIM1", StringComparison.OrdinalIgnoreCase))
            {
                report.Add(new DeliverabilityFinding(
                    "dkim.version.invalid",
                    DeliverabilitySeverity.Error,
                    "The DKIM key record must start with v=DKIM1.",
                    record,
                    Docs.Dkim));
                return;
            }

            Dictionary<string, string> tags = DmarcCheck.ParseTags(record);
            string? key;
            if (!tags.TryGetValue("p", out key) || key == null)
            {
                report.Add(new DeliverabilityFinding(
                    "dkim.key.missing",
                    DeliverabilitySeverity.Error,
                    "The DKIM key record has no p tag.",
                    record,
                    Docs.Dkim));
                return;
            }
            if (key.Length == 0)
            {
                // RFC 6376 section 3.6.1: an empty p means the key has been revoked.
                report.Add(new DeliverabilityFinding(
                    "dkim.key.revoked",
                    DeliverabilitySeverity.Error,
                    "The DKIM key is revoked because p is empty.",
                    record,
                    Docs.Dkim));
                return;
            }

            string? keyType;
            bool isRsa = !tags.TryGetValue("k", out keyType)
                || keyType == null
                || string.Equals(keyType, "rsa", StringComparison.OrdinalIgnoreCase);
            if (!isRsa)
            {
                report.Add(new DeliverabilityFinding(
                    "dkim.key.type",
                    DeliverabilitySeverity.Warning,
                    "The DKIM key type is not rsa, so this check cannot measure it.",
                    "k=" + keyType,
                    Docs.Dkim));
            }

            string? flags;
            if (tags.TryGetValue("t", out flags) && flags != null
                && flags.IndexOf("y", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                report.Add(new DeliverabilityFinding(
                    "dkim.key.testing",
                    DeliverabilitySeverity.Warning,
                    "The DKIM key is marked for testing with t=y.",
                    record,
                    Docs.Dkim));
            }

            if (isRsa)
            {
                int bits = RsaKeyBits(key);
                if (bits == 0)
                {
                    report.Add(new DeliverabilityFinding(
                        "dkim.key.malformed",
                        DeliverabilitySeverity.Error,
                        "The DKIM public key is not a valid RSA key.",
                        record,
                        Docs.Dkim));
                    return;
                }
                if (bits < 1024)
                {
                    report.Add(new DeliverabilityFinding(
                        "dkim.key.too-short",
                        DeliverabilitySeverity.Error,
                        "The DKIM RSA key is shorter than 1024 bits.",
                        bits.ToString(CultureInfo.InvariantCulture) + " bits",
                        Docs.Yahoo));
                }
                else if (bits < 2048)
                {
                    report.Add(new DeliverabilityFinding(
                        "dkim.key.short",
                        DeliverabilitySeverity.Warning,
                        "The DKIM RSA key is shorter than 2048 bits.",
                        bits.ToString(CultureInfo.InvariantCulture) + " bits",
                        Docs.Dkim));
                }
            }

            if (report.ErrorCount == 0)
            {
                report.Add(new DeliverabilityFinding(
                    "dkim.valid",
                    DeliverabilitySeverity.Info,
                    "The DKIM selector record is valid.",
                    record,
                    Docs.Dkim));
            }
        }

        /// <summary>
        /// Picks the key record from the answer: the first record that starts with <c>v=DKIM1</c>, otherwise the first
        /// record that carries a <c>p</c> tag. RFC 6376 section 3.6.1 makes <c>v</c> optional for a key record.
        /// </summary>
        /// <param name="records">The TXT records at the selector name.</param>
        /// <returns>The record to read.</returns>
        private static string SelectKeyRecord(List<string> records)
        {
            for (int i = 0; i < records.Count; i++)
            {
                if (records[i].StartsWith("v=DKIM1", StringComparison.OrdinalIgnoreCase))
                {
                    return records[i];
                }
            }
            for (int i = 0; i < records.Count; i++)
            {
                if (records[i].IndexOf("p=", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return records[i];
                }
            }
            return records[0];
        }

        /// <summary>
        /// Decodes the SubjectPublicKeyInfo in <c>p=</c> and returns the RSA modulus length in bits. A minimal DER
        /// reader keeps the package free of a crypto or ASN.1 dependency.
        /// </summary>
        /// <param name="base64">The base64 key text.</param>
        /// <returns>The modulus length in bits, or 0 when the value is not a valid RSA public key.</returns>
        internal static int RsaKeyBits(string base64)
        {
            string compact = base64.Replace(" ", string.Empty).Replace("\t", string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty);
            byte[] der = new byte[compact.Length];
            if (!Convert.TryFromBase64String(compact, der, out int written) || written <= 0)
            {
                return 0;
            }
            if (written != der.Length)
            {
                Array.Resize(ref der, written);
            }

            int offset = 0;
            if (!ReadTag(der, ref offset, 0x30, out int outerLength) || outerLength <= 0)
            {
                return 0;
            }
            int outerEnd = offset + outerLength;
            if (outerEnd > der.Length)
            {
                return 0;
            }

            if (!ReadTag(der, ref offset, 0x30, out int algorithmLength))
            {
                return 0;
            }
            offset += algorithmLength;
            if (offset >= outerEnd)
            {
                return 0;
            }

            // RFC 5280 SubjectPublicKeyInfo: a BIT STRING whose value is the RSAPublicKey DER sequence.
            if (!ReadTag(der, ref offset, 0x03, out int bitStringLength) || bitStringLength < 2)
            {
                return 0;
            }
            offset++;
            if (!ReadTag(der, ref offset, 0x30, out int keyLength) || keyLength <= 0)
            {
                return 0;
            }
            if (!ReadTag(der, ref offset, 0x02, out int modulusLength) || modulusLength <= 0)
            {
                return 0;
            }
            if (offset + modulusLength > der.Length)
            {
                return 0;
            }

            int start = offset;
            int length = modulusLength;
            while (length > 1 && der[start] == 0)
            {
                start++;
                length--;
            }

            int bits = length * 8;
            int leading = der[start];
            int shift = 0;
            while (shift < 8 && (leading & (0x80 >> shift)) == 0)
            {
                shift++;
            }
            return bits - shift;
        }

        /// <summary>Reads one DER tag and its length, moving the offset to the value.</summary>
        /// <param name="der">The DER bytes.</param>
        /// <param name="offset">The read position, advanced past the length.</param>
        /// <param name="tag">The expected tag.</param>
        /// <param name="length">The value length.</param>
        /// <returns>True when the tag matches and the length fits.</returns>
        private static bool ReadTag(byte[] der, ref int offset, byte tag, out int length)
        {
            length = 0;
            if (offset >= der.Length || der[offset] != tag)
            {
                return false;
            }
            offset++;

            if (offset >= der.Length)
            {
                return false;
            }
            int first = der[offset];
            offset++;
            if (first < 0x80)
            {
                length = first;
                return offset + length <= der.Length || length == 0;
            }

            int count = first & 0x7F;
            if (count == 0 || count > 4 || offset + count > der.Length)
            {
                return false;
            }
            int value = 0;
            for (int i = 0; i < count; i++)
            {
                value = (value << 8) | der[offset];
                offset++;
            }
            length = value;
            return true;
        }
    }
}
