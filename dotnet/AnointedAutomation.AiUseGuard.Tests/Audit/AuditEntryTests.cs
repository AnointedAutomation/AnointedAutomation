// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Audit
{
    public class AuditEntryTests
    {
        /// <summary>Proves a detection entry writes its keys in the fixed order and holds the hash, not a value.</summary>
        [Fact]
        public void Detection_ToJsonLine_HasTheFixedKeyOrder()
        {
            AuditEntry entry = new AuditEntry(
                TestGuards.Now,
                "call-1",
                RedactionCategory.Email,
                "email",
                9,
                15,
                "abcd");

            string json = entry.ToJsonLine();

            Assert.Equal(
                "{\"timestamp\":\"2026-01-01T00:00:00.0000000+00:00\",\"correlationId\":\"call-1\",\"kind\":\"detection\",\"category\":\"Email\",\"detectorId\":\"email\",\"start\":9,\"length\":15,\"valueHash\":\"abcd\"}",
                json);
            Assert.Equal(AuditEntryKind.Detection, entry.kind);
            Assert.False(entry.blocked.HasValue);
            Assert.Empty(entry.CategoryCounts);
        }

        /// <summary>Proves a summary entry sorts its category keys and states whether the call was blocked.</summary>
        [Fact]
        public void Summary_ToJsonLine_SortsTheCountsAndWritesBlocked()
        {
            Dictionary<RedactionCategory, int> counts = new Dictionary<RedactionCategory, int>
            {
                { RedactionCategory.Phone, 1 },
                { RedactionCategory.Email, 2 }
            };
            AuditEntry entry = new AuditEntry(TestGuards.Now, "call-1", counts, true);

            string json = entry.ToJsonLine();

            Assert.Equal(
                "{\"timestamp\":\"2026-01-01T00:00:00.0000000+00:00\",\"correlationId\":\"call-1\",\"kind\":\"summary\",\"blocked\":true,\"categoryCounts\":{\"Email\":2,\"Phone\":1}}",
                json);
            Assert.Equal(AuditEntryKind.Summary, entry.kind);
            Assert.Equal(2, entry.CategoryCounts[RedactionCategory.Email]);
            Assert.DoesNotContain("\"detectorId\"", json);
        }

        /// <summary>Proves a summary of a call that was not blocked leaves blocked out, as the spec asks.</summary>
        [Fact]
        public void Summary_NotBlocked_OmitsBlocked()
        {
            Dictionary<RedactionCategory, int> counts = new Dictionary<RedactionCategory, int> { { RedactionCategory.Email, 1 } };
            AuditEntry noState = new AuditEntry(TestGuards.Now, "call-1", counts, null);
            AuditEntry notBlocked = new AuditEntry(TestGuards.Now, "call-1", counts, false);

            Assert.Equal(
                "{\"timestamp\":\"2026-01-01T00:00:00.0000000+00:00\",\"correlationId\":\"call-1\",\"kind\":\"summary\",\"categoryCounts\":{\"Email\":1}}",
                noState.ToJsonLine());
            Assert.Equal(noState.ToJsonLine(), notBlocked.ToJsonLine());
            Assert.Null(noState.blocked);
            Assert.Null(notBlocked.blocked);
        }

        /// <summary>Proves a detection entry rejects every invalid field, so a broken entry never reaches a sink.</summary>
        [Fact]
        public void Constructor_Detection_RejectsInvalidFields()
        {
            Assert.Throws<ArgumentException>(() => new AuditEntry(TestGuards.Now, " ", RedactionCategory.Email, "email", 0, 1, "abc"));
            Assert.Throws<ArgumentException>(() => new AuditEntry(TestGuards.Now, "call-1", RedactionCategory.None, "email", 0, 1, "abc"));
            Assert.Throws<ArgumentException>(() => new AuditEntry(TestGuards.Now, "call-1", RedactionCategory.Email, " ", 0, 1, "abc"));
            Assert.Throws<ArgumentException>(() => new AuditEntry(TestGuards.Now, "call-1", RedactionCategory.Email, "email", -1, 1, "abc"));
            Assert.Throws<ArgumentException>(() => new AuditEntry(TestGuards.Now, "call-1", RedactionCategory.Email, "email", 0, 0, "abc"));
            Assert.Throws<ArgumentException>(() => new AuditEntry(TestGuards.Now, "call-1", RedactionCategory.Email, "email", 0, 1, " "));
        }

        /// <summary>Proves a summary entry rejects a missing id, null counts, an undetermined count key and a negative count.</summary>
        [Fact]
        public void Constructor_Summary_RejectsInvalidCounts()
        {
            Assert.Throws<ArgumentException>(() => new AuditEntry(TestGuards.Now, " ", new Dictionary<RedactionCategory, int>(), false));
            Assert.Throws<ArgumentException>(() => new AuditEntry(TestGuards.Now, "call-1", null!, false));
            Assert.Throws<ArgumentException>(() => new AuditEntry(
                TestGuards.Now, "call-1", new Dictionary<RedactionCategory, int> { { RedactionCategory.None, 1 } }, false));
            Assert.Throws<ArgumentException>(() => new AuditEntry(
                TestGuards.Now, "call-1", new Dictionary<RedactionCategory, int> { { RedactionCategory.Email, -1 } }, false));
        }
    }
}
