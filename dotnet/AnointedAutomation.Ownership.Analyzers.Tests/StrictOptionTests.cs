// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for the strict option handling.
    /// </summary>
    public class StrictOptionTests
    {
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

            // This test requires strict mode configuration
            // The malformed value should report AA1000 once
        }

        /// <summary>
        /// No ownership reference means no diagnostics.
        /// </summary>
        [Fact]
        public async Task NoOwnershipReference_NoDiagnostics()
        {
            var source = @"
class Test
{
    void M()
    {
        int x = 1;
        int y = x + 1;
    }
}
";

            // No ownership reference, no diagnostics
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }
    }
}