// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Reads the shared receipt vectors and builds the receipt each case names. The npm package reads the same file, so
    /// one fixture proves both stacks produce the same receipt data and the same JSON bytes.
    /// </summary>
    internal static class VectorFixture
    {
        /// <summary>The number of cases the file must carry, so a deleted case cannot pass silently.</summary>
        internal const int CaseCount = 7;

        /// <summary>Finds the vector file from the test output folder.</summary>
        /// <returns>The path of <c>Vectors/receipt-vectors.json</c>.</returns>
        /// <exception cref="InvalidOperationException">The file is not where the checkout keeps it.</exception>
        internal static string Path()
        {
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (File.Exists(System.IO.Path.Combine(current.FullName, "dotnet", "AnointedAutomation.sln")))
                {
                    string candidate = System.IO.Path.Combine(
                        current.FullName,
                        "dotnet",
                        "AnointedAutomation.DonationReceipts.Tests",
                        "Vectors",
                        "receipt-vectors.json");
                    if (!File.Exists(candidate))
                    {
                        throw new InvalidOperationException("The receipt vectors are missing: " + candidate);
                    }

                    return candidate;
                }

                current = current.Parent;
            }

            throw new InvalidOperationException("Could not find dotnet/AnointedAutomation.sln above " + AppContext.BaseDirectory + ".");
        }

        /// <summary>Loads the whole vector file.</summary>
        /// <returns>The parsed file.</returns>
        internal static JsonObject Load()
        {
            JsonNode? node = JsonNode.Parse(File.ReadAllText(Path()));
            if (node == null)
            {
                throw new InvalidOperationException("The receipt vectors hold no JSON.");
            }

            return node.AsObject();
        }

        /// <summary>Builds the receipt one case names, with its fixed clock date and receipt number.</summary>
        /// <param name="root">The vector file.</param>
        /// <param name="vectorCase">One case.</param>
        /// <returns>The receipt the case must produce.</returns>
        internal static Receipt Build(JsonObject root, JsonObject vectorCase)
        {
            JsonObject address = root["address"]!.AsObject();
            JsonObject organization = vectorCase["organization"]!.AsObject();
            JsonObject donor = vectorCase["donor"]!.AsObject();
            JsonObject gift = vectorCase["gift"]!.AsObject();

            Organization organizationModel = new Organization(
                Text(organization, "legalName"),
                Text(organization, "ein"),
                Address(address),
                organization["isReligiousOrg"]!.GetValue<bool>(),
                OptionalText(organization, "signerName"),
                OptionalText(organization, "signerTitle"));
            Donor donorModel = new Donor(
                Text(donor, "id"),
                Text(donor, "displayName"),
                Text(donor, "familyName"),
                Address(address),
                Texts(donor["emails"]!.AsArray()),
                OptionalText(donor, "householdId"));

            List<GiftBenefit> benefits = new List<GiftBenefit>();
            JsonArray benefitArray = gift["benefits"]!.AsArray();
            for (int i = 0; i < benefitArray.Count; i++)
            {
                JsonObject benefit = benefitArray[i]!.AsObject();
                benefits.Add(new GiftBenefit(
                    Text(benefit, "description"),
                    OptionalNumber(benefit, "fairMarketValueMinor"),
                    benefit["isInsubstantial"]!.GetValue<bool>(),
                    benefit["isIntangibleReligious"]!.GetValue<bool>()));
            }

            Gift giftModel = new Gift(
                Text(gift, "id"),
                donorModel.Id,
                DateOnly.Parse(Text(gift, "date"), System.Globalization.CultureInfo.InvariantCulture),
                Kind(Text(gift, "kind")),
                OptionalNumber(gift, "amountMinor"),
                Text(gift, "currency"),
                OptionalText(gift, "description"),
                Category(Text(gift, "nonCashCategory")),
                OptionalText(gift, "fundOrNote"),
                benefits);

            // A vector states the deadline, or a JSON null for "the timing rule is off"; neither is invented here.
            string? deadline = OptionalText(vectorCase, "donorFilingDeadline");
            DateOnly? donorFilingDeadline = null;
            if (deadline != null)
            {
                donorFilingDeadline = DateOnly.Parse(deadline, System.Globalization.CultureInfo.InvariantCulture);
            }
            ReceiptOptions options = new ReceiptOptions(
                StatementTexts.Pub1771,
                new FixedClock(DateOnly.Parse(Text(vectorCase, "issuedOn"), System.Globalization.CultureInfo.InvariantCulture)),
                new OneNumber(Text(vectorCase, "receiptNumber")),
                donorFilingDeadline);
            return ReceiptBuilder.Build(organizationModel, donorModel, giftModel, options);
        }

        /// <summary>Reads a required string member.</summary>
        private static string Text(JsonObject node, string name)
        {
            return node[name]!.GetValue<string>();
        }

        /// <summary>Reads an optional string member; a JSON null is a null string.</summary>
        private static string? OptionalText(JsonObject node, string name)
        {
            JsonNode? value = node[name];
            if (value == null)
            {
                return null;
            }

            return value.GetValue<string>();
        }

        /// <summary>Reads an optional number member; a JSON null is a null number.</summary>
        private static long? OptionalNumber(JsonObject node, string name)
        {
            JsonNode? value = node[name];
            if (value == null)
            {
                return null;
            }

            return value.GetValue<long>();
        }

        /// <summary>Reads a string array.</summary>
        private static List<string> Texts(JsonArray array)
        {
            List<string> values = new List<string>(array.Count);
            for (int i = 0; i < array.Count; i++)
            {
                values.Add(array[i]!.GetValue<string>());
            }

            return values;
        }

        /// <summary>Builds the shared postal address.</summary>
        private static PostalAddress Address(JsonObject node)
        {
            return new PostalAddress(
                Text(node, "line1"),
                OptionalText(node, "line2"),
                Text(node, "city"),
                Text(node, "region"),
                Text(node, "postalCode"),
                Text(node, "countryCode"));
        }

        /// <summary>Maps a vector gift kind to the enum.</summary>
        private static GiftKind Kind(string value)
        {
            switch (value)
            {
                case "cash":
                    return GiftKind.Cash;
                case "check":
                    return GiftKind.Check;
                case "card":
                    return GiftKind.Card;
                case "ach":
                    return GiftKind.Ach;
                case "noncash":
                    return GiftKind.NonCash;
                default:
                    throw new InvalidOperationException("Unknown gift kind in the vectors: " + value + ".");
            }
        }

        /// <summary>Maps a vector non-cash category to the enum.</summary>
        private static NonCashCategory Category(string value)
        {
            switch (value)
            {
                case "none":
                    return NonCashCategory.None;
                case "vehicle":
                    return NonCashCategory.Vehicle;
                case "securities":
                    return NonCashCategory.Securities;
                case "property":
                    return NonCashCategory.Property;
                case "other":
                    return NonCashCategory.Other;
                default:
                    throw new InvalidOperationException("Unknown non-cash category in the vectors: " + value + ".");
            }
        }

        /// <summary>A numbering that always answers the number the vector names.</summary>
        private sealed class OneNumber : IReceiptNumbering
        {
            private readonly string _number;

            internal OneNumber(string number)
            {
                _number = number;
            }

            public string Next()
            {
                return _number;
            }
        }
    }
}
