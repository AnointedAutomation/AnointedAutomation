// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;
using AnointedAutomation.DonationReceipts.Serialization;
using AnointedAutomation.DonationReceipts.Statements;
using AnointedAutomation.DonationReceipts.Templates;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Turns one fixture input into the exact files a case stores, so the .NET and npm test suites compare the same
    /// bytes. A receipt case produces <c>receipt.json</c>, <c>receipt.html</c> and <c>receipt.txt</c>; a statement case
    /// produces <c>statements.json</c> and <c>statement-{householdId}.html</c> and <c>.txt</c>; a household case
    /// produces <c>households.json</c>, because the merge rules are the only thing it proves.
    /// </summary>
    internal static class FixtureRunner
    {
        /// <summary>The one template the fixtures render, so the HTML is the stock layout.</summary>
        private static readonly HtmlReceiptTemplate Template = new HtmlReceiptTemplate(TemplateSections.Default, "en");

        /// <summary>Builds every expected file of one case.</summary>
        /// <param name="input">The case input. Not null.</param>
        /// <returns>The file name and text, ordered ordinally by file name.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="input"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The case names a kind this runner does not know.</exception>
        internal static IReadOnlyDictionary<string, string> Outputs(JsonObject input)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            string kind = Text(input, "kind");
            SortedDictionary<string, string> outputs = new SortedDictionary<string, string>(StringComparer.Ordinal);
            switch (kind)
            {
                case "receipt":
                    AddReceipt(outputs, input);
                    return outputs;
                case "statement":
                    AddStatements(outputs, input);
                    return outputs;
                case "household":
                    AddHouseholds(outputs, input);
                    return outputs;
                default:
                    throw new InvalidOperationException("Unknown fixture kind: " + kind + ".");
            }
        }

        /// <summary>Builds the one receipt a receipt case names.</summary>
        private static void AddReceipt(SortedDictionary<string, string> outputs, JsonObject input)
        {
            Organization organization = Organization(input);
            IReadOnlyList<Donor> donors = Donors(input);
            IReadOnlyList<Gift> gifts = Gifts(input);
            IReadOnlyDictionary<string, Receipt> receipts = BuildReceipts(organization, donors, gifts, input);
            if (receipts.Count != 1)
            {
                throw new InvalidOperationException("A receipt case needs exactly one gift.");
            }

            Receipt receipt = new List<Receipt>(receipts.Values)[0];
            outputs.Add("receipt.json", receipt.ToJson());
            outputs.Add("receipt.html", Template.RenderHtml(receipt));
            outputs.Add("receipt.txt", Template.RenderText(receipt));
        }

        /// <summary>Builds one statement per donor that has a gift in the case year.</summary>
        private static void AddStatements(SortedDictionary<string, string> outputs, JsonObject input)
        {
            Organization organization = Organization(input);
            IReadOnlyList<Donor> donors = Donors(input);
            IReadOnlyList<Gift> gifts = Gifts(input);
            int year = (int)input["year"]!.GetValue<long>();
            HouseholdResolution resolution = ResolveHouseholds(donors, input);
            IReadOnlyDictionary<string, Receipt> receipts = BuildReceipts(organization, donors, gifts, input);

            List<string> statements = new List<string>();
            for (int i = 0; i < donors.Count; i++)
            {
                Donor donor = donors[i];
                List<Receipt> donorReceipts = new List<Receipt>();
                foreach (KeyValuePair<string, Receipt> entry in receipts)
                {
                    if (string.Equals(entry.Value.DonorId, donor.Id, StringComparison.Ordinal))
                    {
                        donorReceipts.Add(entry.Value);
                    }
                }

                if (donorReceipts.Count == 0)
                {
                    continue;
                }

                bool inYear = false;
                for (int r = 0; r < donorReceipts.Count; r++)
                {
                    if (donorReceipts[r].GiftDate.Year == year)
                    {
                        inYear = true;
                        break;
                    }
                }
                if (!inYear)
                {
                    continue;
                }

                YearEndStatement statement = YearEndStatementBuilder.Build(organization, donor, donorReceipts, year);
                statements.Add(statement.ToJson());
                string householdId = resolution.IdByDonorId[donor.Id];
                outputs.Add("statement-" + householdId + ".html", Template.RenderHtml(statement));
                outputs.Add("statement-" + householdId + ".txt", Template.RenderText(statement));
            }

            StringBuilder array = new StringBuilder();
            array.Append("[\n");
            for (int i = 0; i < statements.Count; i++)
            {
                if (i > 0)
                {
                    array.Append(",\n");
                }
                array.Append(statements[i]);
            }
            array.Append("\n]\n");
            outputs.Add("statements.json", array.ToString());
        }

        /// <summary>Resolves the households of a case and records them, with the findings, as JSON.</summary>
        private static void AddHouseholds(SortedDictionary<string, string> outputs, JsonObject input)
        {
            IReadOnlyList<Donor> donors = Donors(input);
            HouseholdResolution resolution = ResolveHouseholds(donors, input);

            JsonArray households = new JsonArray();
            for (int i = 0; i < resolution.Result.Households.Count; i++)
            {
                Household household = resolution.Result.Households[i];
                JsonArray members = new JsonArray();
                for (int m = 0; m < household.Members.Count; m++)
                {
                    HouseholdMember member = household.Members[m];
                    members.Add(new JsonObject
                    {
                        ["donorId"] = member.Donor.Id,
                        ["reason"] = Camel(member.Reason.ToString())
                    });
                }

                households.Add(new JsonObject
                {
                    ["id"] = household.Id,
                    ["primary"] = household.Primary.Id,
                    ["members"] = members
                });
            }

            JsonArray findings = new JsonArray();
            for (int i = 0; i < resolution.Result.Findings.Count; i++)
            {
                ReceiptFinding finding = resolution.Result.Findings[i];
                findings.Add(new JsonObject
                {
                    ["code"] = finding.Code,
                    ["severity"] = Camel(finding.Severity.ToString()),
                    ["message"] = finding.Message,
                    ["subjectId"] = finding.SubjectId
                });
            }

            JsonObject root = new JsonObject
            {
                ["households"] = households,
                ["findings"] = findings
            };
            outputs.Add("households.json", root.ToJsonString(ReceiptJson.Options) + "\n");
        }

        /// <summary>Builds one receipt per gift, numbered by gift id so input order never changes a number.</summary>
        private static IReadOnlyDictionary<string, Receipt> BuildReceipts(
            Organization organization,
            IReadOnlyList<Donor> donors,
            IReadOnlyList<Gift> gifts,
            JsonObject input)
        {
            JsonObject numbering = input["numbering"]!.AsObject();
            ReceiptOptions options = new ReceiptOptions(
                StatementTexts.Pub1771,
                new FixedClock(Date(Text(input, "clock"))),
                new InMemoryReceiptNumbering(Text(numbering, "prefix"), numbering["start"]!.GetValue<long>()),
                null);

            Dictionary<string, Donor> donorById = new Dictionary<string, Donor>(StringComparer.Ordinal);
            for (int i = 0; i < donors.Count; i++)
            {
                donorById.Add(donors[i].Id, donors[i]);
            }

            SortedDictionary<string, Receipt> receipts = new SortedDictionary<string, Receipt>(StringComparer.Ordinal);
            for (int i = 0; i < gifts.Count; i++)
            {
                Gift gift = gifts[i];
                Donor donor = donorById[gift.DonorId];
                receipts.Add(gift.Id, ReceiptBuilder.Build(organization, donor, gift, options));
            }

            return receipts;
        }

        /// <summary>Resolves households with the case options, defaulting every merge rule to off.</summary>
        private static HouseholdResolution ResolveHouseholds(IReadOnlyList<Donor> donors, JsonObject input)
        {
            JsonNode? optionsNode = input["householdOptions"];
            HouseholdOptions options;
            if (optionsNode == null)
            {
                options = new HouseholdOptions(false, false, false, new List<(string, string)>());
            }
            else
            {
                JsonObject householdOptions = optionsNode.AsObject();
                List<(string, string)> doNotMerge = new List<(string, string)>();
                JsonNode? pairsNode = householdOptions["doNotMerge"];
                if (pairsNode != null)
                {
                    JsonArray pairs = pairsNode.AsArray();
                    for (int i = 0; i < pairs.Count; i++)
                    {
                        JsonArray pair = pairs[i]!.AsArray();
                        doNotMerge.Add((pair[0]!.GetValue<string>(), pair[1]!.GetValue<string>()));
                    }
                }

                options = new HouseholdOptions(
                    Flag(householdOptions, "groupByAddress"),
                    Flag(householdOptions, "mergeBySharedEmail"),
                    Flag(householdOptions, "stripPlusTag"),
                    doNotMerge);
            }

            HouseholdResult result = HouseholdResolver.Resolve(donors, options);
            Dictionary<string, string> idByDonorId = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < result.Households.Count; i++)
            {
                Household household = result.Households[i];
                for (int m = 0; m < household.Members.Count; m++)
                {
                    idByDonorId.Add(household.Members[m].Donor.Id, household.Id);
                }
            }

            return new HouseholdResolution(result, idByDonorId);
        }

        /// <summary>Parses the organization of a case.</summary>
        private static Organization Organization(JsonObject input)
        {
            JsonObject node = input["organization"]!.AsObject();
            return new Organization(
                Text(node, "legalName"),
                Text(node, "ein"),
                Address(input["address"]!.AsObject()),
                Flag(node, "isReligiousOrg"),
                OptionalText(node, "signerName"),
                OptionalText(node, "signerTitle"));
        }

        /// <summary>Parses the donors of a case, giving each the case's shared address.</summary>
        private static IReadOnlyList<Donor> Donors(JsonObject input)
        {
            PostalAddress address = Address(input["address"]!.AsObject());
            JsonArray nodes = input["donors"]!.AsArray();
            List<Donor> donors = new List<Donor>(nodes.Count);
            for (int i = 0; i < nodes.Count; i++)
            {
                JsonObject node = nodes[i]!.AsObject();
                List<string> emails = new List<string>();
                JsonNode? emailsNode = node["emails"];
                if (emailsNode != null)
                {
                    JsonArray emailArray = emailsNode.AsArray();
                    for (int e = 0; e < emailArray.Count; e++)
                    {
                        emails.Add(emailArray[e]!.GetValue<string>());
                    }
                }

                donors.Add(new Donor(
                    Text(node, "id"),
                    Text(node, "displayName"),
                    Text(node, "familyName"),
                    address,
                    emails,
                    OptionalText(node, "householdId")));
            }

            donors.Sort(CompareDonors);
            return donors;
        }

        /// <summary>Parses the gifts of a case, ordered by id so input order never changes a receipt number.</summary>
        private static IReadOnlyList<Gift> Gifts(JsonObject input)
        {
            JsonArray nodes = input["gifts"]!.AsArray();
            List<Gift> gifts = new List<Gift>(nodes.Count);
            for (int i = 0; i < nodes.Count; i++)
            {
                JsonObject node = nodes[i]!.AsObject();
                List<GiftBenefit> benefits = new List<GiftBenefit>();
                JsonNode? benefitsNode = node["benefits"];
                if (benefitsNode != null)
                {
                    JsonArray benefitArray = benefitsNode.AsArray();
                    for (int b = 0; b < benefitArray.Count; b++)
                    {
                        JsonObject benefit = benefitArray[b]!.AsObject();
                        benefits.Add(new GiftBenefit(
                            Text(benefit, "description"),
                            OptionalNumber(benefit, "fairMarketValueMinor"),
                            Flag(benefit, "isInsubstantial"),
                            Flag(benefit, "isIntangibleReligious")));
                    }
                }

                gifts.Add(new Gift(
                    Text(node, "id"),
                    Text(node, "donorId"),
                    Date(Text(node, "date")),
                    Kind(Text(node, "kind")),
                    OptionalNumber(node, "amountMinor"),
                    Text(node, "currency"),
                    OptionalText(node, "description"),
                    Category(OptionalText(node, "nonCashCategory")),
                    OptionalText(node, "fundOrNote"),
                    benefits));
            }

            gifts.Sort(CompareGifts);
            return gifts;
        }

        /// <summary>Builds a postal address from a JSON object.</summary>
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

        /// <summary>Reads a required string member.</summary>
        private static string Text(JsonObject node, string name)
        {
            return node[name]!.GetValue<string>();
        }

        /// <summary>Reads an optional string member; a missing or null member is null.</summary>
        private static string? OptionalText(JsonObject node, string name)
        {
            JsonNode? value = node[name];
            if (value == null)
            {
                return null;
            }

            return value.GetValue<string>();
        }

        /// <summary>Reads an optional number member; a missing or null member is null.</summary>
        private static long? OptionalNumber(JsonObject node, string name)
        {
            JsonNode? value = node[name];
            if (value == null)
            {
                return null;
            }

            return value.GetValue<long>();
        }

        /// <summary>Reads a required boolean member.</summary>
        private static bool Flag(JsonObject node, string name)
        {
            return node[name]!.GetValue<bool>();
        }

        /// <summary>Reads a calendar date as <c>yyyy-MM-dd</c>.</summary>
        private static DateOnly Date(string value)
        {
            return DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>Maps a fixture gift kind to the enum.</summary>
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
                    throw new InvalidOperationException("Unknown gift kind in the fixtures: " + value + ".");
            }
        }

        /// <summary>Maps a fixture non-cash category to the enum; a cash gift has none.</summary>
        private static NonCashCategory Category(string? value)
        {
            if (value == null)
            {
                return NonCashCategory.None;
            }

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
                    throw new InvalidOperationException("Unknown non-cash category in the fixtures: " + value + ".");
            }
        }

        /// <summary>Writes an enum member name as the camelCase wire form the JSON uses.</summary>
        private static string Camel(string value)
        {
            if (value.Length == 0)
            {
                return value;
            }

            return value.Substring(0, 1).ToLowerInvariant() + value.Substring(1);
        }

        /// <summary>Orders donors by id ordinally.</summary>
        private static int CompareDonors(Donor left, Donor right)
        {
            return string.CompareOrdinal(left.Id, right.Id);
        }

        /// <summary>Orders gifts by id ordinally.</summary>
        private static int CompareGifts(Gift left, Gift right)
        {
            return string.CompareOrdinal(left.Id, right.Id);
        }

        /// <summary>The households of a case and the household id of each donor.</summary>
        private sealed class HouseholdResolution
        {
            internal HouseholdResolution(HouseholdResult result, Dictionary<string, string> idByDonorId)
            {
                Result = result;
                IdByDonorId = idByDonorId;
            }

            internal HouseholdResult Result { get; }

            internal Dictionary<string, string> IdByDonorId { get; }
        }
    }
}
