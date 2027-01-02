// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;
using AnointedAutomation.Ownership.Analyzers;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for analyzer paths that must analyze every operation block and every transfer shape.
    /// </summary>
    public class EngineGapTests
    {
        /// <summary>
        /// A method with an optional parameter is analyzed, even though it has more than one operation block.
        /// </summary>
        [Fact]
        public async Task OptionalParameter_Method_IsAnalyzed()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M(int count = 1)
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        a.Move();
        Foo x = {|AA1001:a|}.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A method with an attribute is analyzed on its body block, not only the last operation block.
        /// </summary>
        [Fact]
        public async Task AttributedMethod_IsAnalyzed()
        {
            string source = @"
using System;
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    [Obsolete]
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        a.Move();
        Foo x = {|AA1001:a|}.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A constructor argument with a TransfersOwnership parameter transfers the owner.
        /// </summary>
        [Fact]
        public async Task ConstructorTransfer_ThenUse_Reported()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Holder
{
    public Holder([TransfersOwnership] Owner<Foo> owned)
    {
    }
}

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        Holder holder = new Holder(a);
        Foo x = {|AA1001:a|}.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A returns-ownership method is not analyzed twice, so wrapping a move is not a false positive.
        /// </summary>
        [Fact]
        public async Task ReturnsOwnershipArgument_WithMove_NoFalsePositive()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    [ReturnsOwnership]
    static Owner<Foo> Wrap(Owner<Foo> value)
    {
        return value;
    }

    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        Owner<Foo> b = Wrap(a.Move());
        Foo x = b.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A second move of an already moved owner reports its own diagnostic.
        /// </summary>
        [Fact]
        public async Task SecondMove_ReportedSeparately()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        a.Move();
        {|AA1001:a.Move()|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A transfer of an already moved owner reports its own diagnostic.
        /// </summary>
        [Fact]
        public async Task SecondTransfer_ReportedSeparately()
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
        Consume({|AA1001:a|});
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// A use and a later move of the same resource each report.
        /// </summary>
        [Fact]
        public async Task UseThenMove_ReportedSeparately()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        a.Move();
        Foo x = {|AA1001:a|}.Value;
        {|AA1001:a.Move()|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}
