// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnointedAutomation.DonationReceipts.Serialization
{
    /// <summary>
    /// The one serializer setting for a receipt: camelCase names, two-space indentation with a line feed, enums as
    /// camelCase strings and dates as <c>yyyy-MM-dd</c>. Because the setting is fixed, the same receipt always
    /// serializes to the same bytes.
    /// </summary>
    internal static class ReceiptJson
    {
        internal static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            NewLine = "\n",
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
        };

        /// <summary>Serializes one receipt with <see cref="Options"/>.</summary>
        /// <param name="receipt">The receipt to serialize.</param>
        /// <returns>The JSON text.</returns>
        internal static string Serialize(Receipt receipt)
        {
            return JsonSerializer.Serialize(receipt, Options);
        }

        /// <summary>Serializes one year-end statement with the same <see cref="Options"/> as a receipt.</summary>
        /// <param name="statement">The statement to serialize.</param>
        /// <returns>The JSON text.</returns>
        internal static string Serialize(YearEndStatement statement)
        {
            return JsonSerializer.Serialize(statement, Options);
        }
    }
}
