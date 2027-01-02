// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0022 reports test methods missing a foundation reference when enforcement is enabled.
    /// </summary>
    public class FoundationTagAnalyzerTests
    {
        private const string Settings = "anointed_automation.test_sufficiency = true\n";

        private const string Stubs = @"namespace Xunit {
public class FactAttribute : System.Attribute {}
public class TheoryAttribute : System.Attribute {}
}
namespace Sample {
public sealed class FoundationAttribute : System.Attribute { public FoundationAttribute(string value) {} }
}
";

        /// <summary>Proves a Fact method without foundation is reported.</summary>
        [Fact]
        public async Task FactWithoutFoundation_Reports()
        {
            string source = Stubs + @"
namespace Tests;
public class WorkerTests {
    [Xunit.Fact]
    public void {|AA0022:Works|}() { }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<FoundationTagAnalyzer>(source, Settings, "Sample.Tests");
        }

        /// <summary>Proves a Foundation attribute satisfies the rule.</summary>
        [Fact]
        public async Task FactWithFoundationAttribute_NoDiagnostic()
        {
            string source = Stubs + @"
namespace Tests;
public class WorkerTests {
    [Sample.Foundation(""spec: issue #1"")]
    [Xunit.Fact]
    public void Works() { }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<FoundationTagAnalyzer>(source, Settings, "Sample.Tests");
        }

        /// <summary>Proves a foundation doc tag satisfies the rule.</summary>
        [Fact]
        public async Task FactWithFoundationDocTag_NoDiagnostic()
        {
            string source = Stubs + @"
namespace Tests;
public class WorkerTests {
    /// <foundation>spec: issue #1</foundation>
    [Xunit.Fact]
    public void Works() { }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<FoundationTagAnalyzer>(source, Settings, "Sample.Tests");
        }

        /// <summary>Proves non-test methods are ignored.</summary>
        [Fact]
        public async Task NonTestMethod_NoDiagnostic()
        {
            string source = Stubs + @"
namespace Tests;
public class WorkerTests {
    public void Helper() { }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<FoundationTagAnalyzer>(source, Settings, "Sample.Tests");
        }

        /// <summary>Proves the rule is off by default.</summary>
        [Fact]
        public async Task NotEnabled_NoDiagnostic()
        {
            string source = Stubs + @"
namespace Tests;
public class WorkerTests {
    [Xunit.Fact]
    public void Works() { }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<FoundationTagAnalyzer>(source);
        }
    }
}
