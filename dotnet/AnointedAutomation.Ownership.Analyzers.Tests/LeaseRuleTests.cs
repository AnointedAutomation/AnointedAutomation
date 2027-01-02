// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;
using AnointedAutomation.Ownership.Analyzers;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for the lease rules AA1002, AA1003, AA1010 and AA1014.
    /// </summary>
    public class LeaseRuleTests
    {
        private const string LeaseApi = @"
using System;
using System.Diagnostics.Contracts;
using AnointedAutomation.Ownership;

namespace AnointedAutomation.Ownership
{
    public sealed class ReadLease<TView> : IDisposable where TView : class
    {
        private readonly Owner<TView> _owner;

        public ReadLease(Owner<TView> owner)
        {
            _owner = owner;
        }

        public TView Value => _owner.Value;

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

        public T Value => _owner.Value;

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

        /// <summary>
        /// A second write lease reports AA1002 at the call.
        /// </summary>
        [Fact]
        public async Task TwoWritesOnSameResource_AA1002()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        WriteLease<Foo> first = owner.BorrowWrite();
        {|AA1002:owner.BorrowWrite()|};
        first.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A write while a read lease is live reports AA1003 at the call.
        /// </summary>
        [Fact]
        public async Task WriteWhileReadLive_AA1003()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> read = owner.BorrowRead();
        {|AA1003:owner.BorrowWrite()|};
        read.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A read while a write lease is live reports AA1003 at the call.
        /// </summary>
        [Fact]
        public async Task ReadWhileWriteLive_AA1003()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        WriteLease<Foo> write = owner.BorrowWrite();
        {|AA1003:owner.BorrowRead()|};
        write.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Assigning through a read lease view reports AA1010 at the assignment.
        /// </summary>
        [Fact]
        public async Task AssignThroughReadLease_AA1010()
        {
            string source = LeaseApi + @"
class View
{
    public int Property { get; set; }
}

class Foo
{
    public View View;
}

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        {|AA1010:lease.Value.View.Property = 5|};
        lease.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A nested member assignment through a read lease view reports AA1010.
        /// </summary>
        [Fact]
        public async Task NestedMemberAssign_AA1010()
        {
            string source = LeaseApi + @"
class View
{
    public Inner Inner;
}

class Inner
{
    public int Value;
}

class Foo
{
    public View View;
}

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        {|AA1010:lease.Value.View.Inner.Value = 5|};
        lease.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A non-pure instance method call through a read lease view reports AA1010.
        /// </summary>
        [Fact]
        public async Task NonPureMethod_AA1010()
        {
            string source = LeaseApi + @"
class View
{
    public void DoWork()
    {
    }

    [Pure]
    public void PureWork()
    {
    }
}

class Foo
{
    public View View;
}

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        {|AA1010:lease.Value.View.DoWork()|};
        lease.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A pure method call through a read lease view is clean.
        /// </summary>
        [Fact]
        public async Task PureMethod_Clean()
        {
            string source = LeaseApi + @"
class View
{
    [Pure]
    public void PureWork()
    {
    }
}

class Foo
{
    public View View;
}

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        lease.Value.View.PureWork();
        lease.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A readonly member read through a read lease view is clean.
        /// </summary>
        [Fact]
        public async Task ReadonlyMember_Clean()
        {
            string source = LeaseApi + @"
class View
{
    public readonly int ReadonlyValue = 3;
}

class Foo
{
    public View View;
}

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        int value = lease.Value.View.ReadonlyValue;
        lease.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Disposing a write lease and borrowing again is clean.
        /// </summary>
        [Fact]
        public async Task SequentialWritesAfterDispose_Clean()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        WriteLease<Foo> first = owner.BorrowWrite();
        first.Dispose();
        WriteLease<Foo> second = owner.BorrowWrite();
        second.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Disposing the lease in a finally block before the owner is clean.
        /// </summary>
        [Fact]
        public async Task LeaseReleasedInFinally_ThenOwnerDispose_Clean()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        try
        {
        }
        finally
        {
            lease.Dispose();
        }
        owner.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A lease in an inner using scope is disposed before the owner.
        /// </summary>
        [Fact]
        public async Task UsingScopes_LeaseInnerOwnerOuter_Clean()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        using (Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { }))
        {
            using (ReadLease<Foo> lease = owner.BorrowRead())
            {
            }
        }
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A lease live on one branch is still live at the join, so disposing the owner reports AA1014.
        /// </summary>
        [Fact]
        public async Task BranchSpecificRelease_DisposeAfterJoin_AA1014()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M(bool condition)
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        if (condition)
        {
            lease.Dispose();
        }
        {|AA1014:owner.Dispose()|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A lease live on one branch is still live at the join, so writing reports AA1003.
        /// </summary>
        [Fact]
        public async Task LeaseLiveOnOneBranch_WriteAfterJoin_AA1003()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M(bool condition)
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        if (condition)
        {
            lease.Dispose();
        }
        {|AA1003:owner.BorrowWrite()|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A read lease stays live after its last read, so a later write reports AA1003.
        /// </summary>
        [Fact]
        public async Task LeaseAfterLastRead_StillLive_AA1003()
        {
            string source = LeaseApi + @"
class Foo
{
    public int Value { get; set; }
}

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        int value = lease.Value.Value;
        {|AA1003:owner.BorrowWrite()|};
        lease.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Borrowing through an aliased owner reports AA1002 while the first write is live.
        /// </summary>
        [Fact]
        public async Task AliasedOwner_BorrowWriteOnBoth_AA1002()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        Owner<Foo> alias = owner;
        WriteLease<Foo> first = owner.BorrowWrite();
        {|AA1002:alias.BorrowWrite()|};
        first.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}
