// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;
using AnointedAutomation.Ownership.Analyzers;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    public class ScratchLeaseTests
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
        public async Task ConditionalAccessVariable_Clean()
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
        owner.Dispose();
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task ExistingLeaseUsingStatement_Clean()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        using (lease)
        {
        }
        owner.Dispose();
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task ExplicitConditionalAccessCall_Clean()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        if (lease != null)
        {
            lease.Dispose();
        }
        owner.Dispose();
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task ExplicitDisposeInsideUsing_Clean()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        using (ReadLease<Foo> lease = owner.BorrowRead())
        {
            lease.Dispose();
        }
        owner.Dispose();
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task NullCheckFalsePathDispose_Clean()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M(bool cond)
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        if (lease != null)
        {
            lease.Dispose();
        }
        else
        {
            lease.Dispose();
        }
        owner.Dispose();
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}