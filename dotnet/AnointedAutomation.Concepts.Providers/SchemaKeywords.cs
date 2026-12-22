// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Linq;
using System.Text.Json.Nodes;

namespace AnointedAutomation.Concepts.Providers
{
    internal static partial class ReplySchemaFormat
    {
        internal static void Strip(JsonNode node)
        {
            JsonObject? obj = node as JsonObject;
            if (obj != null)
            {
                foreach (string keyword in UnsupportedKeywords)
                {
                    obj.Remove(keyword);
                }

                foreach (JsonNode child in obj.Select(p => p.Value).OfType<JsonNode>().ToList())
                {
                    Strip(child);
                }

                return;
            }

            JsonArray? array = node as JsonArray;
            if (array != null)
            {
                foreach (JsonNode child in array.OfType<JsonNode>().ToList())
                {
                    Strip(child);
                }
            }
        }
    }
}
