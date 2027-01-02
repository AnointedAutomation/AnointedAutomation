// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0021 reports logic-bearing public types missing a paired test file when enforcement is enabled.
    /// </summary>
    public class TestPresenceAnalyzerTests
    {
        private const string Settings = "anointed_automation.test_sufficiency = true\n";

        /// <summary>Proves a logic-bearing public type is reported when no paired test file exists.</summary>
        [Fact]
        public async Task LogicType_NoPairedTest_Reports()
        {
            string source = @"namespace Sample;
public class {|AA0021:Worker|}
{
    public int Run(int value) { return value + 1; }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<TestPresenceAnalyzer>(source, Settings, "Sample");
        }

        /// <summary>Proves a plain data type is exempt.</summary>
        [Fact]
        public async Task PlainDataType_NoDiagnostic()
        {
            string source = @"namespace Sample;
public class Person
{
    public string Name { get; set; }
    public int Age { get; set; }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<TestPresenceAnalyzer>(source, Settings, "Sample");
        }

        /// <summary>Proves a record is exempt.</summary>
        [Fact]
        public async Task Record_NoDiagnostic()
        {
            string source = @"namespace Sample;
public record Person { public string Name { get; set; } public int Age { get; set; } }";
            await AnalyzerTest.VerifyAnalyzerAsync<TestPresenceAnalyzer>(source, Settings, "Sample");
        }

        /// <summary>Proves a type with no logic-bearing public member is not reported.</summary>
        [Fact]
        public async Task NoLogicMembers_NoDiagnostic()
        {
            string source = @"namespace Sample;
public class Constants
{
    public const int Max = 1;
}";
            await AnalyzerTest.VerifyAnalyzerAsync<TestPresenceAnalyzer>(source, Settings, "Sample");
        }

        /// <summary>Proves the rule is off by default.</summary>
        [Fact]
        public async Task NotEnabled_NoDiagnostic()
        {
            string source = @"namespace Sample;
public class Worker
{
    public int Run(int value) { return value + 1; }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<TestPresenceAnalyzer>(source);
        }
    }
}
