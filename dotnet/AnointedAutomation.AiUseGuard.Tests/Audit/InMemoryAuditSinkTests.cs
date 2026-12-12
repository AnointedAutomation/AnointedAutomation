// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Audit
{
    public class InMemoryAuditSinkTests
    {
        /// <summary>Proves the in-memory sink keeps every entry in the order it arrived.</summary>
        [Fact]
        public async Task WriteAsync_KeepsEntriesInOrder()
        {
            InMemoryAuditSink sink = new InMemoryAuditSink();
            AuditEntry first = new AuditEntry(TestGuards.Now, "call-1", RedactionCategory.Email, "email", 0, 1, "aa");
            AuditEntry second = new AuditEntry(TestGuards.Now, "call-1", new System.Collections.Generic.Dictionary<RedactionCategory, int>(), false);

            await sink.WriteAsync(first, CancellationToken.None);
            await sink.WriteAsync(second, CancellationToken.None);

            Assert.Equal(2, sink.Entries.Count);
            Assert.Same(first, sink.Entries[0]);
            Assert.Same(second, sink.Entries[1]);
        }

        /// <summary>Proves the in-memory sink rejects a null entry instead of storing it.</summary>
        [Fact]
        public async Task WriteAsync_NullEntry_ThrowsArgumentNullException()
        {
            InMemoryAuditSink sink = new InMemoryAuditSink();

            await Assert.ThrowsAsync<ArgumentNullException>(() => sink.WriteAsync(null!, CancellationToken.None));
            Assert.Empty(sink.Entries);
        }
    }
}
