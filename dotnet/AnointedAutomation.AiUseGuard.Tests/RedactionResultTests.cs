// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>Proves the issue's result shape: a masked text, the detections, a token map and a blocked outcome.</summary>
    public class RedactionResultTests
    {
        /// <summary>Proves two equal masked results give the same bytes, so a report or a test can compare them.</summary>
        [Fact]
        public void ToJson_SameResultTwice_IsByteIdentical()
        {
            Detection[] detections = new Detection[] { new Detection("email", "pii.email", 0, 12, 0.95, 3) };

            RedactionResult first = RedactionResult.Masked(
                "[EMAIL_1] wrote to us.",
                detections,
                new Dictionary<string, string>(StringComparer.Ordinal) { { "[EMAIL_1]", "a@b.org" } });
            RedactionResult second = RedactionResult.Masked(
                "[EMAIL_1] wrote to us.",
                detections,
                new Dictionary<string, string>(StringComparer.Ordinal) { { "[EMAIL_1]", "a@b.org" } });

            Assert.Equal(first.ToJson(), second.ToJson());
        }

        /// <summary>Proves the JSON holds the fixed keys of the issue's model and not the original value.</summary>
        [Fact]
        public void ToJson_WithTokenMap_DoesNotContainOriginalValue()
        {
            Detection[] detections = new Detection[] { new Detection("email", "pii.email", 0, 7, 0.95, 3) };
            Dictionary<string, string> tokenMap = new Dictionary<string, string>(StringComparer.Ordinal);
            tokenMap.Add("[EMAIL_1]", "a@b.org");

            RedactionResult result = RedactionResult.Masked("[EMAIL_1]", detections, tokenMap);
            string json = result.ToJson();

            Assert.DoesNotContain("a@b.org", json);
            Assert.StartsWith("{\"maskedText\":\"[EMAIL_1]\"", json);
            Assert.Contains("\"isBlocked\":false", json);
            Assert.Contains("\"blockedCategory\":null", json);
            Assert.Contains("\"detections\":[{\"category\":\"email\",\"detectorId\":\"pii.email\"", json);
        }

        /// <summary>Proves a blocked result has no masked text and names the category that refused the prompt.</summary>
        [Fact]
        public void Blocked_HasNullMaskedTextAndCategory()
        {
            RedactionResult result = RedactionResult.Blocked(
                "x",
                new Detection[] { new Detection("pastoral-care", "pii.pastoral-care", 0, 4, 0.9, 9) });

            Assert.Null(result.MaskedText);
            Assert.Equal("x", result.BlockedCategory);
            Assert.True(result.IsBlocked);
            Assert.Single(result.Detections);
            Assert.Contains("\"maskedText\":null", result.ToJson());
            Assert.Contains("\"blockedCategory\":\"x\"", result.ToJson());
        }
    }
}
