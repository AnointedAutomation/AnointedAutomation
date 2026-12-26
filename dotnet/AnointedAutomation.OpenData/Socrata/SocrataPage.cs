// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.OpenData.Socrata
{
    /// <summary>One page of rows and the keyset watermark to resume after it.</summary>
    /// <param name="Rows">The rows, as detached copies.</param>
    /// <param name="LastWatermarkValue">The watermark field of the last row, or null for an empty page or a missing field.</param>
    /// <param name="LastRowId">The :id of the last row, or null for an empty page.</param>
    public sealed record SocrataPage(IReadOnlyList<JsonElement> Rows, string? LastWatermarkValue, string? LastRowId);
}
