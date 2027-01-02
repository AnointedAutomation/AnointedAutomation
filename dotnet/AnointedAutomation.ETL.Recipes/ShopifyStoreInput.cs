// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using AnointedAutomation.DataMapper;
using AnointedAutomation.DataQuality;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Recipes
{
    internal sealed class ShopifyStoreCsv
    {
        public ShopifyStoreCsv(string role, string path, string sha256, IReadOnlyList<string> headers, IReadOnlyList<CsvRecord> records)
        {
            Role = role;
            Path = path;
            Sha256 = sha256;
            Headers = headers;
            Records = records;
        }

        public IReadOnlyList<string> Headers { get; }

        public string Path { get; }

        public IReadOnlyList<CsvRecord> Records { get; }

        public string Role { get; }

        public string Sha256 { get; }
    }

    internal sealed class ShopifyStoreLoadedInputs
    {
        public ShopifyStoreLoadedInputs(
            ShopifyStoreRecipeSpec recipe,
            string recipeHash,
            string planHash,
            IReadOnlyDictionary<string, ShopifyStoreCsv> files)
        {
            Recipe = recipe;
            RecipeHash = recipeHash;
            PlanHash = planHash;
            Files = files;
        }

        public IReadOnlyDictionary<string, ShopifyStoreCsv> Files { get; }

        public string PlanHash { get; }

        public ShopifyStoreRecipeSpec Recipe { get; }

        public string RecipeHash { get; }
    }

    internal static class ShopifyStoreInputLoader
    {
        private const string CollectionRole = "collections";
        private const string CustomerRole = "customers";
        private const string FileActionSuffix = "' cannot be read.";
        private const string FileMissingSuffix = "' does not exist.";
        private const string FilePrefix = "The source file '";
        private const string FileRoleSegment = " file '";
        private const string InvalidCsvSuffix = "' is not valid CSV: ";
        private const string OrderItemRole = "orderItems";
        private const string OrderRole = "orders";
        private const string ProductRole = "products";

        public static ShopifyStoreProfile BuildProfile(ShopifyStoreLoadedInputs inputs)
        {
            List<ShopifyStoreFileProfile> profiles = new List<ShopifyStoreFileProfile>();
            List<string> roles = new List<string> { ProductRole, CustomerRole, OrderRole, OrderItemRole, CollectionRole };
            for (int roleIndex = 0; roleIndex < roles.Count; roleIndex++)
            {
                string role = roles[roleIndex];
                ShopifyStoreCsv file = inputs.Files[role];
                Dictionary<string, string> map = GetMap(inputs.Recipe, role);
                Dictionary<string, string> mappedColumns = new Dictionary<string, string>(StringComparer.Ordinal);
                List<string> mapKeys = new List<string>(map.Keys);
                mapKeys.Sort(StringComparer.Ordinal);
                HashSet<string> mappedHeaders = new HashSet<string>(StringComparer.Ordinal);
                for (int keyIndex = 0; keyIndex < mapKeys.Count; keyIndex++)
                {
                    string logical = mapKeys[keyIndex];
                    string header = map[logical];
                    mappedColumns.Add(logical, header);
                    mappedHeaders.Add(header);
                }

                List<string> unmappedColumns = new List<string>();
                for (int headerIndex = 0; headerIndex < file.Headers.Count; headerIndex++)
                {
                    string header = file.Headers[headerIndex];
                    if (!mappedHeaders.Contains(header))
                    {
                        unmappedColumns.Add(header);
                    }
                }

                profiles.Add(new ShopifyStoreFileProfile(
                    role,
                    Path.GetFileName(file.Path),
                    file.Records.Count,
                    file.Headers,
                    mappedColumns,
                    unmappedColumns));
            }

            Dictionary<string, string> fingerprints = new Dictionary<string, string>(StringComparer.Ordinal);
            fingerprints.Add(ProductRole, inputs.Files[ProductRole].Sha256);
            fingerprints.Add(CustomerRole, inputs.Files[CustomerRole].Sha256);
            fingerprints.Add(OrderRole, inputs.Files[OrderRole].Sha256);
            fingerprints.Add(OrderItemRole, inputs.Files[OrderItemRole].Sha256);
            fingerprints.Add(CollectionRole, inputs.Files[CollectionRole].Sha256);
            return new ShopifyStoreProfile(
                inputs.Recipe.RecipeVersion,
                inputs.Recipe.Name,
                inputs.Recipe.SourcePlatform,
                inputs.RecipeHash,
                profiles,
                fingerprints);
        }

        public static string ComputePlanHash(ShopifyStoreRecipeSpec recipe, ShopifyStoreSourceFiles sources)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources));
            }

            recipe.Validate();
            Dictionary<string, ShopifyStoreCsv> files = new Dictionary<string, ShopifyStoreCsv>(StringComparer.Ordinal);
            files.Add(ProductRole, HashOnly(ProductRole, sources.Products));
            files.Add(CustomerRole, HashOnly(CustomerRole, sources.Customers));
            files.Add(OrderRole, HashOnly(OrderRole, sources.Orders));
            files.Add(OrderItemRole, HashOnly(OrderItemRole, sources.OrderItems));
            files.Add(CollectionRole, HashOnly(CollectionRole, sources.Collections));
            return ComputePlanHash(recipe.ComputeHash(), files);
        }

        public static ShopifyStoreLoadedInputs Load(ShopifyStoreRecipeSpec recipe, ShopifyStoreSourceFiles sources)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources));
            }

            recipe.Validate();
            Dictionary<string, ShopifyStoreCsv> files = new Dictionary<string, ShopifyStoreCsv>(StringComparer.Ordinal);
            files.Add(ProductRole, ReadCsv(ProductRole, sources.Products, recipe.ColumnMaps.Products));
            files.Add(CustomerRole, ReadCsv(CustomerRole, sources.Customers, recipe.ColumnMaps.Customers));
            files.Add(OrderRole, ReadCsv(OrderRole, sources.Orders, recipe.ColumnMaps.Orders));
            files.Add(OrderItemRole, ReadCsv(OrderItemRole, sources.OrderItems, recipe.ColumnMaps.OrderItems));
            files.Add(CollectionRole, ReadCsv(CollectionRole, sources.Collections, recipe.ColumnMaps.Collections));
            string recipeHash = recipe.ComputeHash();
            string planHash = ComputePlanHash(recipeHash, files);
            return new ShopifyStoreLoadedInputs(recipe, recipeHash, planHash, files);
        }

        private static string ComputePlanHash(string recipeHash, IReadOnlyDictionary<string, ShopifyStoreCsv> files)
        {
            StringBuilder canonical = new StringBuilder();
            canonical.Append(recipeHash);
            string[] roles = { ProductRole, CustomerRole, OrderRole, OrderItemRole, CollectionRole };
            for (int index = 0; index < roles.Length; index++)
            {
                ShopifyStoreCsv file = files[roles[index]];
                canonical.Append('\n');
                canonical.Append(file.Role);
                canonical.Append(':');
                canonical.Append(file.Sha256);
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical.ToString())));
        }

        private static Dictionary<string, string> GetMap(ShopifyStoreRecipeSpec recipe, string role)
        {
            if (string.Equals(role, ProductRole, StringComparison.Ordinal))
            {
                return recipe.ColumnMaps.Products;
            }

            if (string.Equals(role, CustomerRole, StringComparison.Ordinal))
            {
                return recipe.ColumnMaps.Customers;
            }

            if (string.Equals(role, OrderRole, StringComparison.Ordinal))
            {
                return recipe.ColumnMaps.Orders;
            }

            if (string.Equals(role, OrderItemRole, StringComparison.Ordinal))
            {
                return recipe.ColumnMaps.OrderItems;
            }

            return recipe.ColumnMaps.Collections;
        }

        private static string HashFile(string path)
        {
            if (!File.Exists(path))
            {
                throw new ShopifyStoreRecipeInputException(FilePrefix + path + FileMissingSuffix);
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                return Convert.ToHexString(SHA256.HashData(bytes));
            }
            catch (IOException ex)
            {
            LogMessage.Error(ex.Message, ex);
                throw new ShopifyStoreRecipeInputException(FilePrefix + path + FileActionSuffix, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
            LogMessage.Error(ex.Message, ex);
                throw new ShopifyStoreRecipeInputException(FilePrefix + path + FileActionSuffix, ex);
            }
        }

        private static ShopifyStoreCsv HashOnly(string role, string path)
        {
            string sha256 = HashFile(path);
            return new ShopifyStoreCsv(role, path, sha256, new List<string>().AsReadOnly(), new List<CsvRecord>().AsReadOnly());
        }

        private static ShopifyStoreCsv ReadCsv(string role, string path, Dictionary<string, string> columnMap)
        {
            string sha256 = HashFile(path);
            IReadOnlyList<CsvRecord> all;
            try
            {
                using (StreamReader reader = new StreamReader(path, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true))
                {
                    all = CsvRecordReader.ReadAll(reader);
                }
            }
            catch (CsvException ex)
            {
            LogMessage.Error(ex.Message, ex);
                throw new ShopifyStoreRecipeInputException("The " + role + FileRoleSegment + path + InvalidCsvSuffix + ex.Message, ex);
            }
            catch (IOException ex)
            {
            LogMessage.Error(ex.Message, ex);
                throw new ShopifyStoreRecipeInputException("The " + role + FileRoleSegment + path + FileActionSuffix, ex);
            }

            if (all.Count == 0)
            {
                throw new ShopifyStoreRecipeInputException("The " + role + FileRoleSegment + path + "' has no header row.");
            }

            List<string> headers = new List<string>(all[0].Cells);
            HashSet<string> seenHeaders = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < headers.Count; index++)
            {
                string header = headers[index];
                if (string.IsNullOrWhiteSpace(header))
                {
                    throw new ShopifyStoreRecipeInputException("The " + role + FileRoleSegment + path + "' has a blank header at column " + (index + 1) + ".");
                }

                if (!seenHeaders.Add(header))
                {
                    throw new ShopifyStoreRecipeInputException("The " + role + FileRoleSegment + path + "' repeats the header '" + header + "'.");
                }
            }

            HashSet<string> usedHeaders = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in columnMap)
            {
                if (!seenHeaders.Contains(pair.Value))
                {
                    throw new ShopifyStoreRecipeInputException("The " + role + FileRoleSegment + path + "' has no header '" + pair.Value + "' for logical field '" + pair.Key + "'.");
                }

                usedHeaders.Add(pair.Value);
            }

            List<CsvRecord> records = new List<CsvRecord>();
            for (int index = 1; index < all.Count; index++)
            {
                records.Add(all[index]);
            }

            return new ShopifyStoreCsv(role, path, sha256, headers.AsReadOnly(), records.AsReadOnly());
        }
    }

    internal sealed class ShopifyStoreMappedRow
    {
        public ShopifyStoreMappedRow(bool success, IReadOnlyDictionary<string, string?> fields, string reason, string detail)
        {
            Success = success;
            Fields = fields;
            Reason = reason;
            Detail = detail;
        }

        public string Detail { get; }

        public IReadOnlyDictionary<string, string?> Fields { get; }

        public string Reason { get; }

        public bool Success { get; }
    }

    internal sealed class ShopifyStoreRowMapper
    {
        private const string CurrencyField = "currency";
        private const string EmailField = "email";
        private readonly IReadOnlyList<IFieldCheck> checks;
        private readonly Dictionary<string, string> columnMap;
        private readonly DataMap dataMap;
        private readonly Dictionary<string, int> headerIndexes;
        private readonly NormalizationPlan normalizationPlan;

        public ShopifyStoreRowMapper(ShopifyStoreCsv file, Dictionary<string, string> columnMap, IReadOnlyList<string> requiredFields)
        {
            this.columnMap = columnMap;
            headerIndexes = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int index = 0; index < file.Headers.Count; index++)
            {
                headerIndexes.Add(file.Headers[index], index);
            }

            List<FieldMapping> mappings = new List<FieldMapping>();
            List<string> keys = new List<string>(columnMap.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int keyIndex = 0; keyIndex < keys.Count; keyIndex++)
            {
                string logical = keys[keyIndex];
                int headerIndex = headerIndexes[columnMap[logical]];
                FieldMapping mapping = FieldMapping.Create("c" + headerIndex.ToString(CultureInfo.InvariantCulture), logical);
                if (Contains(requiredFields, logical))
                {
                    mapping = mapping.Required();
                }

                mappings.Add(mapping);
            }

            dataMap = DataMap.Create(mappings);
            normalizationPlan = BuildNormalizationPlan(columnMap);
            List<IFieldCheck> fieldChecks = new List<IFieldCheck>();
            for (int index = 0; index < requiredFields.Count; index++)
            {
                fieldChecks.Add(new RequiredCheck(requiredFields[index]));
            }

            if (columnMap.ContainsKey(EmailField))
            {
                fieldChecks.Add(new RegexCheck(EmailField, "^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$"));
            }

            if (columnMap.ContainsKey(CurrencyField))
            {
                fieldChecks.Add(new RegexCheck(CurrencyField, "^[A-Z]{3}$"));
            }

            if (columnMap.ContainsKey("orderDate"))
            {
                fieldChecks.Add(new RegexCheck("orderDate", "^\\d{4}-\\d{2}-\\d{2}"));
            }

            checks = fieldChecks.AsReadOnly();
        }

        public ShopifyStoreMappedRow Map(CsvRecord record)
        {
            Dictionary<string, string?> raw = BuildRawRow(record);
            List<IReadOnlyDictionary<string, string?>> rawRows = new List<IReadOnlyDictionary<string, string?>> { raw };
            IReadOnlyList<IReadOnlyDictionary<string, string?>> normalizedRows = DataQualityEngine.Normalize(rawRows, normalizationPlan);
            IReadOnlyDictionary<string, string?> normalized = normalizedRows[0];
            IReadOnlyList<QualityFinding> findings = DataQualityEngine.Check(normalizedRows, checks);
            if (findings.Count > 0)
            {
                QualityFinding finding = findings[0];
                string reason = ReasonForFinding(finding);
                return new ShopifyStoreMappedRow(false, normalized, reason, "Field '" + finding.Field + "' failed " + finding.RuleId + " with " + finding.Code + ".");
            }

            JsonObject source = BuildSourceJson(normalized);
            MapResult mapped = RecordMapper.Map(dataMap, source);
            if (!mapped.Success || mapped.Target == null)
            {
                string detail = "The DataMapper mapping failed.";
                if (mapped.Errors.Count > 0)
                {
                    detail = mapped.Errors[0].Message;
                }

                return new ShopifyStoreMappedRow(false, normalized, ShopifyStoreRejectionReasons.MappingFailed, detail);
            }

            Dictionary<string, string?> fields = BuildFields(mapped.Target, columnMap);
            return new ShopifyStoreMappedRow(true, fields, string.Empty, string.Empty);
        }

        private static Dictionary<string, string?> BuildFields(JsonObject target, Dictionary<string, string> map)
        {
            Dictionary<string, string?> fields = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (string logical in map.Keys)
            {
                string? value = ExtractText(target, logical);
                if (string.IsNullOrWhiteSpace(value))
                {
                    value = null;
                }

                fields.Add(logical, value);
            }

            return fields;
        }

        private static NormalizationPlan BuildNormalizationPlan(Dictionary<string, string> columnMap)
        {
            TrimNormalizer trim = new TrimNormalizer();
            WhitespaceCollapseNormalizer collapse = new WhitespaceCollapseNormalizer();
            CaseNormalizer lower = new CaseNormalizer(CaseMode.Lower);
            CaseNormalizer upper = new CaseNormalizer(CaseMode.Upper);
            HashSet<string> collapsed = new HashSet<string>(StringComparer.Ordinal)
            {
                "title", "vendor", "productType", "imageAlt", "firstName", "lastName",
                "address1", "address2", "city", "province", "country", "option1Name", "option1Value",
                "option2Name", "option2Value", "option3Name", "option3Value", "option4Name", "option4Value"
            };
            HashSet<string> lowerFields = new HashSet<string>(StringComparer.Ordinal) { EmailField, "handle", "marketingConsent" };
            Dictionary<string, IReadOnlyList<INormalizer>> plan = new Dictionary<string, IReadOnlyList<INormalizer>>(StringComparer.Ordinal);
            foreach (string field in columnMap.Keys)
            {
                plan.Add(field, BuildNormalizers(field, trim, collapse, lower, upper, collapsed, lowerFields));
            }

            return new NormalizationPlan(plan);
        }

        private static IReadOnlyList<INormalizer> BuildNormalizers(
            string field,
            TrimNormalizer trim,
            WhitespaceCollapseNormalizer collapse,
            CaseNormalizer lower,
            CaseNormalizer upper,
            HashSet<string> collapsed,
            HashSet<string> lowerFields)
        {
            List<INormalizer> normalizers = new List<INormalizer> { trim };
            if (collapsed.Contains(field))
            {
                normalizers.Add(collapse);
            }

            if (lowerFields.Contains(field))
            {
                normalizers.Add(lower);
            }

            if (string.Equals(field, CurrencyField, StringComparison.Ordinal))
            {
                normalizers.Add(upper);
            }

            return normalizers.AsReadOnly();
        }

        private Dictionary<string, string?> BuildRawRow(CsvRecord record)
        {
            Dictionary<string, string?> raw = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in columnMap)
            {
                int headerIndex = headerIndexes[pair.Value];
                string value = string.Empty;
                if (headerIndex < record.Cells.Count)
                {
                    value = record.Cells[headerIndex];
                }

                raw.Add(pair.Key, value);
            }

            return raw;
        }

        private JsonObject BuildSourceJson(IReadOnlyDictionary<string, string?> normalized)
        {
            JsonObject source = new JsonObject();
            foreach (KeyValuePair<string, string> pair in columnMap)
            {
                int headerIndex = headerIndexes[pair.Value];
                string? value;
                if (!normalized.TryGetValue(pair.Key, out value))
                {
                    value = null;
                }

                string sourceKey = "c" + headerIndex.ToString(CultureInfo.InvariantCulture);
                if (string.IsNullOrWhiteSpace(value))
                {
                    source[sourceKey] = null;
                }
                else
                {
                    source[sourceKey] = value;
                }
            }

            return source;
        }

        private static bool Contains(IReadOnlyList<string> values, string value)
        {
            for (int index = 0; index < values.Count; index++)
            {
                if (string.Equals(values[index], value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string? ExtractText(JsonObject target, string logical)
        {
            JsonNode? node;
            if (!target.TryGetPropertyValue(logical, out node) || node == null)
            {
                return null;
            }

            JsonValue? jsonValue = node as JsonValue;
            if (jsonValue == null)
            {
                return null;
            }

            string? text;
            if (jsonValue.TryGetValue<string>(out text))
            {
                return text;
            }

            return null;
        }

        private static string ReasonForFinding(QualityFinding finding)
        {
            if (string.Equals(finding.RuleId, "required", StringComparison.Ordinal))
            {
                return ShopifyStoreRejectionReasons.MissingField;
            }

            if (string.Equals(finding.Field, EmailField, StringComparison.Ordinal))
            {
                return ShopifyStoreRejectionReasons.InvalidEmail;
            }

            if (string.Equals(finding.Field, CurrencyField, StringComparison.Ordinal))
            {
                return ShopifyStoreRejectionReasons.InvalidCurrency;
            }

            if (string.Equals(finding.Field, "orderDate", StringComparison.Ordinal))
            {
                return ShopifyStoreRejectionReasons.InvalidOrderDate;
            }

            return ShopifyStoreRejectionReasons.InvalidFormat;
        }
    }
}
