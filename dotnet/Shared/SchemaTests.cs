// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using Xunit;

#if AA_GEMINI
namespace AnointedAutomation.Concepts.Gemini.Tests
#else
namespace AnointedAutomation.Concepts.OpenAI.Tests
#endif
{
#if AA_GEMINI
    public partial class GeminiLanguageModelTests
#else
    public partial class OpenAILanguageModelTests
#endif
    {
        /// <summary>
        /// Proves the sent core schema keeps the structural keywords and drops only the unsupported bounds.
        /// </summary>
        [Fact]
        public void ReplySchema_DropsOnlyUnsupportedKeywords()
        {
            string schema = ReplySchemaFormat.Create();
            using (JsonDocument parsed = JsonDocument.Parse(schema))
            {
                JsonElement root = parsed.RootElement;
                foreach (string keyword in ReplySchemaFormat.UnsupportedKeywords)
                {
                    Assert.DoesNotContain("\"" + keyword + "\"", schema, StringComparison.Ordinal);
                }

                Assert.Equal("object", root.GetProperty("type").GetString());
                Assert.False(root.GetProperty("additionalProperties").GetBoolean());
                Assert.Equal(7, root.GetProperty("required").GetArrayLength());
                Assert.True(root.TryGetProperty("$defs", out JsonElement _));
            }
        }
    }
}
