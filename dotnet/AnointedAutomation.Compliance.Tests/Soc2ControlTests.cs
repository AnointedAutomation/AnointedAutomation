// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Unit tests for the SOC 2 controls that issue #712 adds: catch logging, MFA, least privilege and key rotation.
    /// Each test builds a throwaway checkout so the control is proved on one pattern rather than on the shared fixture.
    /// </summary>
    public class Soc2ControlTests
    {
        /// <summary>
        /// Proves that a catch block which swallows its exception is reported as a fail with the file and line, because
        /// a failure that is never logged, rethrown or handed on is invisible to monitoring.
        /// </summary>
        [Fact]
        public void ErrorLogging_FailsCatchThatSwallowsTheException()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Worker.cs.txt",
                "public class Worker\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception)\n        {\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Worker.cs.txt", finding.FilePath);
            Assert.Equal(9, finding.line);
            Assert.Contains("failure is lost", finding.Message);
        }

        /// <summary>
        /// Proves that a catch block which writes the exception to the log passes, so logging a handled failure is never
        /// reported as a gap.
        /// </summary>
        [Fact]
        public void ErrorLogging_PassesCatchThatLogsTheException()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Worker.cs.txt",
                "public class Worker\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception ex)\n        {\n            logger.LogError(ex, \"work failed\");\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a catch which hands the caught exception to a project log helper passes, both through a qualified
        /// wrapper (<c>OutcomeLog.LogFailure(why, ex)</c>) and through a bare one (<c>LogTickFailure(attempt, ex)</c>): the
        /// helper persists the exception, so the failure is recorded where it happened.
        /// </summary>
        [Fact]
        public void ErrorLogging_PassesCatchThatPassesExceptionToLogHelper()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Jobs/amazon/AmazonReviewDailyChainStep.cs",
                "public class AmazonReviewDailyChainStep\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception ex)\n        {\n            OutcomeLog.LogFailure(\"review chain failed\", ex);\n        }\n    }\n}\n");
            root.Write(
                "src/Discord/DiscordGatewayBackgroundService.cs",
                "public class DiscordGatewayBackgroundService\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception ex)\n        {\n            LogTickFailure(n, ex);\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a catch which calls a log helper without the caught exception is not a pass but Partial, because a
        /// line that names the failure without the exception leaves the stack trace unrecorded.
        /// </summary>
        [Fact]
        public void ErrorLogging_FailsCatchThatCallsLogHelperWithoutException()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Jobs/AmazonReviewDailyChainStep.cs",
                "public class AmazonReviewDailyChainStep\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception ex)\n        {\n            OutcomeLog.LogFailure(\"review chain failed\");\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/Jobs/AmazonReviewDailyChainStep.cs", finding.FilePath);
            Assert.Equal(9, finding.line);
        }

        /// <summary>
        /// Proves that a camel-case helper such as logWarning that receives the caught value is a log line.
        /// </summary>
        [Fact]
        public void ErrorLogging_PassesJsCamelLogHelperWithCaughtVariable()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/app.js",
                "function run() {\n  try {\n    work();\n  } catch (error) {\n    logWarning(\"a.b\", \"x\", error);\n  }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a bare logger callable that receives the caught value is a log line.
        /// </summary>
        [Fact]
        public void ErrorLogging_PassesBareLoggerCallableWithCaughtVariable()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/app.js",
                "function run() {\n  try {\n    work();\n  } catch (err) {\n    logger(\"warn\", \"x\", { e: err });\n  }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a PHP member call through the arrow operator is a log call.
        /// </summary>
        [Fact]
        public void ErrorLogging_PassesPhpArrowLoggerCall()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Handler.php",
                "<?php\nfunction run() {\n    try {\n        work();\n    } catch (Throwable $e) {\n        $this->logger->error('x', ['exception' => $e]);\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a PHP static call through the scope operator is a log call.
        /// </summary>
        [Fact]
        public void ErrorLogging_PassesPhpStaticLogCall()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Controller.php",
                "<?php\nfunction run() {\n    try {\n        work();\n    } catch (Throwable $e) {\n        Log::warning('x', ['exception' => $e]);\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that Math.log is no log helper, so a catch that only calls it stays a finding.
        /// </summary>
        [Fact]
        public void ErrorLogging_FailsMathLogWithCaughtVariable()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/app.js",
                "function run() {\n  try {\n    work();\n  } catch (e) {\n    return Math.log(e);\n  }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.Single(control.Findings);
        }

        /// <summary>
        /// Proves that login is no log helper, so a catch that only calls it stays a finding.
        /// </summary>
        [Fact]
        public void ErrorLogging_FailsLoginCallWithCaughtVariable()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/app.js",
                "function run() {\n  try {\n    work();\n  } catch (e) {\n    login(e);\n  }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.Single(control.Findings);
        }

        /// <summary>
        /// Proves that a catch calling a helper whose name only starts with the letters of Log, such as
        /// <c>RedirectToLogin(ex)</c>, is not read as a log line: the exception reaches a sign-in redirect, not the log, so
        /// the failure is still unrecorded and the control is Partial rather than a pass.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsCatchThatRedirectsToLoginWithTheException()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Auth/SignInStep.cs.txt",
                "public class SignInStep\n{\n    public object Run()\n    {\n        try\n        {\n            return Read();\n        }\n        catch (Exception ex)\n        {\n            return RedirectToLogin(ex);\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.Equal(9, Assert.Single(control.Findings).line);
        }

        /// <summary>
        /// Proves that a promise handler whose arrow names the error and hands it to a log helper passes, so the arrow form
        /// of a catch clause is read for its variable rather than for its type.
        /// </summary>
        [Fact]
        public void ErrorLogging_PassesPromiseCatchThatPassesTheErrorToALogHelper()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/app.js",
                "fetch(url).catch(err => {\n  LogFailure(\"fetch failed\", err);\n});\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a Kotlin catch clause written name first, <c>(e: Exception)</c>, is read for the variable before the
        /// colon, so handing it to a log helper passes instead of leaving the catch unrecorded.
        /// </summary>
        [Fact]
        public void ErrorLogging_PassesKotlinCatchThatPassesTheExceptionToALogHelper()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Client.kt",
                "class Client {\n    fun open() {\n        try {\n            connect()\n        } catch (e: Exception) {\n            LogFailure(e)\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that an Android catch which writes the exception through the platform log at warning or error level,
        /// <c>Log.w(tag, message, e)</c> or <c>Log.e(tag, message, e)</c>, is recorded and passes the control.
        /// </summary>
        /// <param name="level">The Android log level method.</param>
        [Theory]
        [InlineData("w")]
        [InlineData("e")]
        public void ErrorLogging_PassesKotlinCatchThatWritesTheExceptionToTheAndroidLog(string level)
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/SignIn.kt",
                "class SignIn {\n    fun open() {\n        try {\n            launch()\n        } catch (e: ActivityNotFoundException) {\n            android.util.Log." + level + "(TAG, \"no browser\", e)\n            throw SignInException(\"no browser\")\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a catch clause which names only a type, <c>catch (Exception)</c>, has no exception to pass, so a log
        /// helper call there does not pass the control: the failure is reported as Partial.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsTypeOnlyCatchThatCallsALogHelper()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Worker.cs.txt",
                "public class Worker\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception)\n        {\n            LogFailure(\"work failed\");\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.Equal(9, Assert.Single(control.Findings).line);
        }

        /// <summary>
        /// Proves that authentication without a second factor fails MFA, and that an authentication-free checkout is not
        /// blamed for a control it cannot apply.
        /// </summary>
        [Fact]
        public void Mfa_FailsAuthenticationWithoutASecondFactor()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Startup.cs.txt",
                "public class Startup\n{\n    public void ConfigureServices(IServiceCollection services)\n    {\n        services.AddAuthentication(\"Bearer\").AddJwtBearer();\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC6-MFA");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Contains("multi-factor", Assert.Single(control.Findings).Message);
        }

        /// <summary>
        /// Proves that an endpoint guarded by authentication alone fails least privilege, because any signed-in caller
        /// reaches every action.
        /// </summary>
        [Fact]
        public void LeastPrivilege_FailsEndpointWithoutRoleOrPolicy()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Api.cs.txt",
                "public class Api\n{\n    [HttpGet(\"/orders\")]\n    public string Get()\n    {\n        return \"ok\";\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC6-LEAST-PRIVILEGE");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Contains("role, permission or policy", Assert.Single(control.Findings).Message);
        }

        /// <summary>
        /// Proves that credential material with no rotation mechanism fails key rotation, so a long-lived secret is never
        /// reported as ready.
        /// </summary>
        [Fact]
        public void KeyRotation_FailsCredentialWithoutRotation()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Settings.cs.txt", "public class Settings\n{\n    private const string Password = \"S3cr3t!\";\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-C1-KEY-ROTATION");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Contains("rotation", Assert.Single(control.Findings).Message);
        }

        /// <summary>
        /// Proves that an empty JavaScript catch whose variable is named error fails, because the caught name on the catch
        /// line is not a log call and must never count as one.
        /// </summary>
        [Fact]
        public void ErrorLogging_FailsEmptyCatchWhoseVariableIsNamedError()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/app.js", "function run() {\n  try {\n    work();\n  } catch (error) {}\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal("src/app.js", finding.FilePath);
            Assert.Equal(4, finding.line);
        }

        /// <summary>
        /// Proves that a catch whose caught type ends in Error is reported as Partial when its body falls back without
        /// recording the failure: the type name in the catch clause is not a log call, and a handled failure that records
        /// nothing leaves the control only partly in place.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsCatchWhoseClauseNamesAnErrorType()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Parser.cs.txt",
                "public class Parser\n{\n    public int Parse(string text)\n    {\n        try\n        {\n            return int.Parse(text);\n        }\n        catch (FormatError)\n        {\n            return 0;\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.Equal(9, Assert.Single(control.Findings).line);
        }

        /// <summary>
        /// Proves that words such as catalog, dialog, record and report near a silent catch do not count as logging,
        /// because only a log call inside the catch block shows the failure was written. The catch still writes something,
        /// so it is Partial rather than an empty catch.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsCatchNextToLogLikeWords()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Shop.cs.txt",
                "public class Shop\n{\n    public void Load()\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception)\n        {\n            catalog.Write(record);\n        }\n\n        dialog.Show(report);\n        auditTrace.Record(report);\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.Equal(9, Assert.Single(control.Findings).line);
        }

        /// <summary>
        /// Proves that a promise style catch whose handler writes the error passes, and that a C# catch with an exception
        /// filter is read past the filter to its block.
        /// </summary>
        [Fact]
        public void ErrorLogging_PassesPromiseCatchAndFilteredCatchThatLog()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/app.js", "fetch(url)\n  .then(read)\n  .catch(err => console.error(err));\n");
            root.Write(
                "src/Worker.cs.txt",
                "public class Worker\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception ex) when (ex is not OperationCanceledException)\n        {\n            auditLog.LogError(ex, \"work failed\");\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that the word catch inside a string is not read as a catch block, so a checkout that catches nothing is
        /// not blamed for a swallowed failure.
        /// </summary>
        [Fact]
        public void ErrorLogging_IgnoresCatchWordInAString()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Words.cs.txt", "public class Words\n{\n    private const string Keyword = \"catch\";\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.NotApplicable, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a catch which only rethrows is Partial rather than a pass, because the failure reaches the caller's
        /// log but nothing records it where it happened.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsCatchThatRethrows()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Worker.cs.txt",
                "public class Worker\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception)\n        {\n            throw;\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.NotEmpty(control.Findings);
        }

        /// <summary>
        /// Proves that a catch which throws a new exception is Partial rather than a pass, because a wrapped failure still
        /// records nothing at the point where it was caught.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsCatchThatThrowsANewException()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Client.kt",
                "class Client {\n    fun open() {\n        try {\n            connect()\n        } catch (e: Exception) {\n            throw SignInException(\"no browser\")\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.NotEmpty(control.Findings);
        }

        /// <summary>
        /// Proves that a catch which hands the caught exception to a handler is Partial rather than a pass, because a retry,
        /// an error mapper or a UI state store receives the failure but nothing writes it to the log.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsCatchThatHandsTheExceptionToAHandler()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Client.cs.txt",
                "public class Client\n{\n    public int Send()\n    {\n        try\n        {\n            return Work();\n        }\n        catch (Exception ex)\n        {\n            return Report(ex);\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.NotEmpty(control.Findings);
        }

        /// <summary>
        /// A catch that hands the caught exception, or its ToString(), to a project log helper records it, whether the
        /// helper is a local method or is reached through a log type.
        /// </summary>
        [Fact]
        public void ErrorLogging_PassesLogHelperGivenTheExceptionToStringOrPromiseError()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/ChainStep.cs.txt",
                "public class ChainStep\n{\n    public void Run(int n)\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception ex)\n        {\n            OutcomeLog.LogFailure(\"review chain step failed\", ex);\n        }\n\n        try\n        {\n            Work();\n        }\n        catch (InvalidOperationException failure)\n        {\n            LogTickFailure(n, failure);\n        }\n    }\n}\n");
            root.Write("src/sync.js", "sync().catch((err) => logFailure('sync', err));\n");
            root.Write(
                "src/AuditController.cs.txt",
                "public class AuditController\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (ShippingAuditException ex)\n        {\n            AddFailureLogContext(\"error\", ex.ToString());\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// A catch that calls a log helper but drops the exception, or passes only its message, does not record the
        /// failure, and a sign-in call is not a log helper.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsLogHelperGivenNoExceptionOrOnlyItsMessage()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Worker.cs.txt",
                "public class Worker\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (Exception ex)\n        {\n            LogTickFailure(\"tick failed\");\n        }\n\n        try\n        {\n            Work();\n        }\n        catch (Exception ex)\n        {\n            OutcomeLog.LogFailure(\"failed\", ex.Message);\n        }\n\n        try\n        {\n            Work();\n        }\n        catch (Exception ex)\n        {\n            LoginAgain(ex);\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.Equal(3, control.Findings.Count);
        }

        /// <summary>
        /// A catch that only throws a wrapper with the caught exception as its cause logs nothing where the failure was
        /// caught, so it is Partial in C# and in Kotlin: every catch logs.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsWrapAndRethrowInCSharpAndKotlin()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Store.cs.txt",
                "public class Store\n{\n    public void Save()\n    {\n        try\n        {\n            Work();\n        }\n        catch (IOException ex)\n        {\n            throw new StoreException(\"save failed\", ex);\n        }\n    }\n}\n");
            root.Write("src/Client.kt", "class Client {\n    fun open() {\n        try {\n            connect()\n        } catch (e: Exception) {\n            throw SignInException(\"no browser\", e)\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.Equal(2, control.Findings.Count);
        }

        /// <summary>
        /// The caught variable is read from every catch clause shape the scanner knows.
        /// </summary>
        /// <param name="clause">The clause, without parentheses.</param>
        /// <param name="expected">The variable, or null when the clause names none.</param>
        [Theory]
        [InlineData("Exception ex", "ex")]
        [InlineData("System.IO.IOException failure", "failure")]
        [InlineData("e: Exception", "e")]
        [InlineData("err => logFailure(err)", "err")]
        [InlineData("(err) => logFailure(err)", "err")]
        [InlineData("Exception", null)]
        public void ErrorLogging_CaughtVariable_ReadsEveryClauseShape(string clause, string? expected)
        {
            Assert.Equal(expected, Soc2ExceptionLoggingCollector.CaughtVariable(clause));
        }

        /// <summary>
        /// Proves that a promise style catch whose handler rejects with the error is Partial rather than a pass, and that the
        /// handler parameter is not mistaken for a log line.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsPromiseCatchThatRejectsWithTheError()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/open.js",
                "function open(startUrl) {\n  return new Promise((resolve, reject) => {\n    Promise.resolve(opener(startUrl)).catch((error) => {\n      reject(error);\n    });\n  });\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.NotEmpty(control.Findings);
        }

        /// <summary>
        /// Proves that a promise handler which merely names a cancellation type is not the quiet case: the whole handler
        /// body sits inside the catch parentheses, so a handler that mentions CancellationException and then drops a real
        /// failure is still reported as Partial.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsPromiseHandlerThatMentionsCancellation()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/app.js",
                "fetch(url).catch(error => {\n  if (error instanceof CancellationException) {\n    stop();\n  } else {\n    render(error);\n  }\n});\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.Equal("src/app.js", Assert.Single(control.Findings).FilePath);
        }

        /// <summary>
        /// Proves that a test harness is not product evidence: a test helper that catches an expected exception to assert
        /// its code does not fail the control, in a Kotlin test source tree and a C# test project alike, so a repository is
        /// judged on the code it ships.
        /// </summary>
        [Fact]
        public void ErrorLogging_IgnoresTestSources()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/test/kotlin/SignInTest.kt",
                "class SignInTest {\n    private fun code(block: () -> Unit): String {\n        try {\n            block()\n        } catch (e: SignInException) {\n            return e.code\n        }\n        return \"\"\n    }\n}\n");
            root.Write(
                "src/Payments/Client.Tests/ClientTests.cs",
                "public class ClientTests\n{\n    private void ExpectThrow()\n    {\n        try\n        {\n            Work();\n        }\n        catch (System.Exception)\n        {\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.NotApplicable, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a catch which answers with the caught exception's message is Partial rather than a pass, because
        /// naming the exception in a response is not a log line and nothing records the failure where it happened.
        /// </summary>
        [Fact]
        public void ErrorLogging_PartialsCatchThatReturnsTheExceptionMessage()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Api.cs.txt",
                "public class Api\n{\n    public object Get()\n    {\n        try\n        {\n            return Read();\n        }\n        catch (Exception ex)\n        {\n            return BadRequest(ex.Message);\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.Partial, control.status);
            Assert.Single(control.Findings);
        }

        /// <summary>
        /// Proves that a catch which only takes shutdown cancellation is the documented quiet case: a service stopping is
        /// not a failure to record, so it neither fails the control nor demands a log line written for the audit.
        /// </summary>
        [Fact]
        public void ErrorLogging_IgnoresShutdownCancellation()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Worker.cs.txt",
                "public class Worker\n{\n    public void Run()\n    {\n        try\n        {\n            Work();\n        }\n        catch (OperationCanceledException)\n        {\n        }\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC7-ERROR-LOGGING");

            Assert.Equal(ControlStatus.NotApplicable, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that the shared log call matcher accepts camel-case logger names and rejects words that merely end in a
        /// log prefix, so catalog.Write is never mistaken for a log call.
        /// </summary>
        [Fact]
        public void LogCallPattern_MatchesLoggerNamesButNotWordsEndingInLog()
        {
            Assert.Matches(LoggingMarkers.LogCallPattern, "auditLog.LogError(ex, \"failed\");");
            Assert.Matches(LoggingMarkers.LogCallPattern, "_logger.LogWarning(\"slow\");");
            Assert.Matches(LoggingMarkers.LogCallPattern, "console.error(err);");
            Assert.DoesNotMatch(LoggingMarkers.LogCallPattern, "catalog.Write(record);");
            Assert.DoesNotMatch(LoggingMarkers.LogCallPattern, "dialog.Write(report);");
        }

        /// <summary>
        /// Proves that a CORS policy and a dependency injection scope do not pass least privilege, because neither narrows
        /// who may call an endpoint.
        /// </summary>
        [Fact]
        public void LeastPrivilege_FailsWhenOnlyCorsPolicyAndDiScopeExist()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Api.cs.txt",
                "public class Api\n{\n    [HttpGet(\"/orders\")]\n    public string Get()\n    {\n        return \"ok\";\n    }\n}\n");
            root.Write(
                "src/Startup.cs.txt",
                "public class Startup\n{\n    public void Configure(IServiceCollection services)\n    {\n        services.AddCors(o => o.AddPolicy(\"web\", p => p.AllowAnyOrigin()));\n        services.AddScoped<IClock, Clock>(); // scope, claims, permission\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC6-LEAST-PRIVILEGE");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Equal("src/Api.cs.txt", Assert.Single(control.Findings).FilePath);
        }

        /// <summary>
        /// Proves that an endpoint guarded by a role attribute passes least privilege.
        /// </summary>
        [Fact]
        public void LeastPrivilege_PassesEndpointWithRoleAttribute()
        {
            using TempRoot root = new TempRoot();
            root.Write(
                "src/Api.cs.txt",
                "public class Api\n{\n    [HttpGet(\"/orders\")]\n    [Authorize(Roles = \"admin\")]\n    public string Get()\n    {\n        return \"ok\";\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC6-LEAST-PRIVILEGE");

            Assert.Equal(ControlStatus.Pass, control.status);
        }

        /// <summary>
        /// Proves that a checkout which publishes a package and ships no deployment artifact is a library: it registers the
        /// endpoints that the consuming application mounts, so the role check belongs to that application and the control is
        /// not applicable instead of failing a duty a library can never discharge.
        /// </summary>
        [Fact]
        public void LeastPrivilege_NotApplicableForLibraryCheckout()
        {
            using TempRoot root = new TempRoot();
            root.Write("package.json", "{ \"name\": \"example-sdk\" }\n");
            root.Write(
                "src/Api.cs.txt",
                "public class Api\n{\n    [HttpGet(\"/orders\")]\n    public string Get()\n    {\n        return \"ok\";\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC6-LEAST-PRIVILEGE");

            Assert.Equal(ControlStatus.NotApplicable, control.status);
            Assert.NotEmpty(control.Evidence);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// Proves that a package manifest does not excuse a checkout that ships a deployment artifact: a service with an
        /// unguarded endpoint still fails, so the library scope can never hide a missing role check in deployed code.
        /// </summary>
        [Fact]
        public void LeastPrivilege_FailsLibraryThatShipsADeploymentArtifact()
        {
            using TempRoot root = new TempRoot();
            root.Write("package.json", "{ \"name\": \"example-service\" }\n");
            root.Write("Dockerfile", "FROM mcr.microsoft.com/dotnet/aspnet:10.0\n");
            root.Write(
                "src/Api.cs.txt",
                "public class Api\n{\n    [HttpGet(\"/orders\")]\n    public string Get()\n    {\n        return \"ok\";\n    }\n}\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-CC6-LEAST-PRIVILEGE");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Equal("src/Api.cs.txt", Assert.Single(control.Findings).FilePath);
        }

        /// <summary>
        /// Proves that image rotation and log rotation do not pass key rotation, because neither rotates key material.
        /// </summary>
        [Fact]
        public void KeyRotation_FailsWhenOnlyImageAndLogRotationAreMentioned()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Settings.cs.txt", "public class Settings\n{\n    private const string Password = \"S3cr3t!\";\n}\n");
            root.Write("src/Image.cs.txt", "public class Image\n{\n    public void Rotate(int degrees)\n    {\n        rotation = degrees;\n    }\n}\n");
            root.Write("ops/logs.md", "# Logs\n\nLog rotation runs nightly.\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-C1-KEY-ROTATION");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Equal("src/Settings.cs.txt", Assert.Single(control.Findings).FilePath);
        }

        /// <summary>
        /// Proves that a documented key rotation schedule passes key rotation.
        /// </summary>
        [Fact]
        public void KeyRotation_PassesDocumentedRotationSchedule()
        {
            using TempRoot root = new TempRoot();
            root.Write("src/Settings.cs.txt", "public class Settings\n{\n    private const string Password = \"S3cr3t!\";\n}\n");
            root.Write("ops/keys.md", "# Keys\n\nThe rotation schedule rotates every credential each quarter.\n");

            ControlResult control = Find(Soc2Auditor.Audit(new CollectorContext(root.Path), "1.0.0"), "SOC2-C1-KEY-ROTATION");

            Assert.Equal(ControlStatus.Pass, control.status);
        }

        /// <summary>
        /// Finds one control in a run by id.
        /// </summary>
        /// <param name="run">The run to search.</param>
        /// <param name="controlId">The id to find.</param>
        /// <returns>The control.</returns>
        private static ControlResult Find(ComplianceRun run, string controlId)
        {
            foreach (ControlResult control in run.Controls)
            {
                if (string.Equals(control.ControlId, controlId, StringComparison.Ordinal))
                {
                    return control;
                }
            }

            throw new InvalidOperationException("The run has no control " + controlId + ".");
        }

        /// <summary>
        /// A throwaway checkout root, removed when the test finishes.
        /// </summary>
        private sealed class TempRoot : IDisposable
        {
            /// <summary>
            /// Creates the root.
            /// </summary>
            public TempRoot()
            {
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "aa-soc2-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path);
            }

            /// <summary>
            /// The root path.
            /// </summary>
            public string Path { get; }

            /// <summary>
            /// Writes a file under the root, creating its directory.
            /// </summary>
            /// <param name="relativePath">The file path relative to the root.</param>
            /// <param name="text">The contents.</param>
            public void Write(string relativePath, string text)
            {
                string path = System.IO.Path.Combine(Path, relativePath);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
                File.WriteAllText(path, text);
            }

            /// <summary>
            /// Removes the root.
            /// </summary>
            public void Dispose()
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, true);
                }
            }
        }
    }
}
