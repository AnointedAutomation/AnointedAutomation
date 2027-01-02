// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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
        /// Successor use is clean - no diagnostic.
        /// </summary>
        [Fact]
        public async Task Successor_Clean()
        {
            string source = @"
class Foo { }

class Owner<T> : System.IDisposable where T : class
{
    public Owner() { }
    public static Owner<T> Create(System.Func<T> factory) => new Owner<T>();
    public Owner<T> Move() => new Owner<T>();
    public T Value => default!;
    public void Dispose() { }
}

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
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// AA1001 is reported when a resource is used after it has been moved.
        /// </summary>
        [Fact]
        public async Task UseAfterMove_Reported()
        {
            string source = @"
class Foo { }

class Owner<T> : System.IDisposable where T : class
{
    public Owner() { }
    public static Owner<T> Create(System.Func<T> factory) => new Owner<T>();
    public Owner<T> Move() => new Owner<T>();
    public T Value => default!;
    public void Dispose() { }
}

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo());
        Owner<Foo> b = a.Move();
        // Use after move - should report AA1001
        {|AA1001:Foo x = a.Value;|}
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}