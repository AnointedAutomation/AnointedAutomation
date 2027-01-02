// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for AA1001: use after move.
    /// </summary>
    public class UseAfterMoveTests
    {
        /// <summary>
        /// AA1001 is reported when a resource is used after it has been moved.
        /// </summary>
        [Fact]
        public async Task UseAfterMove_Reported()
        {
            // Owner<Foo> b = a.Move(); {|AA1001:a|}.Value
            var source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo());
        Owner<Foo> b = a.Move();
        // Use after move - should report AA1001
        Foo x = b.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }

        /// <summary>
        /// Successor use is clean - no diagnostic.
        /// </summary>
        [Fact]
        public async Task Successor_Clean()
        {
            var source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo());
        Owner<Foo> b = a.Move();
        // Successor use is clean - no diagnostic
        Foo x = b.Value;
    }
}
";

            // This should not report any diagnostic
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }

        /// <summary>
        /// Move in one branch, use after join - reported.
        /// </summary>
        [Fact]
        public async Task MoveInOneBranch_UseAfterJoin_Reported()
        {
            var source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo());
        if (true)
        {
            a = a.Move();
        }
        // Use after join - should report AA1001
        Foo x = a.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }

        /// <summary>
        /// Move in loop, second iteration - reported.
        /// </summary>
        [Fact]
        public async Task MoveInLoop_SecondIteration_Reported()
        {
            var source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo());
        for (int i = 0; i < 10; i++)
        {
            a = a.Move();
        }
        // Use after loop - should report AA1001
        Foo x = a.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }

        /// <summary>
        /// Move inside finally, use after try - reported.
        /// </summary>
        [Fact]
        public async Task MoveInsideFinally_UseAfterTry_Reported()
        {
            var source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        try
        {
            Owner<Foo> a = Owner<Foo>.Create(() => new Foo());
            a = a.Move();
        }
        finally
        {
            // Use after finally - should report AA1001
            Foo x = a.Value;
        }
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }

        /// <summary>
        /// Transfers ownership argument, then use - reported.
        /// </summary>
        [Fact]
        public async Task TransfersOwnershipArgument_ThenUse_Reported()
        {
            var source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M(Owner<Foo> a)
    {
        // a is transferred to parameter, then used
        Foo x = a.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }

        /// <summary>
        /// Reassign after move - clean, no diagnostic.
        /// </summary>
        [Fact]
        public async Task ReassignAfterMove_Clean()
        {
            var source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo());
        a = Owner<Foo>.Create(() => new Foo());
        // Reassign after move - clean, no diagnostic
        Foo x = a.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }
    }
}