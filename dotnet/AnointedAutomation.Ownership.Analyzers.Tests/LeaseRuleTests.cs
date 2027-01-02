// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;
using AnointedAutomation.Ownership.Analyzers;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for AA1014: release during lease.
    /// </summary>
    public class LeaseRuleTests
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

    public sealed class WriteLease<T> : IDisposable where T : class
    {
        private readonly Owner<T> _owner;

        public WriteLease(Owner<T> owner)
        {
            _owner = owner;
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

        public static WriteLease<T> BorrowWrite<T>(this Owner<T> owner) where T : class
        {
            return new WriteLease<T>(owner);
        }
    }
}
";

        /// <summary>
        /// Disposing an owner with a live lease reports AA1014 at the disposal.
        /// </summary>
        [Fact]
        public async Task DisposeOwnerDuringLease_ReportedAA1014()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        {|AA1014:owner.Dispose()|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Disposing the lease before the owner is clean.
        /// </summary>
        [Fact]
        public async Task LeaseDisposedBeforeOwner_Clean()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        lease.Dispose();
        owner.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Moving an owner with a live lease reports AA1014 at the move.
        /// </summary>
        [Fact]
        public async Task MoveOwnerDuringLease_ReportedAA1014()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        {|AA1014:owner.Move()|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}