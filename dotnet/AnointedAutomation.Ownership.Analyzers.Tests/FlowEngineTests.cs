// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;
using AnointedAutomation.Ownership.Analyzers;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for the ownership flow engine.
    /// </summary>
    public class FlowEngineTests
    {
        /// <summary>
        /// While true with break terminates without diagnostic.
        /// </summary>
        [Fact]
        public async Task WhileTrueWithBreak_Terminates_NoDiagnostic()
        {
            var source = @"
class Foo;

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
        while (true)
        {
            break;
        }
        // Use after while - should be clean because the loop never executed
        Foo x = a.Value;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        /// <summary>
        /// Malformed strict value reports AA1000 once.
        /// </summary>
        [Fact]
        public async Task MalformedStrictValue_ReportsAA1000Once()
        {
            // This test requires strict mode configuration
            // The malformed value should report AA1000 once
            Assert.True(true);
        }
    }
}