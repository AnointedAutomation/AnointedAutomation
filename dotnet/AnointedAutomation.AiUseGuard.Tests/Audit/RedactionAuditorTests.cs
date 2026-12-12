// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Audit
{
    public class RedactionAuditorTests
    {
        private const string Fixture = "Dr. Anna Hale at 12 Chapel Lane, SSN 123-45-6789, phone 555-234-5678, mail anna@example.org.";

        /// <summary>
        /// One positive fixture of each built-in detector: the texts the detector tests above prove are found, so the
        /// no-leak test runs every detector's own data through the engine and the auditor.
        /// </summary>
        private static readonly string[] DetectorPositiveTexts = new string[]
        {
            "Write to mary@example.org today.",
            "Call (555) 234-5678.",
            "SSN 123-45-6789.",
            "Pastor Anna Hale prayed.",
            "She lives at 12 Chapel Lane, Brookfield, IL 60513 today.",
            "The prayer request followed the confession.",
            "The confession was part of a counseling session."
        };

        /// <summary>
        /// Proves every detector's positive fixture, run through the engine and the auditor, writes a log that holds no
        /// masked value and reaches every built-in detector, so no detector's values reach the log by a path of its own.
        /// </summary>
        [Fact]
        public async Task RecordAsync_EveryDetectorPositiveFixture_LogContainsNoOriginalValue()
        {
            HashSet<string> detectors = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < DetectorPositiveTexts.Length; i++)
            {
                string text = DetectorPositiveTexts[i];
                RedactionResult result = new PromptRedactor(TestGuards.Default()).Redact(text);
                Assert.NotEmpty(result.Detections);

                string log = await WriteLogAsync(text, TestGuards.AuditKey, "call-p" + i);
                for (int m = 0; m < result.Detections.Count; m++)
                {
                    detectors.Add(result.Detections[m].DetectorId);
                    Assert.DoesNotContain(result.Detections[m].Value, log);
                }

                Assert.Contains("\"valueHash\":", log);
                Assert.Contains("\"kind\":\"summary\"", log);
                Assert.Contains("\"correlationId\":\"call-p" + i + "\"", log);
            }

            IReadOnlyList<IDetector> all = BuiltInDetectors.All();
            for (int i = 0; i < all.Count; i++)
            {
                Assert.Contains(all[i].Id, detectors);
            }
        }

        /// <summary>Proves the same text, key and clock give byte-identical JSON Lines.</summary>
        [Fact]
        public async Task RecordAsync_SameInputKeyClock_ByteIdenticalOutput()
        {
            string first = await WriteLogAsync(Fixture, TestGuards.AuditKey, "call-1");
            string second = await WriteLogAsync(Fixture, TestGuards.AuditKey, "call-1");

            Assert.Equal(first, second);
            Assert.NotEqual(string.Empty, first);
        }

        /// <summary>Proves a different key gives a different hash for the same value and the same span.</summary>
        [Fact]
        public async Task RecordAsync_DifferentKey_DifferentHash()
        {
            byte[] otherKey = new byte[32];
            for (int i = 0; i < otherKey.Length; i++)
            {
                otherKey[i] = 0x5a;
            }

            InMemoryAuditSink one = new InMemoryAuditSink();
            InMemoryAuditSink two = new InMemoryAuditSink();
            await RecordAsync(one, TestGuards.AuditKey);
            await RecordAsync(two, otherKey);

            Assert.Equal(one.Entries[0].start, two.Entries[0].start);
            Assert.NotEqual(one.Entries[0].ValueHash, two.Entries[0].ValueHash);
        }

        /// <summary>Proves a key shorter than 32 bytes is refused, so the hash cannot rest on a weak key.</summary>
        [Fact]
        public void Constructor_ShortKey_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new RedactionAuditor(new InMemoryAuditSink(), new byte[31], new FixedTimeProvider()));

            Assert.StartsWith("The audit HMAC key must be at least 32 bytes.", error.Message, StringComparison.Ordinal);
            Assert.Equal("hmacKey", error.ParamName);
        }

        /// <summary>Proves a missing key is refused, because there is no default key.</summary>
        [Fact]
        public void Constructor_NullKey_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => new RedactionAuditor(new InMemoryAuditSink(), null!, new FixedTimeProvider()));
        }

        /// <summary>Proves a missing sink or clock is refused instead of falling back to a silent default.</summary>
        [Fact]
        public void Constructor_NullSinkOrClock_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new RedactionAuditor(null!, TestGuards.AuditKey, new FixedTimeProvider()));
            Assert.Throws<ArgumentNullException>(() => new RedactionAuditor(new InMemoryAuditSink(), TestGuards.AuditKey, null!));
        }

        /// <summary>Proves a blank correlation id is refused, so no entry is written without its call.</summary>
        [Fact]
        public async Task RecordAsync_EmptyCorrelationId_ThrowsArgumentException()
        {
            InMemoryAuditSink sink = new InMemoryAuditSink();
            RedactionAuditor auditor = new RedactionAuditor(sink, TestGuards.AuditKey, new FixedTimeProvider());
            RedactionResult result = new PromptRedactor(TestGuards.Default()).Redact(Fixture);

            await Assert.ThrowsAsync<ArgumentException>(
                () => auditor.RecordAsync(result, Fixture, " ", CancellationToken.None));
            Assert.Empty(sink.Entries);
        }

        /// <summary>Proves two masked values become two detection entries and one summary whose counts match them.</summary>
        [Fact]
        public async Task RecordAsync_TwoDetections_WritesTwoDetectionEntriesAndOneSummary()
        {
            InMemoryAuditSink sink = new InMemoryAuditSink();
            string text = "Mail a@b.com or call 555-234-5678.";

            await RecordAsync(sink, text, "call-7");

            Assert.Equal(3, sink.Entries.Count);
            Assert.Equal(AuditEntryKind.Detection, sink.Entries[0].kind);
            Assert.Equal(AuditEntryKind.Detection, sink.Entries[1].kind);
            Assert.Equal(AuditEntryKind.Summary, sink.Entries[2].kind);
            Assert.Equal(1, sink.Entries[2].CategoryCounts[RedactionCategory.Email]);
            Assert.Equal(1, sink.Entries[2].CategoryCounts[RedactionCategory.Phone]);
            Assert.Equal(2, sink.Entries[2].CategoryCounts.Count);
            Assert.Equal("call-7", sink.Entries[2].CorrelationId);
        }

        /// <summary>Proves a prompt with nothing to mask still writes its summary, so the log shows the guard ran.</summary>
        [Fact]
        public async Task RecordAsync_NoMatch_WritesOnlyTheSummary()
        {
            InMemoryAuditSink sink = new InMemoryAuditSink();

            await RecordAsync(sink, "Grace Church meets on Sunday.", "call-8");

            Assert.Single(sink.Entries);
            Assert.Equal(AuditEntryKind.Summary, sink.Entries[0].kind);
            Assert.Empty(sink.Entries[0].CategoryCounts);
            Assert.Null(sink.Entries[0].blocked);
        }

        /// <summary>Proves a call that was not blocked writes no blocked key, so only a refusal states one.</summary>
        [Fact]
        public async Task RecordAsync_NotBlocked_SummaryHasNoBlockedKey()
        {
            string log = await WriteLogAsync(Fixture, TestGuards.AuditKey, "call-15");

            Assert.DoesNotContain("\"blocked\"", log);
        }

        /// <summary>Proves every entry of one call carries one clock reading, taken once.</summary>
        [Fact]
        public async Task RecordAsync_OneCall_OneTimestamp()
        {
            InMemoryAuditSink sink = new InMemoryAuditSink();

            await RecordAsync(sink, "Mail a@b.com or call 555-234-5678.", "call-9");

            for (int i = 0; i < sink.Entries.Count; i++)
            {
                Assert.Equal(TestGuards.Now, sink.Entries[i].timestamp);
            }
        }

        /// <summary>Proves the hash is HMAC-SHA256 as 64 lower-case hex characters and never names the value.</summary>
        [Fact]
        public async Task RecordAsync_Hash_IsLowercaseHexOfTheValue()
        {
            InMemoryAuditSink sink = new InMemoryAuditSink();

            await RecordAsync(sink, Fixture, "call-10");

            string hash = sink.Entries[0].ValueHash;
            Assert.Equal(64, hash.Length);
            Assert.Equal(hash.ToLowerInvariant(), hash);
            Assert.DoesNotContain("Anna Hale", hash);
        }

        /// <summary>Proves the auditor keeps its own copy of the key, so a caller can clear the array it passed.</summary>
        [Fact]
        public async Task Constructor_CopiesTheKey()
        {
            byte[] key = new byte[32];
            byte[] zeroKey = new byte[32];
            InMemoryAuditSink sink = new InMemoryAuditSink();
            RedactionAuditor auditor = new RedactionAuditor(sink, key, new FixedTimeProvider());
            RedactionResult result = new PromptRedactor(TestGuards.Default()).Redact(Fixture);
            for (int i = 0; i < key.Length; i++)
            {
                key[i] = 0x5a;
            }

            await auditor.RecordAsync(result, Fixture, "call-11", CancellationToken.None);

            InMemoryAuditSink expected = new InMemoryAuditSink();
            RedactionAuditor other = new RedactionAuditor(expected, zeroKey, new FixedTimeProvider());
            await other.RecordAsync(result, Fixture, "call-11", CancellationToken.None);

            Assert.Equal(expected.Entries[0].ValueHash, sink.Entries[0].ValueHash);
        }

        /// <summary>Proves a blocked call writes its summary with blocked true, so a refusal is evidence too.</summary>
        [Fact]
        public async Task RecordAsync_BlockedResult_SummarySaysBlocked()
        {
            using (MemoryStream stream = new MemoryStream())
            {
                RedactionAuditor auditor = new RedactionAuditor(new JsonLinesAuditSink(stream), TestGuards.AuditKey, new FixedTimeProvider());
                RedactionResult blocked = new RedactionResult(
                    "Her confession was long.",
                    Array.Empty<Detection>(),
                    new Dictionary<string, string>(StringComparer.Ordinal),
                    true);

                await auditor.RecordAsync(blocked, "Her confession was long.", "call-12", CancellationToken.None);

                string log = Encoding.UTF8.GetString(stream.ToArray());
                Assert.Contains("\"kind\":\"summary\",\"blocked\":true", log);
            }
        }

        /// <summary>Proves a null result or text and a span outside the text are refused, so a wrong call cannot write a false log.</summary>
        [Fact]
        public async Task RecordAsync_InvalidArguments_Throw()
        {
            RedactionAuditor auditor = new RedactionAuditor(new InMemoryAuditSink(), TestGuards.AuditKey, new FixedTimeProvider());
            RedactionResult result = new PromptRedactor(TestGuards.Default()).Redact(Fixture);
            RedactionResult outside = new RedactionResult(
                "abc",
                new Detection[] { new Detection("email", RedactionCategory.Email, 10, 2, "xx") },
                new Dictionary<string, string>(StringComparer.Ordinal));

            await Assert.ThrowsAsync<ArgumentNullException>(
                () => auditor.RecordAsync(null!, Fixture, "call-13", CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(
                () => auditor.RecordAsync(result, null!, "call-13", CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentException>(
                () => auditor.RecordAsync(outside, "abc", "call-13", CancellationToken.None));
        }

        /// <summary>Proves a result made from another text is refused, so the hash cannot describe the wrong value.</summary>
        [Fact]
        public async Task RecordAsync_ValueNotAtItsSpan_ThrowsArgumentException()
        {
            RedactionAuditor auditor = new RedactionAuditor(new InMemoryAuditSink(), TestGuards.AuditKey, new FixedTimeProvider());
            RedactionResult result = new RedactionResult(
                "[REDACTED:sensitive]",
                new Detection[] { new Detection("phrase", RedactionCategory.Custom, 0, 3, "abc") },
                new Dictionary<string, string>(StringComparer.Ordinal));

            await Assert.ThrowsAsync<ArgumentException>(
                () => auditor.RecordAsync(result, "abd", "call-14", CancellationToken.None));
        }

        private static async Task<string> WriteLogAsync(string text, byte[] key, string correlationId)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                RedactionAuditor auditor = new RedactionAuditor(new JsonLinesAuditSink(stream), key, new FixedTimeProvider());
                RedactionResult result = new PromptRedactor(TestGuards.Default()).Redact(text);
                await auditor.RecordAsync(result, text, correlationId, CancellationToken.None);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        private static async Task RecordAsync(InMemoryAuditSink sink, byte[] key)
        {
            await RecordAsync(sink, Fixture, "call-1", key);
        }

        private static async Task RecordAsync(InMemoryAuditSink sink, string text, string correlationId)
        {
            await RecordAsync(sink, text, correlationId, TestGuards.AuditKey);
        }

        private static async Task RecordAsync(InMemoryAuditSink sink, string text, string correlationId, byte[] key)
        {
            RedactionAuditor auditor = new RedactionAuditor(sink, key, new FixedTimeProvider());
            RedactionResult result = new PromptRedactor(TestGuards.Default()).Redact(text);
            await auditor.RecordAsync(result, text, correlationId, CancellationToken.None);
        }
    }
}
