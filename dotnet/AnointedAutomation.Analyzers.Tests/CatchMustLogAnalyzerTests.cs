// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0005 reports a catch that neither logs at Warning or higher nor rethrows, and that each compliant
    /// shape the regex reference misread is accepted by design.
    /// </summary>
    public class CatchMustLogAnalyzerTests
    {

        private const string MicrosoftLoggingStub = @"namespace Microsoft.Extensions.Logging
{
    public enum LogLevel
    {
        Trace,
        Debug,
        Information,
        Warning,
        Error,
        Critical,
        None
    }

    public interface ILogger
    {
        void Log(LogLevel logLevel, string message);
    }

    public static class LoggerExtensions
    {
        public static void LogWarning(this ILogger logger, string message)
        {
        }

        public static void LogError(this ILogger logger, System.Exception exception, string message)
        {
        }

        public static void LogCritical(this ILogger logger, System.Exception exception, string message)
        {
        }
    }
}

";
        private const string Stub = @"namespace AnointedAutomation.Optimization.Logging
{
    public sealed class LogMessage
    {
        public static LogMessage Warning(string message) { return new LogMessage(); }
        public static LogMessage Error(string message, System.Exception exception) { return new LogMessage(); }
        public static LogMessage Critical(string message) { return new LogMessage(); }
        public static LogMessage Info(string message) { return new LogMessage(); }
    }
}

";

        /// <summary>
        /// Proves the exception-flow allowance can be turned off, so the same catch reports.
        /// </summary>
        [Fact]
        public async Task AllowFlowToResultFalse_Reports()
        {
            string source = @"class Result
{
    public static Result Fail(System.Exception exception) { return new Result(); }
}

class C
{
    Result M()
    {
        try
        {
            return Result.Fail(new System.Exception());
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            return Result.Fail(ex);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.allow_exception_flow_to_result = false");
        }

        /// <summary>
        /// Proves both branches of an <c>if/else</c> logging is compliant.
        /// </summary>
        [Fact]
        public async Task BothBranchesLog_NoDiagnostic()
        {
            string source = Stub + @"class C
{
    void M(bool verbose)
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            if (verbose)
            {
                AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
            }
            else
            {
                AnointedAutomation.Optimization.Logging.LogMessage.Error(""failed"", ex);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a single <c>if</c> branch that logs does not count, because the other branch is silent.
        /// </summary>
        [Fact]
        public async Task CatchThatLogsInOneBranchOnly_Reports()
        {
            string source = Stub + @"class C
{
    void M(bool verbose)
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            if (verbose)
            {
                AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a log call inside a lambda does not count, because the lambda may never run.
        /// </summary>
        [Fact]
        public async Task CatchThatLogsOnlyInsideALambda_Reports()
        {
            string source = "using System;\n\n" + Stub + @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            Action log = () => AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a catch that only assigns a local reports.
        /// </summary>
        [Fact]
        public async Task CatchThatOnlyAssigns_Reports()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            string message = ex.Message;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves an informational log does not count: only Warning or higher does.
        /// </summary>
        [Fact]
        public async Task CatchThatOnlyLogsInfo_Reports()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            AnointedAutomation.Optimization.Logging.LogMessage.Info(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a catch that only returns a value reports, because a return value is not a log.
        /// </summary>
        [Fact]
        public async Task CatchThatOnlyReturns_Reports()
        {
            string source = @"class C
{
    bool M()
    {
        try
        {
            return true;
        }
        {|AA0005:catch|}
        {
            return false;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves console output is not a configured logger, so it reports.
        /// </summary>
        [Fact]
        public async Task CatchThatOnlyWritesConsole_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            System.Console.WriteLine(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a new exception that drops the inner one reports, because the cause is lost.
        /// </summary>
        [Fact]
        public async Task CatchThatThrowsWithoutTheInnerException_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            throw new System.InvalidOperationException(""failed"");
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves console error output counts in an assembly that matches the configured glob.
        /// </summary>
        [Fact]
        public async Task ConsoleErrorInCliAssembly_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            System.Console.Error.WriteLine(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.stderr_assemblies = *.Cli",
                assemblyName: "Tool.Cli");
        }

        /// <summary>
        /// Proves the stderr allowance does not apply to an assembly the globs do not match.
        /// </summary>
        [Fact]
        public async Task ConsoleErrorOutsideCli_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            System.Console.Error.WriteLine(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.stderr_assemblies = *.Cli",
                assemblyName: "Tool.Web");
        }

        /// <summary>
        /// Proves a Critical log is compliant too, completing the Warning, Error and Critical set.
        /// </summary>
        [Fact]
        public async Task CriticalLog_NoDiagnostic()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            AnointedAutomation.Optimization.Logging.LogMessage.Critical(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves the no-oracle allowance applies only to a listed namespace: the same constant-only catch reports when
        /// the option names another namespace.
        /// </summary>
        [Fact]
        public async Task CryptoNamespaceNotListed_Reports()
        {
            string source = @"namespace AnointedAutomation.Cryptography
{
    public static class Decryptor
    {
        public static bool TryOpen()
        {
            try
            {
                return true;
            }
            {|AA0005:catch|}
            {
                return false;
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.no_oracle_namespaces = AnointedAutomation.Logging");
        }

        /// <summary>
        /// Proves a no-oracle catch that returns a constant without touching the exception is compliant.
        /// </summary>
        [Fact]
        public async Task CryptoReturnFalse_NoDiagnostic()
        {
            string source = @"namespace AnointedAutomation.Cryptography
{
    public static class Decryptor
    {
        public static bool TryOpen()
        {
            try
            {
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.no_oracle_namespaces = AnointedAutomation.Cryptography");
        }

        /// <summary>
        /// Proves a no-oracle catch that reads the exception still reports, because the reason would leak.
        /// </summary>
        [Fact]
        public async Task CryptoUsesExceptionVariable_Reports()
        {
            string source = @"namespace AnointedAutomation.Cryptography
{
    public static class Decryptor
    {
        public static bool TryOpen()
        {
            try
            {
                return true;
            }
            {|AA0005:catch|} (System.Exception ex)
            {
                string reason = ex.Message;
                return false;
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.no_oracle_namespaces = AnointedAutomation.Cryptography");
        }

        /// <summary>
        /// Proves the same call reports when <c>aa0005.logger_methods</c> does not name it: the option replaces the
        /// default list.
        /// </summary>
        [Fact]
        public async Task CustomLoggerMethodWithoutTheOption_Reports()
        {
            string source = @"static class MyLog
{
    public static void Warn(string message)
    {
    }
}

class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            MyLog.Warn(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>aa0005.logger_methods</c> adds a logger method of another library: the configured method counts.
        /// </summary>
        [Fact]
        public async Task CustomLoggerMethod_NoDiagnostic()
        {
            string source = @"static class MyLog
{
    public static void Warn(string message)
    {
    }
}

class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            MyLog.Warn(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.logger_methods = MyLog.Warn");
        }

        /// <summary>
        /// Proves a delegation cycle reports instead of recursing forever: no helper in the cycle logs or rethrows, so
        /// the catch is silent even though the depth limit stops the walk.
        /// </summary>
        [Fact]
        public async Task DelegationCycle_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            First(ex);
        }
    }

    void First(System.Exception ex)
    {
        Second(ex);
    }

    void Second(System.Exception ex)
    {
        First(ex);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a delegation one call deep is compliant, the shallow end of the default depth.
        /// </summary>
        [Fact]
        public async Task DelegationDepth1_NoDiagnostic()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            Handle(ex);
        }
    }

    void Handle(System.Exception ex)
    {
        AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a delegation to a same-assembly helper two calls deep is compliant at the default depth.
        /// </summary>
        [Fact]
        public async Task DelegationDepth2_NoDiagnostic()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            First(ex);
        }
    }

    void First(System.Exception ex)
    {
        Second(ex);
    }

    void Second(System.Exception ex)
    {
        AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a delegation three calls deep is beyond the default depth and reports.
        /// </summary>
        [Fact]
        public async Task DelegationDepth3_DefaultOption_Reports()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            First(ex);
        }
    }

    void First(System.Exception ex)
    {
        Second(ex);
    }

    void Second(System.Exception ex)
    {
        Third(ex);
    }

    void Third(System.Exception ex)
    {
        AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves the depth is configurable, so the same three-deep chain is accepted at depth 3.
        /// </summary>
        [Fact]
        public async Task DelegationThreeDeep_NoDiagnosticWithDepthThree()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            First(ex);
        }
    }

    void First(System.Exception ex)
    {
        Second(ex);
    }

    void Second(System.Exception ex)
    {
        Third(ex);
    }

    void Third(System.Exception ex)
    {
        AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source, settings: "aa0005.max_delegation_depth = 3");
        }

        /// <summary>
        /// Proves an empty catch is left to AA0006, so one break yields one diagnostic.
        /// </summary>
        [Fact]
        public async Task EmptyCatch_NoDiagnosticFromThisAnalyzer()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves an Error log that carries the exception is compliant.
        /// </summary>
        [Fact]
        public async Task ErrorLog_NoDiagnostic()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            AnointedAutomation.Optimization.Logging.LogMessage.Error(""failed"", ex);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves assigning the exception to a field is compliant, because the caller can act on it later.
        /// </summary>
        [Fact]
        public async Task FieldAssignedFromException_NoDiagnostic()
        {
            string source = @"class C
{
    private System.Exception? lastError;

    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            lastError = ex;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves generated code is never reported.
        /// </summary>
        [Fact]
        public async Task GeneratedFile_NoDiagnostic()
        {
            string source = @"// <auto-generated/>
class C
{
    void M()
    {
        try
        {
        }
        catch
        {
            return;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves every entry of a multi-entry ignored list is honoured, not only the first.
        /// </summary>
        [Fact]
        public async Task IgnoredExceptionTypesList_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.OperationCanceledException)
        {
            return;
        }

        try
        {
        }
        catch (System.TimeoutException)
        {
            return;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.ignored_exception_types = System.OperationCanceledException,System.TimeoutException");
        }

        /// <summary>
        /// Proves the ignored list is off by default: the same catches report without the option.
        /// </summary>
        [Fact]
        public async Task IgnoredExceptionTypesWithoutTheOption_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.OperationCanceledException)
        {
            return;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves an ignored exception type is skipped.
        /// </summary>
        [Fact]
        public async Task IgnoredExceptionType_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.OperationCanceledException)
        {
            return;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.ignored_exception_types = System.OperationCanceledException");
        }

        /// <summary>
        /// Proves a helper in another assembly is accepted when it is listed.
        /// </summary>
        [Fact]
        public async Task ListedExternalHelper_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            System.Console.WriteLine(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.logging_helpers = System.Console.WriteLine");
        }

        /// <summary>
        /// Proves a configured logger called below Warning reports: the level, not the method name, decides.
        /// </summary>
        [Fact]
        public async Task LogAtInformationLevel_Reports()
        {
            string source = MicrosoftLoggingStub + @"class C
{
    void M(Microsoft.Extensions.Logging.ILogger logger)
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            logger.Log(Microsoft.Extensions.Logging.LogLevel.Information, ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>ILogger.Log</c> with a constant <c>LogLevel.Warning</c> counts, because the severity parameter is
        /// recognised by its type rather than its name.
        /// </summary>
        [Fact]
        public async Task LogAtWarningLevel_NoDiagnostic()
        {
            string source = MicrosoftLoggingStub + @"class C
{
    void M(Microsoft.Extensions.Logging.ILogger logger)
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            logger.Log(Microsoft.Extensions.Logging.LogLevel.Warning, ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves the Microsoft logging extension counts: <c>logger.LogError(ex, ...)</c> logs at Error.
        /// </summary>
        [Fact]
        public async Task LogErrorExtension_NoDiagnostic()
        {
            string source = "using Microsoft.Extensions.Logging;\n\n" + MicrosoftLoggingStub + @"class C
{
    void M(Microsoft.Extensions.Logging.ILogger logger)
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            logger.LogError(ex, ""failed"");
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a log call in the exception filter is compliant.
        /// </summary>
        [Fact]
        public async Task LogInTheFilter_NoDiagnostic()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex) when (AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message) != null)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a malformed <c>aa0005.max_delegation_depth</c> is not ignored: AA9000 names the key and the value,
        /// and reporting it does not crash the analyzer (the descriptor is in <c>SupportedDiagnostics</c>).
        /// </summary>
        [Fact]
        public async Task MalformedMaxDelegationDepthOption_ReportsAA9000()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            System.Console.WriteLine(ex.Message);
        }
    }
}";

            CSharpAnalyzerTest<CatchMustLogAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<CatchMustLogAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };

            test.TestState.AnalyzerConfigFiles.Add((
                "/.editorconfig",
                AnalyzerTest.EditorConfigHeader
                    + "aa0005.max_delegation_depth = many\ndotnet_diagnostic.AA0005.severity = none"));
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.InvalidOption, DiagnosticSeverity.Error)
                    .WithArguments(CatchMustLogAnalyzer.MaxDelegationDepthKey, "many"));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves a depth of 0 turns delegation off, so a helper chain that is compliant at the default depth reports.
        /// </summary>
        [Fact]
        public async Task MaxDepthZero_Reports()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            First(ex);
        }
    }

    void First(System.Exception ex)
    {
        Second(ex);
    }

    void Second(System.Exception ex)
    {
        AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source, settings: "aa0005.max_delegation_depth = 0");
        }

        /// <summary>
        /// Proves AA0005 ships no code fix: the right log line for a catch is a design choice, so a fix would offer a
        /// guess instead of the message and id a person must choose.
        /// </summary>
        [Fact]
        public void NoCodeFixProvider_ForAA0005()
        {
            Assert.False(
                CodeFixProviders.HasProvider(DiagnosticIds.Rule5),
                "Expected no code-fix provider for AA0005");
        }

        /// <summary>
        /// Proves a level computed at run time counts as compliant, because the analyzer cannot judge it.
        /// </summary>
        [Fact]
        public async Task NonConstantLogLevel_NoDiagnostic()
        {
            string source = MicrosoftLoggingStub + @"class C
{
    void M(Microsoft.Extensions.Logging.ILogger logger, Microsoft.Extensions.Logging.LogLevel level)
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            logger.Log(level, ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves passing the caught exception as a <c>ref</c> argument is compliant, because the callee shares the
        /// exception with the caller instead of one side keeping it silent.
        /// </summary>
        [Fact]
        public async Task OutParameterGetsException_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            Replace(ref ex);
        }
    }

    static void Replace(ref System.Exception ex)
    {
        ex = new System.Exception();
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a bare rethrow is compliant.
        /// </summary>
        [Fact]
        public async Task Rethrow_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch
        {
            throw;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a typed-result object initializer that carries the message is compliant.
        /// </summary>
        [Fact]
        public async Task ReturnObjectWithMessage_NoDiagnostic()
        {
            string source = @"class Response
{
    public string Error { get; set; } = """";
}

class C
{
    Response M()
    {
        try
        {
            return new Response();
        }
        catch (System.Exception ex)
        {
            return new Response { Error = ex.Message };
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a typed-result return that carries the exception is compliant.
        /// </summary>
        [Fact]
        public async Task ReturnResultFailWithException_NoDiagnostic()
        {
            string source = @"class Result
{
    public static Result Fail(System.Exception exception) { return new Result(); }
}

class C
{
    Result M()
    {
        try
        {
            return Result.Fail(new System.Exception());
        }
        catch (System.Exception ex)
        {
            return Result.Fail(ex);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves the assembly glob ignores case, so a repository that spells its assembly name in another case still
        /// counts its console error output.
        /// </summary>
        /// <param name="pattern">The allowed assembly glob.</param>
        /// <param name="assemblyName">The assembly being analyzed.</param>
        [Theory]
        [InlineData("*.cli", "Tool.Cli")]
        [InlineData("To**ol*.C*i", "Tool.Cli")]
        [InlineData("A*B*B*Z", "AbbbZ")]
        [InlineData("*", "Tool.Cli")]
        [InlineData("Tool.Cli", "Tool.Cli")]
        public async Task StderrGlobIsCaseInsensitive_NoDiagnostic(string pattern, string assemblyName)
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            System.Console.Error.WriteLine(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.stderr_assemblies = " + pattern,
                assemblyName: assemblyName);
        }

        /// <summary>
        /// Proves <c>*</c> is the only wildcard: a <c>?</c> in the glob stands for itself, so it does not match another
        /// character and the catch reports.
        /// </summary>
        /// <param name="pattern">The allowed assembly glob.</param>
        /// <param name="assemblyName">The assembly being analyzed.</param>
        [Theory]
        [InlineData("Tool?.Cli", "ToolX.Cli")]
        [InlineData("abc*bc", "abc")]
        [InlineData("*.Cli", "Tool.Cli.Other")]
        [InlineData("Tool.*", "MyTool.Cli")]
        [InlineData("a*b*c", "acb")]
        public async Task StderrGlobTreatsQuestionMarkAsLiteral_Reports(string pattern, string assemblyName)
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            System.Console.Error.WriteLine(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(
                source,
                settings: "aa0005.stderr_assemblies = " + pattern,
                assemblyName: assemblyName);
        }

        /// <summary>
        /// Proves a <c>switch</c> whose every case, the default one included, logs at Warning or higher is compliant, so
        /// a catch that branches on the exception is accepted when each branch keeps the evidence.
        /// </summary>
        [Fact]
        public async Task SwitchAllCasesLog_NoDiagnostic()
        {
            string source = Stub + @"class C
{
    void M(int kind)
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            switch (kind)
            {
                case 1:
                    AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
                    break;
                default:
                    AnointedAutomation.Optimization.Logging.LogMessage.Error(""failed"", ex);
                    break;
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a switch section is judged like an if branch: a case that logs inside a single <c>if</c> and has no
        /// <c>else</c> reports, because the other path through the case is silent.
        /// </summary>
        [Fact]
        public async Task SwitchSectionSingleIfBranchLogs_Reports()
        {
            string source = Stub + @"class C
{
    void M(int kind, bool verbose)
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            switch (kind)
            {
                case 1:
                    if (verbose)
                    {
                        AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
                    }

                    break;
                default:
                    AnointedAutomation.Optimization.Logging.LogMessage.Error(""failed"", ex);
                    break;
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a <c>switch</c> without a <c>default</c> case reports: a value no case names runs no log at all, so
        /// every named case logging proves nothing about the catch.
        /// </summary>
        [Fact]
        public async Task SwitchWithoutDefault_Reports()
        {
            string source = Stub + @"class C
{
    void M(int kind)
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            switch (kind)
            {
                case 1:
                    AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
                    break;
                case 2:
                    AnointedAutomation.Optimization.Logging.LogMessage.Error(""failed"", ex);
                    break;
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves wrapping that keeps only the message reports: a new exception built from <c>ex.Message</c> has lost
        /// the cause, so it is not a rethrow that preserves the inner exception.
        /// </summary>
        [Fact]
        public async Task ThrowNewWithOnlyTheMessage_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0005:catch|} (System.Exception ex)
        {
            throw new System.InvalidOperationException(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves rethrowing the caught variable is compliant.
        /// </summary>
        [Fact]
        public async Task ThrowTheCaughtException_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            throw ex;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves a Warning log is compliant.
        /// </summary>
        [Fact]
        public async Task WarningLog_NoDiagnostic()
        {
            string source = Stub + @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            AnointedAutomation.Optimization.Logging.LogMessage.Warning(ex.Message);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }

        /// <summary>
        /// Proves wrapping that keeps the inner exception is compliant.
        /// </summary>
        [Fact]
        public async Task WrapKeepingTheInnerException_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.Exception ex)
        {
            throw new System.InvalidOperationException(""failed"", ex);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CatchMustLogAnalyzer>(source);
        }
    }
}
