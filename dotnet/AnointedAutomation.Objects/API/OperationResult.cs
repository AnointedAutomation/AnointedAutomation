// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
namespace AnointedAutomation.Objects.Common
{
    /// <summary>
    /// Shared success/error envelope for an operation that either succeeds or fails with a
    /// human-readable reason. Collapses the many one-off {Success, Error} response DTOs
    /// (e.g. CartSyncErrorResponse, AdsErrorResponse, ShopifyReturnActionResult) into one type.
    /// Property names are kept PascalCase; a consuming API's serialization convention decides the
    /// wire casing (value-typed Success -&gt; camelCase, reference-typed Error -&gt; PascalCase).
    /// </summary>
    public class OperationResult
    {
        /// <summary>A human-readable failure reason, or null on success.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string? Error { get; set; }

        /// <summary>Whether the operation succeeded.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public bool Success { get; set; }

        /// <summary>A failed result carrying the reason.</summary>
        public static OperationResult Fail(string error) => new OperationResult { Success = false, Error = error };

        /// <summary>A successful result.</summary>
        public static OperationResult Ok() => new OperationResult { Success = true };
    }
}
