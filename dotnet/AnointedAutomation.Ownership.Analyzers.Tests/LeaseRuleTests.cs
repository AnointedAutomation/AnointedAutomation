// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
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
        /// A lease borrowed and disposed on every loop iteration is not live after the loop.
        /// </summary>
        [Fact]
        public async Task BorrowInsideLoop_DisposedEachIteration_Clean()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        for (int i = 0; i < 3; i++)
        {
            ReadLease<Foo> lease = owner.BorrowRead();
            _ = lease.Get();
            lease.Dispose();
        }
        owner.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A lease released on one branch is still live on the other, so disposing the owner after the join reports AA1014.
        /// </summary>
        [Fact]
        public async Task BranchSpecificRelease_DisposeAfterJoin_ReportedAA1014()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M(bool cond)
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        ReadLease<Foo> lease = owner.BorrowRead();
        if (cond)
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
        /// A conditional-access lease disposal disposes the lease on the non-null path and nothing on the null path.
        /// </summary>
        [Fact]
        public async Task ConditionalAccessLeaseDisposeThenOwnerDispose_Clean()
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
        /// A lease taken in a loop and never disposed stays live after the loop, so disposing the owner reports AA1014.
        /// </summary>
        [Fact]
        public async Task LeaseTakenInLoop_NotDisposed_ReportedAA1014()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { });
        for (int i = 0; i < 3; i++)
        {
            ReadLease<Foo> lease = owner.BorrowRead();
            _ = lease.Get();
        }
        {|AA1014:owner.Dispose()|};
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
        /// An owner released at the end of its own using while a lease is still live reports AA1014.
        /// </summary>
        [Fact]
        public async Task OwnerReleasedAtEndOfItsUsing_WithLiveLease_ReportedAA1014()
        {
            string source = LeaseApi + @"
class Foo { }

class Test
{
    void M()
    {
        using (Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), f => { }))
        {
            ReadLease<Foo> lease = owner.BorrowRead();
            _ = lease.Get();
        }
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(
                source,
                expected: new DiagnosticResult(OwnershipDiagnosticIds.Rule15, DiagnosticSeverity.Warning));
        }

        /// <summary>
        /// A lease disposed by its own using leaves the owner clean for a later disposal.
        /// </summary>
        [Fact]
        public async Task UsingLeaseThenDisposeOwner_Clean()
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
            _ = lease.Get();
        }
        owner.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A lease disposed by its own using leaves the owner clean for a later move.
        /// </summary>
        [Fact]
        public async Task UsingLeaseThenMoveOwner_Clean()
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
            _ = lease.Get();
        }
        owner.Move();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}