// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Reads the shared fixture cases from the <c>Fixtures</c> folder copied next to the tests. One folder is one case:
    /// <c>input.json</c> holds the models a stack must build, and the other files hold the exact output that stack must
    /// produce. Expected files are compared as they are, so no expected byte changes without a reviewed edit.
    /// </summary>
    internal static class FixtureLoader
    {

        /// <summary>
        /// The one case whose input is not stored: a 2,000 entry input file would be noise, so a fixed loop in test
        /// code builds the gifts and only the expected <c>statements.json</c> is a fixture file.
        /// </summary>
        internal const string GeneratedCaseName = "statement-2000-gifts";

        /// <summary>The input file name of every stored case.</summary>
        internal const string InputFile = "input.json";

        /// <summary>The expected receipt HTML file name of a <c>receipt</c> case (#830).</summary>
        internal const string ReceiptHtmlOutput = "receipt.html";
        /// <summary>The expected receipt JSON file name of a <c>receipt</c> case.</summary>
        internal const string ReceiptJsonOutput = "receipt.json";

        /// <summary>The expected receipt plain text file name of a <c>receipt</c> case (#830).</summary>
        internal const string ReceiptTextOutput = "receipt.txt";

        /// <summary>The expected statement list file name of a <c>statement</c> case (#831).</summary>
        internal const string StatementsJsonOutput = "statements.json";

        private static readonly string FixturesRoot = Path.Combine(AppContext.BaseDirectory, "Fixtures");

        /// <summary>
        /// Lists the files stored in one case folder of the source <c>Fixtures</c> folder, so the test matrix can hold a
        /// case to its exact file set: a file the loader does not know, or a missing one, is a failure, not a silent skip.
        /// </summary>
        /// <param name="caseName">The case folder name.</param>
        /// <returns>The file names inside the case folder, sorted ordinally.</returns>
        /// <exception cref="ArgumentException"><paramref name="caseName"/> is empty.</exception>
        /// <exception cref="DirectoryNotFoundException">The case folder does not exist.</exception>
        internal static IReadOnlyList<string> CaseFileNames(string caseName)
        {
            if (string.IsNullOrWhiteSpace(caseName))
            {
                throw new ArgumentException("A fixture case name is required.", nameof(caseName));
            }

            string folder = Path.Combine(SourceFixturesRoot(), caseName);
            if (!Directory.Exists(folder))
            {
                throw new DirectoryNotFoundException("Fixture case " + caseName + " is not in " + folder + ".");
            }

            string[] files = Directory.GetFiles(folder);
            List<string> names = new List<string>(files.Length);
            for (int i = 0; i < files.Length; i++)
            {
                names.Add(Path.GetFileName(files[i]));
            }

            names.Sort(StringComparer.Ordinal);
            return names;
        }

        /// <summary>
        /// Every case name, which is one folder name under the source <c>Fixtures</c> folder, sorted ordinally. The
        /// source folder is listed so a case whose folder holds one expected file is found even before a build copies
        /// it; the expected files themselves are read from the copy next to the tests.
        /// </summary>
        /// <returns>The case names in a stable order.</returns>
        /// <exception cref="DirectoryNotFoundException">The source fixtures folder is missing.</exception>
        internal static IReadOnlyList<string> CaseNames()
        {
            string sourceRoot = SourceFixturesRoot();
            string[] folders = Directory.GetDirectories(sourceRoot);
            List<string> names = new List<string>(folders.Length);
            for (int i = 0; i < folders.Length; i++)
            {
                names.Add(Path.GetRelativePath(sourceRoot, folders[i]));
            }

            names.Sort(StringComparer.Ordinal);
            return names;
        }

        /// <summary>Reads one expected output file exactly as it is stored.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <param name="fileName">The expected file name inside the case folder.</param>
        /// <returns>The expected text, unchanged.</returns>
        /// <exception cref="FileNotFoundException">The case has no such expected file.</exception>
        internal static string Expected(string caseName, string fileName)
        {
            string path = Path.Combine(FixturesRoot, caseName, fileName);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    "Fixture case " + caseName + " has no expected file " + fileName + ".", path);
            }

            return File.ReadAllText(path);
        }

        /// <summary>Loads one case from its <c>input.json</c>, or from the fixed loop for the generated case.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <returns>The models the case asks the stack to build.</returns>
        /// <exception cref="ArgumentException"><paramref name="caseName"/> is empty.</exception>
        /// <exception cref="DirectoryNotFoundException">The case folder does not exist.</exception>
        /// <exception cref="FileNotFoundException">The case has no <c>input.json</c>.</exception>
        /// <exception cref="InvalidOperationException">The input file is not a valid case.</exception>
        internal static FixtureInput Load(string caseName)
        {
            if (string.IsNullOrWhiteSpace(caseName))
            {
                throw new ArgumentException("A fixture case name is required.", nameof(caseName));
            }

            if (string.Equals(caseName, GeneratedCaseName, StringComparison.Ordinal))
            {
                return new TwoThousandGiftFixture(caseName);
            }

            string folder = Path.Combine(FixturesRoot, caseName);
            if (!Directory.Exists(folder))
            {
                throw new DirectoryNotFoundException("Fixture case " + caseName + " is not in " + FixturesRoot + ".");
            }

            string path = Path.Combine(folder, InputFile);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("Fixture case " + caseName + " has no " + InputFile + ".", path);
            }

            using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path)))
            {
                return Parse(caseName, document.RootElement);
            }
        }

        /// <summary>Reads a repository file by its path parts, for example <c>"dotnet", "README.md"</c>.</summary>
        /// <param name="relativeParts">The path of the file below the repository root.</param>
        /// <returns>The text of the file.</returns>
        internal static string RepositoryFileText(params string[] relativeParts)
        {
            return File.ReadAllText(Path.Combine(RepositoryRoot(), Path.Combine(relativeParts)));
        }

        /// <summary>Walks up from the test output folder to the repository root.</summary>
        /// <returns>The repository root, the folder that holds <c>dotnet/AnointedAutomation.sln</c>.</returns>
        /// <exception cref="InvalidOperationException">The root was not found.</exception>
        internal static string RepositoryRoot()
        {
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (File.Exists(Path.Combine(current.FullName, "dotnet", "AnointedAutomation.sln")))
                {
                    return current.FullName;
                }

                current = current.Parent;
            }

            throw new InvalidOperationException(
                "Could not find dotnet/AnointedAutomation.sln above " + AppContext.BaseDirectory + ".");
        }

        /// <summary>The expected HTML file name of one household's statement (#830).</summary>
        /// <param name="householdId">The household id from <see cref="HouseholdResolver"/>.</param>
        /// <returns>The file name <c>statement-{householdId}.html</c>.</returns>
        internal static string StatementHtmlOutput(string householdId)
        {
            return "statement-" + householdId + ".html";
        }

        /// <summary>The expected plain text file name of one household's statement (#830).</summary>
        /// <param name="householdId">The household id from <see cref="HouseholdResolver"/>.</param>
        /// <returns>The file name <c>statement-{householdId}.txt</c>.</returns>
        internal static string StatementTextOutput(string householdId)
        {
            return "statement-" + householdId + ".txt";
        }

        /// <summary>Parses a JSON string as a date.</summary>
        /// <param name="value">The JSON value.</param>
        /// <param name="name">The property name.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The date.</returns>
        private static DateOnly Date(JsonElement value, string name, string caseName)
        {
            if (value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " needs a date string '" + name + "'.");
            }

            string? text = value.GetString();
            if (text == null)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " needs a date string '" + name + "'.");
            }

            return DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>Reads an optional date property.</summary>
        /// <param name="element">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The date, or null when absent.</returns>
        private static DateOnly? OptionalDate(JsonElement element, string name, string caseName)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value) || value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            return Date(value, name, caseName);
        }

        /// <summary>Reads an optional whole number property.</summary>
        /// <param name="element">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The number, or null when absent.</returns>
        private static long? OptionalLong(JsonElement element, string name, string caseName)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value) || value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            long number;
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out number))
            {
                throw new InvalidOperationException(
                    "Fixture case " + caseName + " needs an integer '" + name + "'; money is integer minor units only.");
            }

            return number;
        }

        /// <summary>Reads an optional string property.</summary>
        /// <param name="element">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The string, or null when absent.</returns>
        private static string? OptionalString(JsonElement element, string name, string caseName)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value) || value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            return String(value, caseName);
        }

        /// <summary>Parses the input file of a fixture case.</summary>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="root">The root object of the case.</param>
        /// <returns>The parsed input.</returns>
        private static FixtureInput Parse(string caseName, JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " " + InputFile + " must be a JSON object.");
            }

            string kind = RequireString(root, "kind", caseName);
            IReadOnlyList<Donor> donors = ParseDonors(caseName, root);

            if (string.Equals(kind, "receipt", StringComparison.Ordinal))
            {
                Organization organization = ParseOrganization(caseName, RequireProperty(root, "organization", caseName));
                DateOnly clock = RequireDate(root, "clock", caseName);
                JsonElement numbering = RequireProperty(root, "numbering", caseName);
                string prefix = RequireString(numbering, "prefix", caseName);
                long start = RequireLong(numbering, "start", caseName);
                DateOnly? donorFilingDeadline = OptionalDate(root, "donorFilingDeadline", caseName);
                IReadOnlyList<Gift> gifts = ParseGifts(caseName, root);
                return new ReceiptFixture(caseName, organization, donors, gifts, (clock, prefix, start, donorFilingDeadline));
            }

            if (string.Equals(kind, "statement", StringComparison.Ordinal))
            {
                Organization organization = ParseOrganization(caseName, RequireProperty(root, "organization", caseName));
                DateOnly clock = RequireDate(root, "clock", caseName);
                JsonElement numbering = RequireProperty(root, "numbering", caseName);
                string prefix = RequireString(numbering, "prefix", caseName);
                long start = RequireLong(numbering, "start", caseName);
                int year = RequireInt(root, "year", caseName);
                DateOnly? donorFilingDeadline = OptionalDate(root, "donorFilingDeadline", caseName);
                HouseholdOptions options = ParseHouseholdOptions(
                    caseName,
                    RequireProperty(root, "householdOptions", caseName));
                IReadOnlyList<Gift> gifts = ParseGifts(caseName, root);
                return new StatementFixture(
                    caseName,
                    organization,
                    donors,
                    gifts,
                    year,
                    (clock, prefix, start, donorFilingDeadline),
                    options);
            }

            throw new InvalidOperationException(
                "Fixture case " + caseName + " has kind '" + kind + "'; use receipt or statement.");
        }

        /// <summary>Parses a postal address.</summary>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="element">The JSON object.</param>
        /// <returns>The address.</returns>
        private static PostalAddress ParseAddress(string caseName, JsonElement element)
        {
            string line1 = RequireString(element, "line1", caseName);
            string? line2 = OptionalString(element, "line2", caseName);
            string city = RequireString(element, "city", caseName);
            string region = RequireString(element, "region", caseName);
            string postalCode = RequireString(element, "postalCode", caseName);
            string countryCode = RequireString(element, "countryCode", caseName);
            return new PostalAddress(line1, line2, city, region, postalCode, countryCode);
        }

        /// <summary>Parses the benefits of a gift.</summary>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="array">The JSON array.</param>
        /// <returns>The benefits.</returns>
        private static IReadOnlyList<GiftBenefit> ParseBenefits(string caseName, JsonElement array)
        {
            if (array.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " benefits must be an array.");
            }

            List<GiftBenefit> benefits = new List<GiftBenefit>();
            foreach (JsonElement element in array.EnumerateArray())
            {
                string description = RequireString(element, "description", caseName);
                long? fairMarketValueMinor = OptionalLong(element, "fairMarketValueMinor", caseName);
                bool isInsubstantial = RequireBoolean(element, "isInsubstantial", caseName);
                bool isIntangibleReligious = RequireBoolean(element, "isIntangibleReligious", caseName);
                benefits.Add(new GiftBenefit(description, fairMarketValueMinor, isInsubstantial, isIntangibleReligious));
            }

            return benefits;
        }

        /// <summary>Parses a donor.</summary>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="element">The JSON object.</param>
        /// <returns>The donor.</returns>
        private static Donor ParseDonor(string caseName, JsonElement element)
        {
            string id = RequireString(element, "id", caseName);
            string displayName = RequireString(element, "displayName", caseName);
            string familyName = RequireString(element, "familyName", caseName);
            PostalAddress address = ParseAddress(caseName, RequireProperty(element, "address", caseName));
            IReadOnlyList<string> emails = ParseStrings(caseName, RequireProperty(element, "emails", caseName));
            string? householdId = OptionalString(element, "householdId", caseName);
            return new Donor(id, displayName, familyName, address, emails, householdId);
        }

        /// <summary>Parses the donors of a case.</summary>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="root">The root object of the case.</param>
        /// <returns>The donors.</returns>
        private static IReadOnlyList<Donor> ParseDonors(string caseName, JsonElement root)
        {
            JsonElement array = RequireProperty(root, "donors", caseName);
            if (array.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " donors must be an array.");
            }

            List<Donor> donors = new List<Donor>();
            foreach (JsonElement element in array.EnumerateArray())
            {
                donors.Add(ParseDonor(caseName, element));
            }

            if (donors.Count == 0)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " needs at least one donor.");
            }

            return donors;
        }

        /// <summary>Parses an enum value by name, ignoring case.</summary>
        /// <typeparam name="TEnum">The enum type.</typeparam>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="text">The name.</param>
        /// <returns>The value.</returns>
        private static TEnum ParseEnum<TEnum>(string caseName, string text)
            where TEnum : struct, Enum
        {
            TEnum value;
            if (!Enum.TryParse<TEnum>(text, true, out value))
            {
                throw new InvalidOperationException(
                    "Fixture case " + caseName + " has '" + text + "', which is not a " + typeof(TEnum).Name + " value.");
            }

            return value;
        }

        /// <summary>Parses a gift.</summary>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="element">The JSON object.</param>
        /// <returns>The gift.</returns>
        private static Gift ParseGift(string caseName, JsonElement element)
        {
            string id = RequireString(element, "id", caseName);
            string donorId = RequireString(element, "donorId", caseName);
            DateOnly date = RequireDate(element, "date", caseName);
            GiftKind kind = ParseEnum<GiftKind>(caseName, RequireString(element, "kind", caseName));
            long? amountMinor = OptionalLong(element, "amountMinor", caseName);
            string currency = RequireString(element, "currency", caseName);
            string? description = OptionalString(element, "description", caseName);
            NonCashCategory nonCashCategory = ParseEnum<NonCashCategory>(
                caseName,
                RequireString(element, "nonCashCategory", caseName));
            string? fundOrNote = OptionalString(element, "fundOrNote", caseName);
            IReadOnlyList<GiftBenefit> benefits = ParseBenefits(caseName, RequireProperty(element, "benefits", caseName));
            return new Gift(id, donorId, date, (kind, amountMinor, currency), (description, nonCashCategory), fundOrNote, benefits);
        }

        /// <summary>Parses the gifts of a case.</summary>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="root">The root object of the case.</param>
        /// <returns>The gifts.</returns>
        private static IReadOnlyList<Gift> ParseGifts(string caseName, JsonElement root)
        {
            JsonElement array = RequireProperty(root, "gifts", caseName);
            if (array.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " gifts must be an array.");
            }

            List<Gift> gifts = new List<Gift>();
            foreach (JsonElement element in array.EnumerateArray())
            {
                gifts.Add(ParseGift(caseName, element));
            }

            return gifts;
        }

        /// <summary>Parses the household grouping options.</summary>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="element">The JSON object.</param>
        /// <returns>The options.</returns>
        private static HouseholdOptions ParseHouseholdOptions(string caseName, JsonElement element)
        {
            bool groupByAddress = RequireBoolean(element, "groupByAddress", caseName);
            bool mergeBySharedEmail = RequireBoolean(element, "mergeBySharedEmail", caseName);
            bool stripPlusTag = RequireBoolean(element, "stripPlusTag", caseName);
            JsonElement pairs = RequireProperty(element, "doNotMerge", caseName);
            if (pairs.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " doNotMerge must be an array of pairs.");
            }

            List<(string, string)> doNotMerge = new List<(string, string)>();
            foreach (JsonElement pair in pairs.EnumerateArray())
            {
                if (pair.ValueKind != JsonValueKind.Array)
                {
                    throw new InvalidOperationException("Fixture case " + caseName + " doNotMerge entry must be a pair.");
                }

                List<string> ids = new List<string>();
                foreach (JsonElement id in pair.EnumerateArray())
                {
                    ids.Add(String(id, caseName));
                }

                if (ids.Count != 2)
                {
                    throw new InvalidOperationException("Fixture case " + caseName + " doNotMerge entry must hold two ids.");
                }

                doNotMerge.Add((ids[0], ids[1]));
            }

            return new HouseholdOptions(groupByAddress, mergeBySharedEmail, stripPlusTag, doNotMerge);
        }

        /// <summary>Parses the organization.</summary>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="element">The JSON object.</param>
        /// <returns>The organization.</returns>
        private static Organization ParseOrganization(string caseName, JsonElement element)
        {
            string legalName = RequireString(element, "legalName", caseName);
            string ein = RequireString(element, "ein", caseName);
            PostalAddress address = ParseAddress(caseName, RequireProperty(element, "address", caseName));
            bool isReligiousOrg = RequireBoolean(element, "isReligiousOrg", caseName);
            string? signerName = OptionalString(element, "signerName", caseName);
            string? signerTitle = OptionalString(element, "signerTitle", caseName);
            return new Organization(legalName, ein, address, isReligiousOrg, signerName, signerTitle);
        }

        /// <summary>Parses an array of strings.</summary>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <param name="array">The JSON array.</param>
        /// <returns>The strings.</returns>
        private static IReadOnlyList<string> ParseStrings(string caseName, JsonElement array)
        {
            if (array.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " expected an array of strings.");
            }

            List<string> values = new List<string>();
            foreach (JsonElement element in array.EnumerateArray())
            {
                values.Add(String(element, caseName));
            }

            return values;
        }

        /// <summary>Reads a required boolean property.</summary>
        /// <param name="element">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The value.</returns>
        private static bool RequireBoolean(JsonElement element, string name, string caseName)
        {
            JsonElement value = RequireProperty(element, name, caseName);
            if (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " needs a boolean '" + name + "'.");
            }

            return value.GetBoolean();
        }

        /// <summary>Reads a required date property.</summary>
        /// <param name="element">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The date.</returns>
        private static DateOnly RequireDate(JsonElement element, string name, string caseName)
        {
            JsonElement value = RequireProperty(element, name, caseName);
            return Date(value, name, caseName);
        }

        /// <summary>Reads a required 32-bit integer property.</summary>
        /// <param name="element">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The number.</returns>
        private static int RequireInt(JsonElement element, string name, string caseName)
        {
            long number = RequireLong(element, name, caseName);
            if (number < int.MinValue || number > int.MaxValue)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " needs a 32-bit integer '" + name + "'.");
            }

            return (int)number;
        }

        /// <summary>Reads a required 64-bit integer property.</summary>
        /// <param name="element">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The number.</returns>
        private static long RequireLong(JsonElement element, string name, string caseName)
        {
            JsonElement value = RequireProperty(element, name, caseName);
            long number;
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out number))
            {
                throw new InvalidOperationException(
                    "Fixture case " + caseName + " needs an integer '" + name + "'; money is integer minor units only.");
            }

            return number;
        }

        /// <summary>Gets a property that must be present.</summary>
        /// <param name="element">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The property value.</returns>
        private static JsonElement RequireProperty(JsonElement element, string name, string caseName)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value))
            {
                throw new InvalidOperationException("Fixture case " + caseName + " needs a '" + name + "' property.");
            }

            return value;
        }

        /// <summary>Reads a required string property.</summary>
        /// <param name="element">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The string.</returns>
        private static string RequireString(JsonElement element, string name, string caseName)
        {
            JsonElement value = RequireProperty(element, name, caseName);
            return String(value, caseName);
        }

        /// <summary>The source <c>Fixtures</c> folder of the test project, which git holds under version control.</summary>
        /// <returns>The absolute path of the source fixture folder.</returns>
        /// <exception cref="DirectoryNotFoundException">The source fixtures folder is missing.</exception>
        private static string SourceFixturesRoot()
        {
            string sourceRoot = Path.Combine(
                RepositoryRoot(),
                "dotnet",
                "AnointedAutomation.DonationReceipts.Tests",
                "Fixtures");
            if (!Directory.Exists(sourceRoot))
            {
                throw new DirectoryNotFoundException("The source fixture folder " + sourceRoot + " is missing.");
            }

            return sourceRoot;
        }

        /// <summary>Gets the text of a JSON string value.</summary>
        /// <param name="value">The JSON value.</param>
        /// <param name="caseName">The fixture case name, used in errors.</param>
        /// <returns>The string.</returns>
        private static string String(JsonElement value, string caseName)
        {
            if (value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " needs a string value.");
            }

            string? text = value.GetString();
            if (text == null)
            {
                throw new InvalidOperationException("Fixture case " + caseName + " needs a string value.");
            }

            return text;
        }
    }
}
