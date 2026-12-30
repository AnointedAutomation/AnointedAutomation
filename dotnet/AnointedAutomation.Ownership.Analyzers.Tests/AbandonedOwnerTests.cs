// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

using static AnointedAutomation.Ownership.Analyzers.Tests.OwnershipAnalyzerTest;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for AA1008 (abandoned owner at exit).
    /// </summary>
    public class AbandonedOwnerTests
    {
        [Fact]
        public async Task CreateNoDispose_AA1008()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<object> a = {|AA1008:Owner<object>.Create(() => new object(), _ => { })|};
        _ = a.Value;
    }
}
");
        }

        [Fact]
        public async Task EarlyReturnBeforeDispose_AA1008()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M(bool condition)
    {
        Owner<object> a = {|AA1008:Owner<object>.Create(() => new object(), _ => { })|};
        _ = a.Value;
        if (condition)
        {
            return;
        }
    }
}
");
        }

        [Fact]
        public async Task ConditionalDispose_AA1008()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M(bool condition)
    {
        Owner<object> a = {|AA1008:Owner<object>.Create(() => new object(), _ => { })|};
        if (condition)
        {
            a.Dispose();
        }
    }
}
");
        }

        [Fact]
        public async Task Using_Clean()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        using var a = Owner<object>.Create(() => new object(), _ => { });
        _ = a.Value;
    }
}
");
        }

        [Fact]
        public async Task TransferredToParameter_Clean()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Worker
{
    public void Take([TransfersOwnership] Owner<object> owner)
    {
        owner.Dispose();
    }
}

class Test
{
    void M()
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        new Worker().Take(a);
    }
}
");
        }

        [Fact]
        public async Task ReturnedFromReturnsOwnershipMethod_Clean()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Producer
{
    [ReturnsOwnership]
    public Owner<object> Produce()
    {
        return Owner<object>.Create(() => new object(), _ => { });
    }
}
");
        }

        [Fact]
        public async Task BorrowedParameter_Clean()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void Take(Owner<object> owner)
    {
        _ = owner.Value;
    }
}
");
        }

        [Fact]
        public async Task ReturnedWithoutAttribute_AA1008()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Producer
{
    public Owner<object> Produce()
    {
        Owner<object> a = {|AA1008:Owner<object>.Create(() => new object(), _ => { })|};
        _ = a.Value;
        return a;
    }
}
");
        }
    }
}