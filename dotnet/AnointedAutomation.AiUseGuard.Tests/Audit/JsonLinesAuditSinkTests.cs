// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Audit
{
    public class JsonLinesAuditSinkTests
    {

        /// <summary>Proves a read-only stream is refused when the sink is built.</summary>
        [Fact]
        public void Constructor_ReadOnlyStream_ThrowsArgumentException()
        {
            byte[] bytes = Array.Empty<byte>();
            using (MemoryStream readOnly = new MemoryStream(bytes, false))
            {
                Assert.Throws<ArgumentException>(() => new JsonLinesAuditSink(readOnly));
            }
        }

        /// <summary>Proves the sink leaves the caller's stream open, so the caller owns the file and its lifetime.</summary>
        [Fact]
        public async Task WriteAsync_DoesNotCloseTheStream()
        {
            using (MemoryStream stream = new MemoryStream())
            {
                JsonLinesAuditSink sink = new JsonLinesAuditSink(stream);

                await sink.WriteAsync(Entry("email", RedactionCategory.Email, 0), CancellationToken.None);

                Assert.True(stream.CanWrite);
                Assert.NotEqual(0L, stream.Length);
            }
        }

        /// <summary>Proves a null stream, a null entry and a closed stream fail instead of losing an entry.</summary>
        [Fact]
        public async Task WriteAsync_InvalidStreamOrEntry_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new JsonLinesAuditSink(null!));

            MemoryStream stream = new MemoryStream();
            JsonLinesAuditSink sink = new JsonLinesAuditSink(stream);
            await Assert.ThrowsAsync<ArgumentNullException>(() => sink.WriteAsync(null!, CancellationToken.None));

            await stream.DisposeAsync();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => sink.WriteAsync(Entry("email", RedactionCategory.Email, 0), CancellationToken.None));
        }
        /// <summary>Proves three entries become three UTF-8 lines with a line break after each one.</summary>
        [Fact]
        public async Task WriteAsync_ThreeEntries_ThreeLines()
        {
            using (MemoryStream stream = new MemoryStream())
            {
                JsonLinesAuditSink sink = new JsonLinesAuditSink(stream);

                await sink.WriteAsync(Entry("email", RedactionCategory.Email, 0), CancellationToken.None);
                await sink.WriteAsync(Entry("phone", RedactionCategory.Phone, 20), CancellationToken.None);
                await sink.WriteAsync(Summary(), CancellationToken.None);

                string text = Encoding.UTF8.GetString(stream.ToArray());
                string[] lines = text.Split('\n');
                Assert.Equal(4, lines.Length);
                Assert.Equal(string.Empty, lines[3]);
                Assert.Contains("\"detectorId\":\"email\"", lines[0]);
                Assert.Contains("\"detectorId\":\"phone\"", lines[1]);
                Assert.Contains("\"kind\":\"summary\"", lines[2]);
            }
        }

        private static AuditEntry Entry(string detectorId, RedactionCategory category, int start)
        {
            return new AuditEntry(TestGuards.Now, "call-1", category, detectorId, start, 5, "abcd");
        }

        private static AuditEntry Summary()
        {
            Dictionary<RedactionCategory, int> counts = new Dictionary<RedactionCategory, int> { { RedactionCategory.Email, 1 } };
            return new AuditEntry(TestGuards.Now, "call-1", counts, false);
        }
    }
}
