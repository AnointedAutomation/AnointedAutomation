// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    public class AuditTests
    {
        /// <summary>Proves the JSON Lines sink writes one parseable line per entry with the detector, category and hash.</summary>
        [Fact]
        public void JsonLinesSink_WritesOneLinePerEntry()
        {
            string path = NewPath("sink");
            try
            {
                JsonLinesRedactionAuditSink sink = new JsonLinesRedactionAuditSink(path);
                sink.Write(new RedactionAuditEntry(TestGuards.Now, "email", RedactionCategory.Email, 9, 16, "aabbcc"));
                sink.Write(new RedactionAuditEntry(TestGuards.Now, "ssn", RedactionCategory.SocialSecurityNumber, 40, 11, "ddeeff"));

                string[] lines = File.ReadAllLines(path);

                Assert.Equal(2, lines.Length);
                Assert.Contains("\"detectorId\":\"email\"", lines[0]);
                Assert.Contains("\"category\":\"Email\"", lines[0]);
                Assert.Contains("\"start\":9", lines[0]);
                Assert.Contains("\"length\":16", lines[0]);
                Assert.Contains("\"valueHash\":\"aabbcc\"", lines[0]);
                Assert.Contains("\"category\":\"SocialSecurityNumber\"", lines[1]);
                Assert.Contains("2026-12-10T09:00:00", lines[0]);
            }
            finally
            {
                DeletePath(path);
            }
        }

        /// <summary>Proves a redaction writes to every configured sink and the file holds no raw value.</summary>
        [Fact]
        public void Redact_WritesToEverySinkWithoutTheValue()
        {
            string path = NewPath("guard");
            try
            {
                JsonLinesRedactionAuditSink file = new JsonLinesRedactionAuditSink(path);
                RecordingAuditSink memory = new RecordingAuditSink();
                IRedactionAuditSink[] sinks = new IRedactionAuditSink[] { file, memory };
                RedactionOptions options = new RedactionOptions(
                    BuiltInDetectors.All(),
                    RedactionMaskStyle.CategoryLabel,
                    "test-salt",
                    new FixedClock(TestGuards.Now),
                    sinks);
                PromptRedactor redactor = new PromptRedactor(options);

                RedactionResult result = redactor.Redact("Mail mary@example.org today.");

                Assert.Single(memory.Entries);
                Assert.Single(result.AuditEntries);
                string fileText = File.ReadAllText(path);
                Assert.Contains("\"detectorId\":\"email\"", fileText);
                Assert.DoesNotContain("mary@example.org", fileText);
            }
            finally
            {
                DeletePath(path);
            }
        }

        /// <summary>Proves the audit log sends one entry to every sink in order.</summary>
        [Fact]
        public void AuditLog_SendsToEverySink()
        {
            RecordingAuditSink first = new RecordingAuditSink();
            RecordingAuditSink second = new RecordingAuditSink();
            RedactionAuditLog log = new RedactionAuditLog(new IRedactionAuditSink[] { first, second });
            RedactionAuditEntry entry = new RedactionAuditEntry(TestGuards.Now, "phone", RedactionCategory.Phone, 0, 12, "abc");

            log.Write(entry);

            Assert.Single(first.Entries);
            Assert.Single(second.Entries);
            Assert.Same(entry, first.Entries[0]);
            Assert.Same(entry, second.Entries[0]);
        }

        /// <summary>Proves the audit log rejects a null sink list, a null sink entry and a null entry.</summary>
        [Fact]
        public void AuditLog_RejectsInvalidSinks()
        {
            Assert.Throws<ArgumentException>(() => new RedactionAuditLog(null!));
            Assert.Throws<ArgumentException>(() => new RedactionAuditLog(new IRedactionAuditSink[] { null! }));
            RedactionAuditLog log = new RedactionAuditLog(Array.Empty<IRedactionAuditSink>());
            Assert.Throws<ArgumentNullException>(() => log.Write(null!));
            Assert.Throws<ArgumentException>(() => new JsonLinesRedactionAuditSink(" "));
        }

        /// <summary>Proves an audit entry rejects a category of None and a missing hash.</summary>
        [Fact]
        public void AuditEntry_ValidatesItsInputs()
        {
            Assert.Throws<ArgumentException>(() => new RedactionAuditEntry(TestGuards.Now, "email", RedactionCategory.None, 0, 1, "abc"));
            Assert.Throws<ArgumentException>(() => new RedactionAuditEntry(TestGuards.Now, "email", RedactionCategory.Email, 0, 1, " "));
            Assert.Throws<ArgumentException>(() => new RedactionAuditEntry(TestGuards.Now, " ", RedactionCategory.Email, 0, 1, "abc"));
            Assert.Throws<ArgumentException>(() => new RedactionAuditEntry(TestGuards.Now, "email", RedactionCategory.Email, -1, 1, "abc"));
            Assert.Throws<ArgumentException>(() => new RedactionAuditEntry(TestGuards.Now, "email", RedactionCategory.Email, 0, 0, "abc"));
        }

        /// <summary>Proves the entry's hash is stable for one salt and value and changes with the salt.</summary>
        [Fact]
        public void ValueHasher_IsSaltedAndStable()
        {
            string first = ValueHasher.Hash("salt-one", "mary@example.org");
            string second = ValueHasher.Hash("salt-one", "mary@example.org");
            string other = ValueHasher.Hash("salt-two", "mary@example.org");

            Assert.Equal(first, second);
            Assert.NotEqual(first, other);
            Assert.Equal(64, first.Length);
            Assert.DoesNotContain("mary@example.org", first);
        }

        private static string NewPath(string name)
        {
            return Path.Combine(Path.GetTempPath(), "anointed-aiuseguard-" + name + "-audit.jsonl");
        }

        private static void DeletePath(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
