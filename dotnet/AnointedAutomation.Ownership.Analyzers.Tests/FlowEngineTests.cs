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
            string source = @"
using AnointedAutomation.Ownership;

class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), f => { });
        while (true)
        {
            break;
        }
        Foo x = a.Value;
        a.Dispose();
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}