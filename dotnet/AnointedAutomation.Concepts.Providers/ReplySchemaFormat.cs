// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json.Nodes;
using System.Linq;
using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.Concepts.Providers
{
    /// <summary>
    /// Turns the core <see cref="PromptComposer.ReplySchema"/> into the JSON schema sent as the structured output
    /// format. Structured outputs do not accept numeric or string length bounds, so those keywords are removed here;
    /// the core <see cref="InterpretationParser"/> still enforces them on the reply.
    /// </summary>
    internal static partial class ReplySchemaFormat
    {
        internal static readonly string[] UnsupportedKeywords = { "minimum", "maximum", "minLength" };

        internal static string Create()
        {
            return Create(PromptComposer.ReplySchema);
        }

        internal static string Create(string replySchema)
        {
            if (string.IsNullOrWhiteSpace(replySchema))
            {
                throw new System.ArgumentException("The reply schema is empty.", nameof(replySchema));
            }

            JsonNode parsed = JsonNode.Parse(replySchema)
                ?? throw new System.ArgumentException("The reply schema is JSON null, not an object.", nameof(replySchema));
            JsonObject root = parsed.AsObject();
            Strip(root);
            return root.ToJsonString();
        }
    }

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
