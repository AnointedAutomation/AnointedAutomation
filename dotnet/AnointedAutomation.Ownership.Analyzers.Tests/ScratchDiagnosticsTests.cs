// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    public class ScratchDiagnosticsTests
    {
        private const string LeaseDeclaration = @"
namespace AnointedAutomation.Ownership
{
    public sealed class ReadLease<T>
    {
        public T Value => default!;
    }
}

sealed class Foo { }
";

        private const string OwnerDeclaration = @"
using AnointedAutomation.Ownership;

sealed class Foo { }
";

        [Fact]
        public async Task ReturnLeaseValueWithOuterIntInLambda()
        {
            string source = LeaseDeclaration + @"
class Test
{
    Foo M(int k)
    {
        return Local();
        Foo Local()
        {
            AnointedAutomation.Ownership.ReadLease<Foo[]> l = Mk();
            return {|AA1006:l.Value[k]|};
        }
        static AnointedAutomation.Ownership.ReadLease<Foo[]> Mk() => default;
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task ReturnOwnerTupleWithOuterIntInLocalFunction()
        {
            string source = OwnerDeclaration + @"
class Test
{
(AnointedAutomation.Ownership.Owner<Foo>, int) M(AnointedAutomation.Ownership.Owner<Foo> o, int k)
        {
            return Local();
            (AnointedAutomation.Ownership.Owner<Foo>, int) Local()
            {
                AnointedAutomation.Ownership.Owner<Foo> own = AnointedAutomation.Ownership.Owner<Foo>.Create(() => new Foo(), _ => { });
                return ({|AA1007:own|}, k);
            }
        }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task ReturnsOwnershipWithBorrowedValue()
        {
            string source = LeaseDeclaration + @"
using AnointedAutomation.Ownership;

class Test
{
    [ReturnsOwnership]
    Foo M(AnointedAutomation.Ownership.ReadLease<Foo> l)
    {
        return {|AA1006:l.Value|};
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task ReturnsOwnershipAttributeOnReturnWithBorrowedValue()
        {
            string source = LeaseDeclaration + @"
class Test
{
    [return: AnointedAutomation.Ownership.ReturnsOwnership]
    Foo M(AnointedAutomation.Ownership.ReadLease<Foo> l)
    {
        return {|AA1006:l.Value|};
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task OwnedFieldConditionalTrueLease()
        {
            string source = OwnerDeclaration + @"
class Test
{
    [OwnedField]
    private AnointedAutomation.Ownership.Owner<Foo> field;

    void M(bool c, AnointedAutomation.Ownership.Owner<Foo> o, AnointedAutomation.Ownership.Owner<Foo> n)
    {
        this.field = c ? {|AA1007:o|} : n;
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task OwnedFieldCoalesceLease()
        {
            string source = OwnerDeclaration + @"
class Test
{
    [OwnedField]
    private AnointedAutomation.Ownership.Owner<Foo> field;

    void M(AnointedAutomation.Ownership.Owner<Foo> o, AnointedAutomation.Ownership.Owner<Foo> n)
    {
        this.field = o ?? n;
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task OwnedFieldCoalesceAssignmentLease()
        {
            string source = OwnerDeclaration + @"
class Test
{
    [OwnedField]
    private AnointedAutomation.Ownership.Owner<Foo> field;

    void M(AnointedAutomation.Ownership.Owner<Foo> o)
    {
        this.field ??= o;
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task YieldReturnLease()
        {
            string source = LeaseDeclaration + @"
class Test
{
    System.Collections.Generic.IEnumerable<AnointedAutomation.Ownership.ReadLease<Foo>> M(AnointedAutomation.Ownership.ReadLease<Foo> l)
    {
        yield return {|AA1006:l|};
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task YieldReturnOwner()
        {
            string source = OwnerDeclaration + @"
class Test
{
    System.Collections.Generic.IEnumerable<AnointedAutomation.Ownership.Owner<Foo>> M(AnointedAutomation.Ownership.Owner<Foo> o)
    {
        yield return {|AA1007:o|};
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task LocalFunctionCalledBeforeMoveFalsePositive()
        {
            string source = OwnerDeclaration + @"
class Test
{
    void M(AnointedAutomation.Ownership.Owner<Foo> a)
    {
        AnointedAutomation.Ownership.Owner<Foo> a2 = a;
        L();
        a2.Move();
        void L()
        {
            System.Console.WriteLine(a2.Value);
        }
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task SecondMoveReported()
        {
            string source = OwnerDeclaration + @"
class Test
{
    void M(AnointedAutomation.Ownership.Owner<Foo> a)
    {
        a.Move();
        {|AA1001:a|}.Move();
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task OutArgumentClean()
        {
            string source = OwnerDeclaration + @"
class Test
{
    void Get(out AnointedAutomation.Ownership.Owner<Foo> o)
    {
        o = AnointedAutomation.Ownership.Owner<Foo>.Create(() => new Foo(), _ => { });
    }

    void M()
    {
        AnointedAutomation.Ownership.Owner<Foo> o;
        Get(out o);
        System.Console.WriteLine(o.Value);
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task OutParameterOwnerIsLive()
        {
            string source = OwnerDeclaration + @"
class Test
{
    void Get(out AnointedAutomation.Ownership.Owner<Foo> o)
    {
        o = AnointedAutomation.Ownership.Owner<Foo>.Create(() => new Foo(), _ => { });
    }

    void M()
    {
        AnointedAutomation.Ownership.Owner<Foo> o;
        Get(out o);
        o.Move();
        {|AA1001:o.Move()|};
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task InArgumentClean()
        {
            string source = LeaseDeclaration + @"
class Test
{
    static void Use(in AnointedAutomation.Ownership.ReadLease<Foo> lease)
    {
        System.Console.WriteLine(lease.Value);
    }

    void M(AnointedAutomation.Ownership.ReadLease<Foo> l)
    {
        Use(in l);
        Use(l);
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task LeaseFromCallClean()
        {
            string source = LeaseDeclaration + @"
class Test
{
    static AnointedAutomation.Ownership.ReadLease<Foo> Mk()
    {
        return default;
    }

    Foo M()
    {
        AnointedAutomation.Ownership.ReadLease<Foo> l = Mk();
        return {|AA1006:l.Value|};
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task LeaseMemberChildReturn()
        {
            string source = LeaseDeclaration + @"
class Test
{
    Foo M(AnointedAutomation.Ownership.ReadLease<Foo> l)
    {
        return {|AA1006:l.Value|};
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task OptionalParameterOwner()
        {
            string source = OwnerDeclaration + @"
class Test
{
    AnointedAutomation.Ownership.Owner<Foo> M(AnointedAutomation.Ownership.Owner<Foo> o, int n = 3)
    {
        return {|AA1007:o|};
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task OptionalParameterUseAfterMove()
        {
            string source = OwnerDeclaration + @"
class Test
{
    void M(AnointedAutomation.Ownership.Owner<Foo> a, int n = 3)
    {
        a.Move();
        {|AA1001:a.Value|};
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}