// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Concepts.Providers;
using System;
using Xunit;

#if AA_ANTHROPIC
namespace AnointedAutomation.Concepts.Anthropic.Tests
#else
namespace AnointedAutomation.Concepts.Gemini.Tests
#endif
{
#if AA_ANTHROPIC
    public partial class AnthropicLanguageModelTests
#else
    public partial class GeminiLanguageModelTests
#endif
    {
        [Fact]
        public void RetryAfter_ReadsDeltaAndDate_AndNeverGoesNegative()
        {
            DateTimeOffset now = new DateTimeOffset(2026, 11, 12, 12, 0, 0, TimeSpan.Zero);

            Assert.Null(RetryAfterRecorder.Read(null, now));
            Assert.Equal(TimeSpan.FromSeconds(7), RetryAfterRecorder.Read(new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(7)), now));
            Assert.Equal(TimeSpan.FromSeconds(5), RetryAfterRecorder.Read(new System.Net.Http.Headers.RetryConditionHeaderValue(now.AddSeconds(5)), now));
            Assert.Equal(TimeSpan.Zero, RetryAfterRecorder.Read(new System.Net.Http.Headers.RetryConditionHeaderValue(now.AddSeconds(-5)), now));
        }
    }
}
