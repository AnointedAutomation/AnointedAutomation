// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Google.Apis.Services;
using AnointedAutomation.ETL;

namespace AnointedAutomation.ETL
{
    /// <summary>Writes mapped rows to a Google Sheets spreadsheet.</summary>
    public class SheetsTargetAdapter : ITargetAdapter
    {
        private readonly string? _range;
        private readonly SheetsService _service;
        private readonly string _spreadsheetId;

        /// <summary>Gets the provider capabilities for Google Sheets.</summary>
        public ProviderCapabilities Capabilities => new ProviderCapabilities(
            canRead: false,
            canUpsert: true,
            canWrite: true,
            canReadBack: true,
            supportsTransactions: false);

        /// <summary>Gets the provider name.</summary>
        public string Name => "GoogleSheets";

        /// <summary>Initializes a new instance of the <see cref="SheetsTargetAdapter"/> class.</summary>
        /// <param name="spreadsheetId">The Google Sheets spreadsheet ID.</param>
        /// <param name="range">The A1-notation range to write (e.g. "Sheet1!A1:Z100").</param>
        /// <param name="service">The SheetsService instance.</param>
        public SheetsTargetAdapter(string spreadsheetId, string? range, SheetsService service)
        {
            _service = service;
            _spreadsheetId = spreadsheetId;
            _range = range;
        }

        /// <summary>Discovers the schema from the Google Sheets spreadsheet.</summary>
        public async Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
        {
            var spreadsheet = await _service.Spreadsheets.Get(_spreadsheetId).ExecuteAsync(cancellationToken);

            var sheet = spreadsheet.Sheets.FirstOrDefault(s => !string.IsNullOrEmpty(s.Properties?.Title) && string.Equals(s.Properties.Title, GetSheetName(_range), StringComparison.Ordinal));
            if (sheet == null)
            {
                throw new InvalidOperationException("Google Sheets: no sheet found with the specified range.");
            }

            var range = sheet.Properties.Title;
            var values = await _service.Spreadsheets.Values.Get(_spreadsheetId, range).ExecuteAsync(cancellationToken);

            if (values.Values == null || values.Values.Count == 0)
            {
                return new DataSchema("GoogleSheets", new List<FieldSchema>());
            }

            var headerRow = values.Values[0];
            var fields = new List<FieldSchema>();
            for (int i = 0; i < headerRow.Count; i++)
            {
                var headerName = headerRow[i]?.ToString() ?? throw new InvalidOperationException("Google Sheets header value cannot be null; explicit handling required for missing values.");
                fields.Add(new FieldSchema(headerName, FieldType.String, false, null));
            }

            return new DataSchema("GoogleSheets", fields);
        }

        private static string? GetSheetName(string? range)
        {
            if (string.IsNullOrEmpty(range)) return null;
            var exclaimIdx = range.IndexOf('!');
            if (exclaimIdx >= 0)
            {
                return range.Substring(0, exclaimIdx);
            }
            return null;
        }

        /// <summary>Checks whether a target key exists (for idempotency/readback).</summary>
        public async Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(_range))
            {
                throw new InvalidOperationException("Google Sheets: range must be explicitly specified for key lookup.");
            }

            var values = await _service.Spreadsheets.Values.Get(_spreadsheetId, _range).ExecuteAsync(cancellationToken);

            if (values.Values == null || values.Values.Count < 2) return null;

            // Search for the target key in the first column (skip header row)
            for (int row = 1; row < values.Values.Count; row++)
            {
                if (row < values.Values.Count && 0 < values.Values[row].Count)
                {
                    var keyValue = values.Values[row][0]?.ToString();
                    if (keyValue != null && string.Equals(keyValue, targetKey, StringComparison.Ordinal))
                    {
                        // Return the existing record
                        var data = new JsonObject();
                        for (int i = 0; i < values.Values[row].Count; i++)
                        {
                            if (values.Values[row][i] == null)
                            {
                                throw new InvalidOperationException("Google Sheets cell value cannot be null; explicit handling required for missing values.");
                            }
                            data[i] = values.Values[row][i].ToString();
                        }
                        return data;
                    }
                }
            }

            return null;
        }

        /// <summary>Writes a row by target key using explicit mode.</summary>
        public async Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(_range))
            {
                throw new InvalidOperationException("Google Sheets: range must be explicitly specified for write.");
            }

            // Read existing values
            var existing = await _service.Spreadsheets.Values.Get(_spreadsheetId, _range).ExecuteAsync(cancellationToken);

            // Find the row to write to based on targetKey
            int rowIndex = -1;
            for (int i = 1; i < existing.Values.Count; i++)
            {
                if (i < existing.Values.Count && 0 < existing.Values[i].Count)
                {
                    var keyCell = existing.Values[i][0];
                    if (keyCell != null && existing.Values[i][0].ToString() == targetKey)
                    {
                        rowIndex = i;
                        break;
                    }
                }
            }

            // Build the row data from the JsonObject
            var cellValues = new List<string>();
            foreach (var kvp in row)
            {
                if (kvp.Value == null)
                {
                    throw new InvalidOperationException("Target row value cannot be null; explicit handling required for missing values.");
                }
                cellValues.Add(kvp.Value.ToString());
            }

            if (rowIndex >= 0)
            {
                // Update existing row
                existing.Values[rowIndex] = cellValues;
            }
            else
            {
                // Append new row
                existing.Values.Add(cellValues);
            }

            // Write back to Google Sheets
            var valueRange = new ValueRange
            {
                Values = new List<List<object>> { cellValues.Cast<object>().ToList() }
            };

            _service.Spreadsheets.Values.Update(valueRange, _spreadsheetId, _range).ExecuteAsync(cancellationToken);

            return new WriteReceipt(WriteStatus.Applied, $"Row {(rowIndex >= 0 ? "updated" : "added")} for key {targetKey}");
        }
    }
}