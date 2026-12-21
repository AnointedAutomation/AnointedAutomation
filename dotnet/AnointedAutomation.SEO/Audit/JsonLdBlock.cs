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
                bool any = false;
                bool context = false;
                foreach (JsonElement item in root.EnumerateArray())
                {
                    any = true;
                    if (!IsValidArrayItem(item))
                    {
                        return false;
                    }
                    if (HasContextOrGraph(item))
                    {
                        context = true;
                    }
                }
                return any && context;
            }
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }
            return HasContextOrGraph(root) && HasTypeOrGraph(root);
        }

        private static bool HasContextOrGraph(JsonElement item)
        {
            return item.TryGetProperty("@context", out _) || item.TryGetProperty(GraphKey, out _);
        }

        private static bool HasTypeOrGraph(JsonElement item)
        {
            return item.TryGetProperty("@type", out _) || item.TryGetProperty(GraphKey, out _);
        }

        private static bool IsValidArrayItem(JsonElement item)
        {
            return item.ValueKind == JsonValueKind.Object && HasTypeOrGraph(item);
        }
    }
}
