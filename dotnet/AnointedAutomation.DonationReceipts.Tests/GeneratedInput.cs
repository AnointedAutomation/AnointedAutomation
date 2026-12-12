// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// The one fixture input the test writes itself: a donor with 2,000 gifts, so a whole giving year is proved without
    /// committing a 2,000-entry file. Only the expected <c>statements.json</c> is stored, and this loop is fixed, so the
    /// same input is rebuilt on every run and on every machine.
    /// </summary>
    internal static class GeneratedInput
    {
        /// <summary>The number of gifts in the generated case.</summary>
        internal const int GiftCount = 2000;

        /// <summary>Builds the generated case input.</summary>
        /// <returns>The input, in the same shape a stored <c>input.json</c> uses.</returns>
        internal static JsonObject TwoThousandGifts()
        {
            JsonArray gifts = new JsonArray();
            for (int i = 1; i <= GiftCount; i++)
            {
                gifts.Add(new JsonObject
                {
                    ["id"] = "g" + i.ToString("0000", CultureInfo.InvariantCulture),
                    ["donorId"] = "donor-1",
                    ["date"] = "2026-03-01",
                    ["kind"] = "cash",
                    ["amountMinor"] = 1000L + i,
                    ["currency"] = "USD",
                    ["description"] = null,
                    ["nonCashCategory"] = "none",
                    ["fundOrNote"] = null,
                    ["benefits"] = new JsonArray()
                });
            }

            return new JsonObject
            {
                ["kind"] = "statement",
                ["clock"] = "2027-01-15",
                ["numbering"] = new JsonObject { ["prefix"] = "R-", ["start"] = 1L },
                ["year"] = 2026L,
                ["householdOptions"] = new JsonObject
                {
                    ["groupByAddress"] = false,
                    ["mergeBySharedEmail"] = false,
                    ["stripPlusTag"] = false,
                    ["doNotMerge"] = new JsonArray()
                },
                ["organization"] = new JsonObject
                {
                    ["legalName"] = "Example Community Fellowship",
                    ["ein"] = "00-0000000",
                    ["isReligiousOrg"] = false,
                    ["signerName"] = "Pat Example",
                    ["signerTitle"] = "Treasurer"
                },
                ["address"] = new JsonObject
                {
                    ["line1"] = "1 Example Way",
                    ["line2"] = null,
                    ["city"] = "Exampleville",
                    ["region"] = "EX",
                    ["postalCode"] = "00000",
                    ["countryCode"] = "US"
                },
                ["donors"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["id"] = "donor-1",
                        ["displayName"] = "Pat Example",
                        ["familyName"] = "Example",
                        ["emails"] = new JsonArray(),
                        ["householdId"] = null
                    }
                },
                ["gifts"] = gifts
            };
        }
    }
}
