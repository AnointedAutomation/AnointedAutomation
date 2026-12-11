// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0005 reports a catch that neither logs at Warning or higher nor rethrows, and that each compliant
    /// shape the regex reference misread is accepted by design.
    /// </summary>
    public class CatchMustLogAnalyzerTests
    {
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

        /// <summary>
        /// Proves a typed-result return that carries the exception is compliant.
        /// </summary>
        [Fact]
        public async Task ReturnResultWithTheException_NoDiagnostic()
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
        /// Proves a typed-result object initializer that carries the message is compliant.
        /// </summary>
        [Fact]
        public async Task ReturnObjectWithTheMessage_NoDiagnostic()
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
        /// Proves assigning the exception to a field is compliant, because the caller can act on it later.
        /// </summary>
        [Fact]
        public async Task AssignTheExceptionToAField_NoDiagnostic()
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
        /// Proves the exception-flow allowance can be turned off, so the same catch reports.
        /// </summary>
        [Fact]
        public async Task ExceptionFlowOff_Reports()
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
        /// Proves a delegation to a same-assembly helper two calls deep is compliant at the default depth.
        /// </summary>
        [Fact]
        public async Task DelegationTwoDeep_NoDiagnostic()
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
        public async Task DelegationThreeDeep_ReportsAtTheDefaultDepth()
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
        /// Proves console error output counts in an assembly that matches the configured glob.
        /// </summary>
        [Fact]
        public async Task StderrInAMatchingAssembly_NoDiagnostic()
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
        public async Task StderrInAnotherAssembly_Reports()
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
        /// Proves a no-oracle catch that returns a constant without touching the exception is compliant.
        /// </summary>
        [Fact]
        public async Task NoOracleNamespace_NoDiagnostic()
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
        public async Task NoOracleNamespaceUsingTheException_Reports()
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
    }
}
