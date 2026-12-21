// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>Validates the shape of one parsed JSON-LD block.</summary>
    internal static class JsonLdBlock
    {
        private const string GraphKey = "@graph";

        /// <summary>True when the block is an object with a context and type, or an array of typed objects sharing a context.</summary>
        /// <param name="root">The parsed block.</param>
        /// <returns>Whether the block has the required JSON-LD members.</returns>
        internal static bool IsValid(JsonElement root)
        {
            if (root.ValueKind == JsonValueKind.Array)
            {
                return IsValidArray(root);
            }
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }
            bool hasContext = root.TryGetProperty("@context", out _) || root.TryGetProperty(GraphKey, out _);
            bool hasType = root.TryGetProperty("@type", out _) || root.TryGetProperty(GraphKey, out _);
            return hasContext && hasType;
        }

        private static bool IsValidArray(JsonElement root)
        {
            bool any = false;
            bool context = false;
            foreach (JsonElement item in root.EnumerateArray())
            {
                any = true;
                if (item.ValueKind != JsonValueKind.Object
                    || (!item.TryGetProperty("@type", out _) && !item.TryGetProperty(GraphKey, out _)))
                {
                    return false;
                }
                if (item.TryGetProperty("@context", out _) || item.TryGetProperty(GraphKey, out _))
                {
                    context = true;
                }
            }
            return any && context;
        }
    }
}
