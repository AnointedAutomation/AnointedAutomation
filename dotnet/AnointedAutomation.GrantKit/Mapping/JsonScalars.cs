// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Mapping
{
    internal static class JsonScalars
    {
        /// <summary>The text a filter compares: the decoded string value, or the raw number or boolean text.</summary>
        /// <param name="element">The element.</param>
        /// <returns>The text, or null for an object, an array or null.</returns>
        internal static string? StringForm(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                return element.GetString();
            }
            if (element.ValueKind == JsonValueKind.Number
                || element.ValueKind == JsonValueKind.True
                || element.ValueKind == JsonValueKind.False)
            {
                return element.GetRawText();
            }

            return null;
        }
    }
}
