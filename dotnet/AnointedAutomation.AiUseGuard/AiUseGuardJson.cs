// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// The JSON settings of the package, built once. The model types write their properties by hand in a fixed order
    /// with <see cref="Utf8JsonWriter"/> and no indentation, so the same result always gives the same bytes.
    /// </summary>
    internal static class AiUseGuardJson
    {
        /// <summary>The writer settings every model type uses: no indentation.</summary>
        internal static readonly JsonWriterOptions WriterOptions = new JsonWriterOptions { Indented = false };
    }
}
