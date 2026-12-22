// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Linq;
using System.Text.Json.Nodes;

#if AA_ANTHROPIC
namespace AnointedAutomation.Concepts.Anthropic
#elif AA_GEMINI
namespace AnointedAutomation.Concepts.Gemini
#else
namespace AnointedAutomation.Concepts.OpenAI
#endif
{
    internal static partial class ReplySchemaFormat
    {
        private static void Strip(JsonNode node)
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
