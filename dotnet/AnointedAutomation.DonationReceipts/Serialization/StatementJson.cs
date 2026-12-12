// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json;

namespace AnointedAutomation.DonationReceipts.Serialization
{
    /// <summary>
    /// The one serializer setting for a year-end statement: the same camelCase, two-space, line-feed form the receipt
    /// uses, so the two documents read the same way and the same statement always serializes to the same bytes.
    /// </summary>
    /// <remarks>The encoder is relaxed for the reason <see cref="ReceiptJson"/> gives: the npm package must write the
    /// same bytes for the same statement.</remarks>
    internal static class StatementJson
    {
        internal static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            NewLine = "\n",
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
        };

        /// <summary>Serializes one statement with <see cref="Options"/>.</summary>
        /// <param name="statement">The statement to serialize.</param>
        /// <returns>The JSON text.</returns>
        internal static string Serialize(YearEndStatement statement)
        {
            return JsonSerializer.Serialize(statement, Options);
        }
    }
}
