// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

using static AnointedAutomation.Ownership.Analyzers.Tests.OwnershipAnalyzerTest;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for AA1004 (use after release) and AA1005 (double release).
    /// </summary>
    public class ReleaseRuleTests
    {
        [Fact]
        public async Task UseAfterDispose_AA1004()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        a.Dispose();
        _ = {|AA1004:a|}.Value;
    }
}
");
        }

        [Fact]
        public async Task DisposeTwice_AA1005_NotAA1004()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        a.Dispose();
        {|AA1005:a.Dispose()|};
    }
}
");
        }

        [Fact]
        public async Task TryFinally_Dispose_Clean()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        try
        {
            _ = a.Value;
        }
        finally
        {
            a.Dispose();
        }
    }
}
");
        }

        [Fact]
        public async Task NullCheckedDispose_MethodLevel_Clean()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M(bool condition)
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        if (a != null)
        {
            a.Dispose();
        }
    }
}
");
        }

        [Fact]
        public async Task TryFinally_NullCheckedDispose_Clean()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        try
        {
            _ = a.Value;
        }
        finally
        {
            if (a != null)
            {
                a.Dispose();
            }
        }
    }
}
");
        }

        [Fact]
        public async Task UseAfterUsingBlock_AA1004()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        using (a)
        {
            _ = a.Value;
        }

        _ = {|AA1004:a|}.Value;
    }
}
");
        }

        [Fact]
        public async Task DisposeInOneBranch_DisposeAfterJoin_AA1005()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M(bool condition)
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        if (condition)
        {
            a.Dispose();
        }

        {|AA1005:a.Dispose()|};
    }
}
");
        }

        [Fact]
        public async Task MovedAndReleasedPaths_ReportsAA1001Only()
        {
            await VerifyAnalyzerAsync<OwnershipAnalyzer>(@"
using AnointedAutomation.Ownership;

class Test
{
    void M(bool condition)
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        if (condition)
        {
            Owner<object> moved = a.Move();
            moved.Dispose();
        }
        else
        {
            a.Dispose();
        }

        _ = {|AA1001:a|}.Value;
    }
}
");
        }
    }
}