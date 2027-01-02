// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>The editable limits of a Shopify store migration recipe.</summary>
    public sealed class ShopifyStoreLimits
    {
        /// <summary>Gets or sets the maximum number of option names a product may have (1 to 3, the Shopify limit).</summary>
        public int MaxOptionsPerProduct { get; set; }

        /// <summary>Gets or sets the maximum number of distinct values one option may have (1 to 100).</summary>
        public int MaxValuesPerOption { get; set; }

        /// <summary>Gets or sets the maximum number of variants a product may have (1 to 2048, the Shopify limit).</summary>
        public int MaxVariantsPerProduct { get; set; }
    }

    /// <summary>The editable fuzzy duplicate review settings of a Shopify store migration recipe.</summary>
    public sealed class ShopifyStoreMatchingOptions
    {
        /// <summary>Gets or sets the ambiguity margin in [0, 1] passed to the matching scorer.</summary>
        public double AmbiguityMargin { get; set; }

        /// <summary>Gets or sets the largest blocking bucket scored; bigger buckets are skipped to keep the review bounded.</summary>
        public int MaxBucketSize { get; set; }

        /// <summary>Gets or sets the minimum match score in [0, 1] for a duplicate candidate.</summary>
        public double Threshold { get; set; }
    }

    /// <summary>The explicit source values that mean a customer consented to marketing.</summary>
    public sealed class ShopifyStoreConsentOptions
    {
        /// <summary>Gets or sets the non-empty source values that mean consent was not given.</summary>
        public List<string> FalseValues { get; set; } = new List<string>();

        /// <summary>Gets or sets the non-empty source values that mean consent was given.</summary>
        public List<string> TrueValues { get; set; } = new List<string>();
    }

    /// <summary>Editable source column headers for each input file, keyed by logical field name.</summary>
    public sealed class ShopifyStoreColumnMaps
    {
        /// <summary>Gets or sets the collection export column map.</summary>
        public Dictionary<string, string> Collections { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Gets or sets the customer export column map.</summary>
        public Dictionary<string, string> Customers { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Gets or sets the order line item export column map.</summary>
        public Dictionary<string, string> OrderItems { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Gets or sets the order export column map.</summary>
        public Dictionary<string, string> Orders { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Gets or sets the product export column map.</summary>
        public Dictionary<string, string> Products { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
    }

    /// <summary>
    /// A versioned, editable Shopify store migration recipe. The recipe is a data file: column maps name the
    /// source headers, so a new store platform is a new recipe file rather than new code.
    /// </summary>
    public sealed class ShopifyStoreRecipeSpec
    {
        private const string ColumnMapPrefix = "The column map for '";

        /// <summary>The only recipe version this library supports.</summary>
        public const string SupportedRecipeVersion = "1.0.0";

        /// <summary>Gets or sets the editable column maps for every input file.</summary>
        public ShopifyStoreColumnMaps ColumnMaps { get; set; } = new ShopifyStoreColumnMaps();

        /// <summary>Gets or sets the target option, variant and option value limits.</summary>
        public ShopifyStoreLimits Limits { get; set; } = new ShopifyStoreLimits();

        /// <summary>Gets or sets the explicit source values that mean marketing consent.</summary>
        public ShopifyStoreConsentOptions MarketingConsent { get; set; } = new ShopifyStoreConsentOptions();

        /// <summary>Gets or sets the fuzzy duplicate review settings.</summary>
        public ShopifyStoreMatchingOptions Matching { get; set; } = new ShopifyStoreMatchingOptions();

        /// <summary>Gets or sets the recipe display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the recipe contract version.</summary>
        public string RecipeVersion { get; set; } = string.Empty;

        /// <summary>Gets or sets the inclusive absolute amount tolerance used when reconciling order totals.</summary>
        public decimal ReconciliationTolerance { get; set; }

        /// <summary>Gets the required logical collection fields.</summary>
        public static IReadOnlyList<string> RequiredCollectionFields { get; } = new List<string> { "collectionId", "title", "oldPath" }.AsReadOnly();

        /// <summary>Gets the required logical customer fields.</summary>
        public static IReadOnlyList<string> RequiredCustomerFields { get; } = new List<string> { "customerId", "email", "marketingConsent" }.AsReadOnly();

        /// <summary>Gets the required logical order fields.</summary>
        public static IReadOnlyList<string> RequiredOrderFields { get; } = new List<string> { "orderId", "orderNumber", "orderDate", "customerId", "currency", "total" }.AsReadOnly();

        /// <summary>Gets the required logical order item fields.</summary>
        public static IReadOnlyList<string> RequiredOrderItemFields { get; } = new List<string> { "orderId", "sku", "quantity", "unitPrice" }.AsReadOnly();

        /// <summary>Gets the required logical product fields.</summary>
        public static IReadOnlyList<string> RequiredProductFields { get; } = new List<string> { "productId", "title", "oldPath", "sku", "price", "inventoryQuantity" }.AsReadOnly();

        /// <summary>Gets or sets the source platform this recipe's column maps read.</summary>
        public string SourcePlatform { get; set; } = string.Empty;

        /// <summary>Gets or sets the ISO 4217 currency code used for product prices.</summary>
        public string StoreCurrency { get; set; } = string.Empty;

        /// <summary>Computes the SHA-256 recipe hash over canonical JSON with column maps sorted by key.</summary>
        /// <returns>The uppercase hexadecimal recipe hash.</returns>
        public string ComputeHash()
        {
            Validate();
            JsonObject root = new JsonObject
            {
                ["recipeVersion"] = RecipeVersion,
                ["name"] = Name,
                ["sourcePlatform"] = SourcePlatform,
                ["storeCurrency"] = StoreCurrency,
                ["limits"] = new JsonObject
                {
                    ["maxOptionsPerProduct"] = Limits.MaxOptionsPerProduct,
                    ["maxVariantsPerProduct"] = Limits.MaxVariantsPerProduct,
                    ["maxValuesPerOption"] = Limits.MaxValuesPerOption
                },
                ["matching"] = new JsonObject
                {
                    ["threshold"] = Matching.Threshold,
                    ["ambiguityMargin"] = Matching.AmbiguityMargin,
                    ["maxBucketSize"] = Matching.MaxBucketSize
                },
                ["reconciliationTolerance"] = ReconciliationTolerance,
                ["marketingConsent"] = new JsonObject
                {
                    ["trueValues"] = ToJsonArray(MarketingConsent.TrueValues),
                    ["falseValues"] = ToJsonArray(MarketingConsent.FalseValues)
                },
                ["columnMaps"] = new JsonObject
                {
                    ["products"] = ToCanonicalMap(ColumnMaps.Products),
                    ["customers"] = ToCanonicalMap(ColumnMaps.Customers),
                    ["orders"] = ToCanonicalMap(ColumnMaps.Orders),
                    ["orderItems"] = ToCanonicalMap(ColumnMaps.OrderItems),
                    ["collections"] = ToCanonicalMap(ColumnMaps.Collections)
                }
            };
            string canonical = root.ToJsonString(new JsonSerializerOptions { WriteIndented = false });
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
        }

        /// <summary>Loads and validates a recipe from a JSON file.</summary>
        /// <param name="path">The recipe file path.</param>
        /// <returns>The validated recipe.</returns>
        /// <exception cref="ArgumentException"><paramref name="path"/> is empty or whitespace.</exception>
        /// <exception cref="ShopifyStoreRecipeInputException">The file cannot be read.</exception>
        /// <exception cref="ShopifyStoreRecipeException">The recipe JSON is invalid.</exception>
        public static ShopifyStoreRecipeSpec Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The recipe path must not be empty or whitespace.", nameof(path));
            }

            if (!File.Exists(path))
            {
                throw new ShopifyStoreRecipeInputException("The recipe file '" + path + "' does not exist.");
            }

            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch (IOException ex)
            {
                LogMessage.Error(ex.Message, ex, ("path", path));
                throw new ShopifyStoreRecipeInputException("The recipe file '" + path + "' cannot be read.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Error(ex.Message, ex, ("path", path));
                throw new ShopifyStoreRecipeInputException("The recipe file '" + path + "' cannot be read.", ex);
            }

            return Parse(json);
        }

        /// <summary>Parses and validates a recipe from JSON.</summary>
        /// <param name="json">The recipe JSON document.</param>
        /// <returns>The validated recipe.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="ShopifyStoreRecipeException">The recipe JSON is invalid.</exception>
        public static ShopifyStoreRecipeSpec Parse(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            JsonSerializerOptions options = CreateSerializerOptions();
            ShopifyStoreRecipeSpec? parsed;
            try
            {
                parsed = JsonSerializer.Deserialize<ShopifyStoreRecipeSpec>(json, options);
            }
            catch (JsonException ex)
            {
                LogMessage.Error(ex.Message, ex);
                throw new ShopifyStoreRecipeException("The recipe JSON is invalid: " + ex.Message, ex);
            }

            if (parsed == null)
            {
                throw new ShopifyStoreRecipeException("The recipe JSON must hold a recipe object.");
            }

            parsed.Validate();
            return parsed;
        }

        /// <summary>Serializes this recipe to indented camelCase JSON.</summary>
        /// <returns>The recipe JSON.</returns>
        public string ToJson()
        {
            Validate();
            return JsonSerializer.Serialize(this, CreateSerializerOptions());
        }

        /// <summary>Validates the recipe contract, limits, consent values and column maps.</summary>
        /// <exception cref="ShopifyStoreRecipeException">A recipe field is missing or invalid.</exception>
        public void Validate()
        {
            if (!string.Equals(RecipeVersion, SupportedRecipeVersion, StringComparison.Ordinal))
            {
                throw new ShopifyStoreRecipeException("Unsupported recipe version '" + RecipeVersion + "'; this library supports '" + SupportedRecipeVersion + "'.");
            }

            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ShopifyStoreRecipeException("The recipe name must not be empty.");
            }

            if (string.IsNullOrWhiteSpace(SourcePlatform))
            {
                throw new ShopifyStoreRecipeException("The source platform must not be empty.");
            }

            ValidateCurrency(StoreCurrency, "storeCurrency");
            ValidateLimits(Limits);
            ValidateMatching(Matching);
            if (ReconciliationTolerance < 0m)
            {
                throw new ShopifyStoreRecipeException("The reconciliation tolerance must not be negative.");
            }

            ValidateConsent(MarketingConsent);
            ValidateColumnMaps(ColumnMaps);
        }

        /// <summary>Validates one ISO 4217 currency code.</summary>
        /// <param name="currency">The code to validate.</param>
        /// <param name="field">The field name used in the error message.</param>
        /// <exception cref="ShopifyStoreRecipeException">The code is not three uppercase ASCII letters.</exception>
        public static void ValidateCurrency(string currency, string field)
        {
            if (currency == null || currency.Length != 3)
            {
                throw new ShopifyStoreRecipeException("The " + field + " must be a three-letter ISO 4217 currency code.");
            }

            for (int index = 0; index < currency.Length; index++)
            {
                char character = currency[index];
                if (character < 'A' || character > 'Z')
                {
                    throw new ShopifyStoreRecipeException("The " + field + " must be a three-letter uppercase ISO 4217 currency code.");
                }
            }
        }

        private static HashSet<string> BuildAllowedFields(IReadOnlyList<string> requiredFields, IReadOnlyList<string> optionalFields)
        {
            HashSet<string> allowed = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < requiredFields.Count; index++)
            {
                allowed.Add(requiredFields[index]);
            }

            for (int index = 0; index < optionalFields.Count; index++)
            {
                allowed.Add(optionalFields[index]);
            }

            return allowed;
        }

        private static JsonSerializerOptions CreateSerializerOptions()
        {
            JsonSerializerOptions options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true,
                WriteIndented = true,
                UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
            };
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }

        private static JsonObject ToCanonicalMap(Dictionary<string, string> map)
        {
            List<string> keys = new List<string>(map.Keys);
            keys.Sort(StringComparer.Ordinal);
            JsonObject canonical = new JsonObject();
            for (int index = 0; index < keys.Count; index++)
            {
                string key = keys[index];
                canonical[key] = map[key];
            }
            return canonical;
        }

        private static JsonArray ToJsonArray(List<string> values)
        {
            JsonArray array = new JsonArray();
            for (int index = 0; index < values.Count; index++)
            {
                array.Add(values[index]);
            }
            return array;
        }

        private static void ValidateAddressMap(Dictionary<string, string> customers)
        {
            bool anyAddress = customers.ContainsKey("address1") || customers.ContainsKey("city") || customers.ContainsKey("country") || customers.ContainsKey("postalCode");
            if (!anyAddress)
            {
                return;
            }

            bool complete = customers.ContainsKey("address1") && customers.ContainsKey("city") && customers.ContainsKey("country") && customers.ContainsKey("postalCode");
            if (!complete)
            {
                throw new ShopifyStoreRecipeException("A customer address column map needs address1, city, country and postalCode together.");
            }
        }

        private static void ValidateColumnEntries(string entity, Dictionary<string, string> map, HashSet<string> allowed)
        {
            HashSet<string> sourceColumns = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in map)
            {
                if (string.IsNullOrWhiteSpace(pair.Key))
                {
                    throw new ShopifyStoreRecipeException(ColumnMapPrefix + entity + "' contains a blank logical field name.");
                }

                if (!allowed.Contains(pair.Key))
                {
                    throw new ShopifyStoreRecipeException(ColumnMapPrefix + entity + "' contains unknown logical field '" + pair.Key + "'.");
                }

                if (string.IsNullOrWhiteSpace(pair.Value))
                {
                    throw new ShopifyStoreRecipeException(ColumnMapPrefix + entity + "' maps '" + pair.Key + "' to a blank source column.");
                }

                if (!sourceColumns.Add(pair.Value))
                {
                    throw new ShopifyStoreRecipeException(ColumnMapPrefix + entity + "' maps more than one logical field to source column '" + pair.Value + "'.");
                }
            }
        }

        private static void ValidateColumnMap(string entity, Dictionary<string, string>? map, IReadOnlyList<string> requiredFields, IReadOnlyList<string> optionalFields)
        {
            if (map == null)
            {
                throw new ShopifyStoreRecipeException(ColumnMapPrefix + entity + "' must not be null.");
            }

            if (map.Count == 0)
            {
                throw new ShopifyStoreRecipeException(ColumnMapPrefix + entity + "' must not be empty.");
            }

            HashSet<string> allowed = BuildAllowedFields(requiredFields, optionalFields);
            ValidateColumnEntries(entity, map, allowed);
            for (int index = 0; index < requiredFields.Count; index++)
            {
                if (!map.ContainsKey(requiredFields[index]))
                {
                    throw new ShopifyStoreRecipeException(ColumnMapPrefix + entity + "' is missing required logical field '" + requiredFields[index] + "'.");
                }
            }
        }

        private static void ValidateColumnMaps(ShopifyStoreColumnMaps maps)
        {
            if (maps == null)
            {
                throw new ShopifyStoreRecipeException("The column maps must not be null.");
            }

            List<string> productOptional = new List<string>
            {
                "handle", "vendor", "productType", "compareAtPrice", "barcode", "imageUrl", "imageAlt",
                "option1Name", "option1Value", "option2Name", "option2Value", "option3Name", "option3Value",
                "option4Name", "option4Value"
            };
            ValidateColumnMap("products", maps.Products, RequiredProductFields, productOptional);
            ValidateOptionPairs(maps.Products);

            List<string> customerOptional = new List<string>
            {
                "firstName", "lastName", "phone", "address1", "address2", "city", "province", "country", "postalCode"
            };
            ValidateColumnMap("customers", maps.Customers, RequiredCustomerFields, customerOptional);
            ValidateAddressMap(maps.Customers);

            ValidateColumnMap("orders", maps.Orders, RequiredOrderFields, new List<string>());
            ValidateColumnMap("orderItems", maps.OrderItems, RequiredOrderItemFields, new List<string> { "title" });
            ValidateColumnMap("collections", maps.Collections, RequiredCollectionFields, new List<string> { "handle" });
        }

        private static void ValidateConsent(ShopifyStoreConsentOptions consent)
        {
            if (consent == null)
            {
                throw new ShopifyStoreRecipeException("The marketing consent values must not be null.");
            }

            if (consent.TrueValues == null || consent.TrueValues.Count == 0)
            {
                throw new ShopifyStoreRecipeException("At least one marketing consent true value is required.");
            }

            if (consent.FalseValues == null || consent.FalseValues.Count == 0)
            {
                throw new ShopifyStoreRecipeException("At least one marketing consent false value is required.");
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ValidateConsentValues(consent.TrueValues, "true", seen);
            ValidateConsentValues(consent.FalseValues, "false", seen);
        }

        private static void ValidateConsentValues(List<string> values, string kind, HashSet<string> seen)
        {
            for (int index = 0; index < values.Count; index++)
            {
                string value = values[index];
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ShopifyStoreRecipeException("A marketing consent " + kind + " value must not be blank.");
                }

                if (!seen.Add(value.Trim()))
                {
                    throw new ShopifyStoreRecipeException("The marketing consent value '" + value + "' is listed more than once or as both true and false.");
                }
            }
        }

        private static void ValidateLimits(ShopifyStoreLimits limits)
        {
            if (limits == null)
            {
                throw new ShopifyStoreRecipeException("The limits must not be null.");
            }

            if (limits.MaxOptionsPerProduct < 1 || limits.MaxOptionsPerProduct > 3)
            {
                throw new ShopifyStoreRecipeException("MaxOptionsPerProduct must be from 1 to 3.");
            }

            if (limits.MaxVariantsPerProduct < 1 || limits.MaxVariantsPerProduct > 2048)
            {
                throw new ShopifyStoreRecipeException("MaxVariantsPerProduct must be from 1 to 2048.");
            }

            if (limits.MaxValuesPerOption < 1 || limits.MaxValuesPerOption > 100)
            {
                throw new ShopifyStoreRecipeException("MaxValuesPerOption must be from 1 to 100.");
            }
        }

        private static void ValidateMatching(ShopifyStoreMatchingOptions matching)
        {
            if (matching == null)
            {
                throw new ShopifyStoreRecipeException("The matching options must not be null.");
            }

            if (!double.IsFinite(matching.Threshold) || matching.Threshold < 0.0 || matching.Threshold > 1.0)
            {
                throw new ShopifyStoreRecipeException("The matching threshold must be finite and in [0, 1].");
            }

            if (!double.IsFinite(matching.AmbiguityMargin) || matching.AmbiguityMargin < 0.0 || matching.AmbiguityMargin > 1.0)
            {
                throw new ShopifyStoreRecipeException("The matching ambiguity margin must be finite and in [0, 1].");
            }

            if (matching.MaxBucketSize < 1)
            {
                throw new ShopifyStoreRecipeException("The matching max bucket size must be at least 1.");
            }
        }

        private static void ValidateOptionPairs(Dictionary<string, string> products)
        {
            bool previousPresent = true;
            for (int option = 1; option <= 4; option++)
            {
                string nameKey = "option" + option + "Name";
                string valueKey = "option" + option + "Value";
                bool hasName = products.ContainsKey(nameKey);
                bool hasValue = products.ContainsKey(valueKey);
                if (hasName != hasValue)
                {
                    throw new ShopifyStoreRecipeException("The product column map must map both '" + nameKey + "' and '" + valueKey + "' together.");
                }

                bool present = hasName && hasValue;
                if (present && !previousPresent)
                {
                    throw new ShopifyStoreRecipeException("The product column map must list option pairs in order starting at option1.");
                }

                previousPresent = present;
            }
        }
    }
}
