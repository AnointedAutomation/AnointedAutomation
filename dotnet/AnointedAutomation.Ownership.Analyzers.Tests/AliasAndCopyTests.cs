// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;
using AnointedAutomation.Ownership.Analyzers;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for AA1011 (untracked aliases) and AA1015 (implicit linear copies).
    /// </summary>
    public class AliasAndCopyTests
    {
        /// <summary>
        /// AA1011: copying an owner local to another local is reported.
        /// </summary>
        [Fact]
        public async Task OwnerCopiedToLocal_AA1011()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        Owner<Foo> b = {|AA1011:a|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// AA1011: copying an owner local into a tuple element is reported.
        /// </summary>
        [Fact]
        public async Task OwnerInTuple_AA1011()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        (Owner<Foo>, Owner<Foo>) t = ({|AA1011:a|}, {|AA1011:a|});
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// AA1011: passing the same owner local twice in one call is reported.
        /// </summary>
        [Fact]
        public async Task SameOwnerTwiceInCall_AA1011()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        Take(a, {|AA1011:a|});
    }

    void Take(Owner<Foo> left, Owner<Foo> right) { }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Move() transfers ownership and is clean.
        /// </summary>
        [Fact]
        public async Task MoveIntoLocal_Clean()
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
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// AA1015: assigning a linear local copies it.
        /// </summary>
        [Fact]
        public async Task LinearAssign_AA1015()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        OwnershipCell a = OwnershipCell.CreateLive();
        OwnershipCell b = {|AA1015:a|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// AA1015: passing a linear local by value copies it.
        /// </summary>
        [Fact]
        public async Task LinearByValueArgument_AA1015()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        OwnershipCell a = OwnershipCell.CreateLive();
        Take({|AA1015:a|});
    }

    void Take(OwnershipCell value) { }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// AA1015: copying a linear local into a tuple copies it.
        /// </summary>
        [Fact]
        public async Task LinearTupleCopy_AA1015()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        OwnershipCell a = OwnershipCell.CreateLive();
        (OwnershipCell, int) t = ({|AA1015:a|}, 1);
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// AA1015: a with expression copies a linear struct value.
        /// </summary>
        [Fact]
        public async Task LinearWith_AA1015()
        {
            string source = @"
using AnointedAutomation.Ownership;

namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}

[Linear]
struct LinearRecord
{
    public int Value { get; init; }
}

class Test
{
    void M()
    {
        LinearRecord a = default;
        LinearRecord b = {|AA1015:a|} with { Value = 1 };
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// AA1015: returning a linear local by value without ReturnsOwnership copies it.
        /// </summary>
        [Fact]
        public async Task LinearReturnWithoutAttribute_AA1015()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Test
{
    OwnershipCell M()
    {
        OwnershipCell a = OwnershipCell.CreateLive();
        return {|AA1015:a|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Ref/in/out/scoped ref parameters do not copy linear values.
        /// </summary>
        [Fact]
        public async Task LinearRefInOutScopedParameters_Clean()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        OwnershipCell a = OwnershipCell.CreateLive();
        TakeRef(ref a);
        TakeIn(in a);
        TakeOut(out a);
        TakeScopedRef(ref a);
    }

    void TakeRef(ref OwnershipCell value) { }
    void TakeIn(in OwnershipCell value) { }
    void TakeOut(out OwnershipCell value) { value = OwnershipCell.CreateLive(); }
    void TakeScopedRef(scoped ref OwnershipCell value) { }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Factory results and out-creating methods are clean.
        /// </summary>
        [Fact]
        public async Task LinearFactoryOut_Clean()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        OwnershipCell cell = OwnershipCell.CreateLive();
        Make(out OwnershipCell created);
    }

    void Make(out OwnershipCell value)
    {
        value = OwnershipCell.CreateLive();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Linear methods inside the linear type itself are clean.
        /// </summary>
        [Fact]
        public async Task LinearSelfMethods_Clean()
        {
            string source = @"
using AnointedAutomation.Ownership;

[Linear]
struct SelfLinear
{
    public SelfLinear Copy()
    {
        SelfLinear x = this;
        return x;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}
