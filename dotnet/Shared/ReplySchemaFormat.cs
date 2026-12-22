// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json.Nodes;
using AnointedAutomation.Concepts.Reasoning.Language;

#if AA_GEMINI
namespace AnointedAutomation.Concepts.Gemini
#else
namespace AnointedAutomation.Concepts.OpenAI
#endif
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
}
