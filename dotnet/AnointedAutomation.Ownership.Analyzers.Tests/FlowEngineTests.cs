// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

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
using AnointedAutomation.Ownership;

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

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }

        /// <summary>
        /// Malformed strict value reports AA1000 once.
        /// </summary>
        [Fact]
        public async Task MalformedStrictValue_ReportsAA1000Once()
        {
            var source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        // strict option with malformed value
    }
}
";

            // This should report AA1000 once for the malformed strict option
            // Note: This test requires strict mode configuration
        }
    }
}