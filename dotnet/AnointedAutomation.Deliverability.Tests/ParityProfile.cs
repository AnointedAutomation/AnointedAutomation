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
    /// The sending profile a domain fixture declares: the facts the bulk-sender readiness score (#842) will read. The
    /// checks in this issue do not read it yet, but the loader validates it, so every domain scenario states the profile
    /// the same way and the JS port can rely on it.
    /// </summary>
    internal sealed class ParityProfile
    {
        private ParityProfile(bool bulk, bool marketing, decimal? spamRatePercent, IReadOnlyList<string> senderIps)
        {
            Bulk = bulk;
            Marketing = marketing;
            SpamRatePercent = spamRatePercent;
            SenderIps = senderIps;
        }

        /// <summary>True when the domain sends bulk mail.</summary>
        internal bool Bulk { get; }

        /// <summary>True when the domain sends marketing mail.</summary>
        internal bool Marketing { get; }

        /// <summary>The sender addresses the domain uses.</summary>
        internal IReadOnlyList<string> SenderIps { get; }

        /// <summary>The declared spam rate as a decimal percentage, or null when the fixture states none.</summary>
        internal decimal? SpamRatePercent { get; }

        /// <summary>Reads a fixture <c>profile</c> object.</summary>
        /// <param name="profile">The JSON object.</param>
        /// <returns>The profile.</returns>
        /// <exception cref="InvalidDataException">A key is missing, unknown or the wrong type.</exception>
        internal static ParityProfile Parse(JsonElement profile)
        {
            if (profile.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("A fixture profile must be a JSON object.");
            }

            bool bulk = false;
            bool marketing = false;
            decimal? spamRate = null;
            List<string> senderIps = new List<string>();
            bool hasSenderIps = false;
            int keys = 0;

            foreach (JsonProperty property in profile.EnumerateObject())
            {
                keys++;
                if (string.Equals(property.Name, "bulk", StringComparison.Ordinal))
                {
                    bulk = Bool(property);
                    continue;
                }
                if (string.Equals(property.Name, "marketing", StringComparison.Ordinal))
                {
                    marketing = Bool(property);
                    continue;
                }
                if (string.Equals(property.Name, "spamRatePercent", StringComparison.Ordinal))
                {
                    if (property.Value.ValueKind == JsonValueKind.Null)
                    {
                        continue;
                    }
                    spamRate = Decimal(property);
                    continue;
                }
                if (string.Equals(property.Name, "senderIps", StringComparison.Ordinal))
                {
                    hasSenderIps = true;
                    AddSenderIps(property, senderIps);
                    continue;
                }
                throw new InvalidDataException("The fixture profile has an unknown key: " + property.Name + ".");
            }

            if (keys != 4 || !hasSenderIps)
            {
                throw new InvalidDataException(
                    "A fixture profile needs bulk, marketing, spamRatePercent and senderIps.");
            }

            return new ParityProfile(bulk, marketing, spamRate, senderIps);
        }

        private static void AddSenderIps(JsonProperty property, List<string> senderIps)
        {
            foreach (JsonElement item in property.Value.EnumerateArray())
            {
                string? address = item.GetString();
                if (address == null)
                {
                    throw new InvalidDataException("A profile senderIps entry must be a string.");
                }
                senderIps.Add(address);
            }
        }

        private static bool Bool(JsonProperty property)
        {
            if (property.Value.ValueKind == JsonValueKind.True)
            {
                return true;
            }
            if (property.Value.ValueKind == JsonValueKind.False)
            {
                return false;
            }
            throw new InvalidDataException("The profile key " + property.Name + " must be true or false.");
        }

        private static decimal Decimal(JsonProperty property)
        {
            if (property.Value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException(
                    "The profile key spamRatePercent must be a decimal string or null, with no float drift.");
            }
            string? text = property.Value.GetString();
            if (text == null)
            {
                throw new InvalidDataException("The profile key spamRatePercent must not be null.");
            }
            decimal value;
            if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
            {
                throw new InvalidDataException("The profile key spamRatePercent is not a decimal: " + text + ".");
            }
            return value;
        }
    }
}
