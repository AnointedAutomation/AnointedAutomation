// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>Proves AA0035 reports logic-bearing public types missing a paired test file when enforcement is enabled.</summary>
    public class TestPresenceAnalyzerTests
    {
        private const string Settings = "anointed_automation.test_sufficiency = true\n";

        /// <summary>Proves a logic-bearing public type is reported when no paired test file exists.</summary>
        [Fact]
        public async Task LogicType_NoPairedTest_Reports()
        {
            string source = @"namespace Sample;
public class {|AA0035:Worker|}
{
    public int Run(int value) { return value + 1; }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<TestPresenceAnalyzer>(source, Settings, "Sample");
        }

        /// <summary>
        /// Proves a logic-bearing public type with a sibling <c>WorkerTests.cs</c> supplied as an additional file is
        /// not reported: the analyzer looks for the paired test instead of always flagging the type.
        /// </summary>
        [Fact]
        public async Task LogicType_WithPairedTest_DoesNotReport()
        {
            string source = @"namespace Sample;
public class Worker
{
    public int Run(int value) { return value + 1; }
}";

            CSharpAnalyzerTest<TestPresenceAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TestPresenceAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };
            test.TestState.AnalyzerConfigFiles.Add((
                "/.editorconfig",
                AnalyzerTest.EditorConfigHeader + Settings));
            test.TestState.AdditionalFiles.Add(("WorkerTests.cs", "namespace Sample; public class WorkerTests { }"));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves the rule stays quiet in a test project, so <c>WorkerTests</c> is not told to add <c>WorkerTestsTests.cs</c>.
        /// </summary>
        [Fact]
        public async Task TestProject_NoDiagnostic()
        {
            string source = @"namespace Sample;
public class WorkerTests
{
    public int Run(int value) { return value + 1; }
}";

            await AnalyzerTest.VerifyAnalyzerWithGlobalConfigAsync<TestPresenceAnalyzer>(
                source,
                "build_property.IsTestProject = true\n");
        }

        /// <summary>
        /// Proves a plain data type is exempt.
        /// </summary>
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

        /// <summary>
        /// Proves a malformed <c>build_property.EnforceTestSufficiency</c> is not ignored: AA9000 names the key and
        /// the value, and the rule stays off instead of silently skipping the check.
        /// </summary>
        [Fact]
        public async Task MalformedEnforcementProperty_ReportsAA9000()
        {
            string source = @"namespace Sample;
public class Worker
{
    public int Run(int value) { return value + 1; }
}";

            CSharpAnalyzerTest<TestPresenceAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TestPresenceAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };

            test.TestState.AnalyzerConfigFiles.Add((
                "/.globalconfig",
                "is_global = true\nbuild_property.EnforceTestSufficiency = yes\n"));
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.InvalidOption, DiagnosticSeverity.Error)
                    .WithArguments(TestSufficiency.EnforcePropertyKey, "yes"));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves a malformed <c>anointed_automation.test_sufficiency</c> is not ignored: AA9000 names the key and
        /// the value, and the rule stays off instead of silently skipping the check.
        /// </summary>
        [Fact]
        public async Task MalformedEnforcementOption_ReportsAA9000()
        {
            string source = @"namespace Sample;
public class Worker
{
    public int Run(int value) { return value + 1; }
}";

            CSharpAnalyzerTest<TestPresenceAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TestPresenceAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };

            test.TestState.AnalyzerConfigFiles.Add((
                "/.editorconfig",
                AnalyzerTest.EditorConfigHeader + "anointed_automation.test_sufficiency = yes\n"));
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.InvalidOption, DiagnosticSeverity.Error)
                    .WithArguments(TestSufficiency.EnforceOptionKey, "yes"));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }
    }
}
