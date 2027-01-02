// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Xunit;
using AnointedAutomation.Ownership.Analyzers;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    public class DebugDumpTests
    {
        private const string LeaseApi = @"
using System;
using AnointedAutomation.Ownership;

namespace AnointedAutomation.Ownership
{
    public sealed class ReadLease<T> : IDisposable where T : class
    {
        private readonly Owner<T> _owner;

        public ReadLease(Owner<T> owner)
        {
            _owner = owner;
        }

        public T Get()
        {
            return _owner.Value;
        }

        public void Dispose()
        {
        }
    }

    public static class OwnerLeaseExtensions
    {
        public static ReadLease<T> BorrowRead<T>(this Owner<T> owner) where T : class
        {
            return new ReadLease<T>(owner);
        }
    }
}
";

        [Fact]
        public async Task Dump()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        lease?.Dispose();
        {|AA1014:owner.Dispose()|};
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
            Type type = typeof(OwnershipAnalyzer).Assembly.GetType("AnointedAutomation.Ownership.Analyzers.OwnershipFlowAnalysis")!;
            var log = (System.Collections.Concurrent.ConcurrentQueue<string>)type.GetField("DebugLog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
            foreach (string entry in log)
            {
                Console.WriteLine(entry);
            }

            Assert.True(true);
        }
    }
}