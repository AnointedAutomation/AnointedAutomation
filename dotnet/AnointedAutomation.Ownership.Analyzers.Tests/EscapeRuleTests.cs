// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for AA1006 borrow escape and AA1007 ownership escape.
    /// </summary>
    public class EscapeRuleTests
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

        /// <summary>
        /// Proves that returning a lease value reports AA1006 at the returned expression.
        /// </summary>
        [Fact]
        public async Task ReturnLeaseValue_AA1006()
        {
            string source = LeaseDeclaration + @"
class Test
{
    Foo M(AnointedAutomation.Ownership.ReadLease<Foo> lease)
    {
        return {|AA1006:lease.Value|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Proves that storing a lease value in a field reports AA1006 at the stored value.
        /// </summary>
        [Fact]
        public async Task StoreLeaseInField_AA1006()
        {
            string source = LeaseDeclaration + @"
class Test
{
    private Foo field = new Foo();

    void M(AnointedAutomation.Ownership.ReadLease<Foo> lease)
    {
        this.field = {|AA1006:lease.Value|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Proves that capturing a lease in a lambda reports AA1006 at the captured value.
        /// </summary>
        [Fact]
        public async Task CaptureLeaseInLambda_AA1006()
        {
            string source = LeaseDeclaration + @"
class Test
{
    void M(AnointedAutomation.Ownership.ReadLease<Foo> lease)
    {
        System.Func<Foo> capture = () => {|AA1006:lease|}.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Proves that assigning a lease value to an out parameter reports AA1006.
        /// </summary>
        [Fact]
        public async Task LeaseValueToOutParameter_AA1006()
        {
            string source = LeaseDeclaration + @"
class Test
{
    void M(AnointedAutomation.Ownership.ReadLease<Foo> lease, out Foo result)
    {
        result = {|AA1006:lease.Value|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Proves that copying an unmanaged value out of a lease is clean because it is a copy.
        /// </summary>
        [Fact]
        public async Task CopyUnmanagedValueFromLease_Clean()
        {
            string source = @"
namespace AnointedAutomation.Ownership
{
    public sealed class ReadLease<T>
    {
        public T Value => default!;
    }
}

class Test
{
    int M(AnointedAutomation.Ownership.ReadLease<int> lease)
    {
        return lease.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Proves that returning an owner without the attribute reports AA1007 and not AA1008.
        /// </summary>
        [Fact]
        public async Task ReturnOwnerWithoutAttribute_AA1007_NotAA1008()
        {
            string source = OwnerDeclaration + @"
class Test
{
    Owner<Foo> M(Owner<Foo> owner)
    {
        return {|AA1007:owner|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Proves that returning an owner in a [ReturnsOwnership] method is clean.
        /// </summary>
        [Fact]
        public async Task ReturnOwnerWithReturnsOwnership_Clean()
        {
            string source = OwnerDeclaration + @"
class Test
{
    [ReturnsOwnership]
    Owner<Foo> M(Owner<Foo> owner)
    {
        return owner;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Proves that storing an owner in an [OwnedField] field is clean.
        /// </summary>
        [Fact]
        public async Task StoreOwnerInOwnedField_Clean()
        {
            string source = OwnerDeclaration + @"
class Test
{
    [OwnedField]
    private Owner<Foo> field = Owner<Foo>.Create(() => new Foo(), _ => { });

    void M(Owner<Foo> owner)
    {
        this.field = owner;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Proves that storing an owner in a plain field reports AA1007.
        /// </summary>
        [Fact]
        public async Task StoreOwnerInPlainField_AA1007()
        {
            string source = OwnerDeclaration + @"
class Test
{
    private Owner<Foo> field = Owner<Foo>.Create(() => new Foo(), _ => { });

    void M(Owner<Foo> owner)
    {
        this.field = {|AA1007:owner|};
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Proves that capturing an owner in a lambda reports AA1007.
        /// </summary>
        [Fact]
        public async Task CaptureOwner_AA1007()
        {
            string source = OwnerDeclaration + @"
class Test
{
    void M(Owner<Foo> owner)
    {
        System.Action capture = () => System.GC.KeepAlive({|AA1007:owner|});
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Proves that strict mode reports AA1007 for an owner passed to an unannotated metadata method.
        /// </summary>
        [Fact]
        public async Task Strict_OwnerToUnannotatedMetadataMethod_AA1007()
        {
            string source = OwnerDeclaration + @"
class Test
{
    void M(Owner<Foo> owner)
    {
        System.GC.KeepAlive({|AA1007:owner|});
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source, strict: true);
        }

        /// <summary>
        /// Proves that standard mode treats the same metadata call as a borrow and reports nothing.
        /// </summary>
        [Fact]
        public async Task Standard_SameCall_Clean()
        {
            string source = OwnerDeclaration + @"
class Test
{
    void M(Owner<Foo> owner)
    {
        System.GC.KeepAlive(owner);
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        private const string OwnerDeclaration = @"
using AnointedAutomation.Ownership;

sealed class Foo { }
";
    }
}
