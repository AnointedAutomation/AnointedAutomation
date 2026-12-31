// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.OpenData.Socrata
{
    /// <summary>One keyset page request against a public Socrata dataset, ordered by (<paramref name="WatermarkField"/>, :id).</summary>
    /// <param name="DomainBase">The portal base, an absolute https URI such as https://data.example.gov.</param>
    /// <param name="DatasetId">The four-by-four dataset id, such as abcd-1234.</param>
    /// <param name="WatermarkField">The field the pages are ordered by.</param>
    /// <param name="WatermarkValue">The last seen watermark value, or null to start from the beginning.</param>
    /// <param name="WatermarkRowId">The last seen :id, set exactly when <paramref name="WatermarkValue"/> is set.</param>
    /// <param name="WhereClause">An extra SoQL filter, or null.</param>
    /// <param name="Limit">Rows per page, 1 to 50000.</param>
    public sealed record SocrataQuery(Uri DomainBase, string DatasetId, string WatermarkField, string? WatermarkValue, string? WatermarkRowId, string? WhereClause, int Limit)
    {
        /// <summary>The largest page size Socrata accepts.</summary>
        public const int MaxLimit = 50000;

        private static readonly Regex DatasetIdPattern = new Regex("^[a-z0-9]{4}-[a-z0-9]{4}$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        private static readonly Regex FieldPattern = new Regex("^[a-z_][a-z0-9_]*$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        /// <summary>Builds the relative resource URL with the keyset filter, order and limit. Does not validate.</summary>
        /// <returns>The URL-encoded relative URL.</returns>
        public string BuildRelativeUrl()
        {
            List<string> filters = new List<string>();
            if (WatermarkValue != null && WatermarkRowId != null)
            {
                string value = Quote(WatermarkValue);
                string rowId = Quote(WatermarkRowId);
                filters.Add($"({WatermarkField} > {value}) OR ({WatermarkField} = {value} AND :id > {rowId})");
            }
            if (WhereClause != null)
            {
                filters.Add(WhereClause);
            }

            string url = $"/resource/{DatasetId}.json?$select={Uri.EscapeDataString(":id,*")}";
            if (filters.Count == 1)
            {
                url += "&$where=" + Uri.EscapeDataString(filters[0]);
            }
            else if (filters.Count == 2)
            {
                url += "&$where=" + Uri.EscapeDataString($"({filters[0]}) AND ({filters[1]})");
            }

            url += "&$order=" + Uri.EscapeDataString($"{WatermarkField} ASC, :id ASC");
            url += "&$limit=" + Limit.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return url;
        }

        /// <summary>Wraps a value as a SoQL string literal, doubling single quotes.</summary>
        /// <param name="value">The raw value.</param>
        /// <returns>The quoted literal.</returns>
        public static string Quote(string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";
        }

        /// <summary>Checks every field.</summary>
        /// <exception cref="ArgumentException">A field is missing or malformed, or only half the watermark is set.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><see cref="Limit"/> is outside 1 to 50000.</exception>
        public void Validate()
        {
            ValidateDomain(DomainBase);
            ValidateDatasetId(DatasetId);
            if (WatermarkField == null || !FieldPattern.IsMatch(WatermarkField))
            {
                throw new ArgumentException("The watermark field must match ^[a-z_][a-z0-9_]*$.", nameof(WatermarkField));
            }
            ValidateLimit(Limit);
            if ((WatermarkValue == null) != (WatermarkRowId == null))
            {
                throw new ArgumentException("The watermark value and row id must both be set or both be null.", nameof(WatermarkRowId));
            }
        }

        /// <summary>Rejects a dataset id that is not in the four-by-four form.</summary>
        /// <param name="datasetId">The dataset id.</param>
        internal static void ValidateDatasetId(string datasetId)
        {
            if (datasetId == null || !DatasetIdPattern.IsMatch(datasetId))
            {
                throw new ArgumentException("The dataset id must match ^[a-z0-9]{4}-[a-z0-9]{4}$.", nameof(DatasetId));
            }
        }

        /// <summary>Rejects a domain that is not an absolute https address.</summary>
        /// <param name="domainBase">The domain address.</param>
        internal static void ValidateDomain(Uri domainBase)
        {
            if (domainBase == null || !domainBase.IsAbsoluteUri || !string.Equals(domainBase.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
            {
                throw new ArgumentException("The domain base must be an absolute https URI.", nameof(DomainBase));
            }
        }

        /// <summary>Rejects a page limit outside the allowed range.</summary>
        /// <param name="limit">The limit.</param>
        internal static void ValidateLimit(int limit)
        {
            if (limit < 1 || limit > MaxLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(Limit), limit, "The limit must be 1 to 50000.");
            }
        }
    }
}
