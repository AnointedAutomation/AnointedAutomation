// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;
using AnointedAutomation.Ownership.Analyzers;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for AA1001: use after move.
    /// </summary>
    public class UseAfterMoveTests
    {
        /// <summary>
        /// A move at the end of a loop body makes the use on the second iteration unsafe.
        /// </summary>
        [Fact]
        public async Task MoveInLoop_SecondIteration_Reported()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        int i = 0;
        while (i < 2)
        {
            Foo x = {|AA1001:a|}.Value;
            a.Move();
            i++;
        }
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A move in one branch makes a use after the join unsafe on some path.
        /// </summary>
        [Fact]
        public async Task MoveInOneBranch_UseAfterJoin_Reported()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M(bool cond)
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        if (cond)
        {
            a.Move();
        }
        Foo x = {|AA1001:a|}.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A move inside finally flows to the use after the try.
        /// </summary>
        [Fact]
        public async Task MoveInsideFinally_UseAfterTry_Reported()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        try
        {
            Foo y = a.Value;
        }
        finally
        {
            a.Move();
        }
        Foo x = {|AA1001:a|}.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Reassigning a new owner after the move makes the later use clean.
        /// </summary>
        [Fact]
        public async Task ReassignAfterMove_Clean()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        Owner<Foo> b = a.Move();
        a = Owner<Foo>.Create(() => new Foo(), f => { });
        Foo x = a.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A [ReturnsOwnership] call transfers its [TransfersOwnership] arguments, so a later use reports.
        /// </summary>
        [Fact]
        public async Task ReturnsOwnership_TransfersOwnershipArgument_ThenUse_Reported()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    [return: ReturnsOwnership]
    static Owner<Foo> Wrap([TransfersOwnership] Owner<Foo> owned)
    {
        return owned;
    }

    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        Owner<Foo> b = Wrap(a);
        Foo x = {|AA1001:a|}.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// The successor returned by Move is clean: no diagnostic.
        /// </summary>
        [Fact]
        public async Task Successor_Clean()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        Owner<Foo> b = a.Move();
        Foo x = b.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Passing an owner to a TransfersOwnership parameter moves it, so a later use reports.
        /// </summary>
        [Fact]
        public async Task TransfersOwnershipArgument_ThenUse_Reported()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void Consume([TransfersOwnership] Owner<Foo> owned)
    {
    }

    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        Consume(a);
        Foo x = {|AA1001:a|}.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// AA1001 is reported when a resource is used after it has been moved.
        /// </summary>
        [Fact]
        public async Task UseAfterMove_Reported()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        Owner<Foo> b = a.Move();
        Foo x = {|AA1001:a|}.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}
