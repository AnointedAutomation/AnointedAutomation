// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Reflection;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Guards the repository rule that the logging markers are data: they must come from the embedded
    /// <c>Resources/logging-markers.json</c> file at runtime, so no logging-library name has to be written in a C# file,
    /// and the log-PII control must actually use them.
    /// </summary>
    public sealed class GdprLoggingMarkerTests : IDisposable
    {
        /// <summary>
        /// The throwaway root this test class created, removed when the class is disposed.
        /// </summary>
        private string? TempRoot;

        /// <summary>
        /// Removes the throwaway root this class created.
        /// </summary>
        public void Dispose()
        {
            if (TempRoot != null && Directory.Exists(TempRoot))
            {
                Directory.Delete(TempRoot, true);
            }
        }

        /// <summary>
        /// The control reports only the line that logs a value, not the line that mentions a PII word in prose.
        /// </summary>
        [Fact]
        public void LogPii_Audit_ReportsOnlyTheLineThatLogsAValue()
        {
            string root = NewTempRoot();
            string path = Path.Combine(root, "src", "Watch.cs");
            Directory.CreateDirectory(Path.Combine(root, "src"));
            File.WriteAllText(
                path,
                "_logger.LogWarning(\"the alert email was NOT sent\");\n"
                + "_logger.LogWarning($\"alert sent to {email}\");\n");

            ControlResult control = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-LOG-PII");

            Assert.Equal(ControlStatus.Fail, control.status);
            Finding finding = Assert.Single(control.Findings);
            Assert.Equal(2, finding.line);
        }

        /// <summary>
        /// An interpolation hole that carries an email is a logged value, so the control still fails it. This proves the
        /// change narrowed the match to values without making the control blind to the personal data it exists to catch.
        /// </summary>
        [Fact]
        public void LogPii_EmailInterpolationHole_Fails()
        {
            ControlResult control = LogPiiControlFor(
                "public class Mail\n"
                + "{\n"
                + "    public void Send(AuditLog logger, User user)\n"
                + "    {\n"
                + "        logger.LogInformation(\"the receipt goes to {Email}\", user.Email);\n"
                + "    }\n"
                + "}\n");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Single(control.Findings);
        }

        /// <summary>
        /// An email in an interpolation hole, a structured message argument or a concatenation is logged personal data.
        /// </summary>
        /// <param name="line">The log line.</param>
        [Theory]
        [InlineData("_logger.LogInformation($\"Sign-in for {email}\");")]
        [InlineData("_logger.LogInformation($\"Sign-in for {user.Email}\");")]
        [InlineData("_logger.LogInformation(\"Sign-in for {Email}\", customer.Email);")]
        [InlineData("logger.LogInformation(\"Sign-in for \" + customerEmail);")]
        [InlineData("console.log(`sign-in for ${user.email}`);")]
        [InlineData("LogMessage.Info($\"welcome {customer.FullName}\");")]
        [InlineData("LogMessage.Info($\"welcome {fullName}\");")]
        [InlineData("_logger.LogInformation($\"Sign-in for {user.Email.ToLower()}\");")]
        [InlineData("_logger.LogInformation(\"Sign-in for {Email}\", customer.Email.Trim());")]
        public void LogPii_EmailInterpolationHole_LineFails(string line)
        {
            Assert.True(GdprLogPiiCollector.LogsPersonalData(line));
        }

        /// <summary>
        /// A value hashed or rendered by a <c>*ForLog</c> helper before it is logged is the compliant pattern.
        /// </summary>
        /// <param name="line">The log line.</param>
        [Theory]
        [InlineData("_logger.LogInformation($\"Sign-in for {HashEmail(email)}\");")]
        [InlineData("_logger.LogInformation(\"Sign-in for {Email}\", EmailForLog(customer.Email));")]
        [InlineData("_logger.LogInformation($\"Sign-in for {LogSafe.EmailForLog(email)}\");")]
        public void LogPii_HashedEmailHole_LinePasses(string line)
        {
            Assert.False(GdprLogPiiCollector.LogsPersonalData(line));
        }

        /// <summary>
        /// A hole that carries a hashed email is not raw personal data, so the control passes. This proves the narrower
        /// value match still honours the pseudonymisation rule for an interpolation hole.
        /// </summary>
        [Fact]
        public void LogPii_HashedEmailHole_Passes()
        {
            ControlResult control = LogPiiControlFor(
                "public class Mail\n"
                + "{\n"
                + "    public void Send(AuditLog logger, User user)\n"
                + "    {\n"
                + "        logger.LogInformation(\"the receipt goes to {Email}\", Pseudonymiser.Hash(user.Email));\n"
                + "    }\n"
                + "}\n");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// An address is personal data too, so an ip hole fails. This proves the ip, ipaddress and remoteip identifiers
        /// are matched in a hole, which the issue asks for because a logged address identifies a person.
        /// </summary>
        [Fact]
        public void LogPii_IpInterpolationHole_Fails()
        {
            ControlResult control = LogPiiControlFor(
                "public class SignIn\n"
                + "{\n"
                + "    public void Deny(AuditLog logger, string remoteIp)\n"
                + "    {\n"
                + "        logger.LogWarning(\"the sign-in came from {remoteIp}\");\n"
                + "    }\n"
                + "}\n");

            Assert.Equal(ControlStatus.Fail, control.status);
            Assert.Single(control.Findings);
        }

        /// <summary>
        /// An IP address in a hole is personal data under GDPR and still fails, in its common spellings.
        /// </summary>
        /// <param name="line">The log line.</param>
        [Theory]
        [InlineData("_logger.LogWarning($\"Blocked request from {ip}\");")]
        [InlineData("_logger.LogWarning(\"Blocked request from {RemoteIp}\", context.Connection.RemoteIpAddress);")]
        [InlineData("_logger.LogWarning($\"Blocked request from {request.ClientIp}\");")]
        public void LogPii_IpInterpolationHole_LineFails(string line)
        {
            Assert.True(GdprLogPiiCollector.LogsPersonalData(line));
        }

        /// <summary>
        /// An escaped brace pair is literal text, not a hole, so a message that shows "{{Email}}" to the reader passes.
        /// This proves the control skips both braces of an escaped pair instead of reading the second one as the start of
        /// a hole, which would report escaped prose as personal data.
        /// </summary>
        [Fact]
        public void LogPii_ProseWordEmail_InEscapedBraces_IsNotPii()
        {
            ControlResult control = LogPiiControlFor(
                "public class Mail\n"
                + "{\n"
                + "    public void Send(AuditLog logger, int count)\n"
                + "    {\n"
                + "        logger.LogInformation(\"set the {{Email}} field in {Count} case(s)\", count);\n"
                + "    }\n"
                + "}\n");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// A log message that only names a personal data word in its prose is not personal data. This proves the control
        /// reads the logged values, so "the alert email was NOT sent" and "the address choice" pass while the hole that
        /// carries a caller-supplied id does not become a finding.
        /// </summary>
        [Fact]
        public void LogPii_ProseWordEmail_InLiteral_IsNotPii()
        {
            ControlResult control = LogPiiControlFor(
                "public class Watch\n"
                + "{\n"
                + "    public void Run(AuditLog logger, int userId, int orderId)\n"
                + "    {\n"
                + "        logger.LogWarning(\"the alert email was NOT sent for {UserId}\", userId);\n"
                + "        logger.LogInformation($\"applying the address choice for order {orderId}\");\n"
                + "    }\n"
                + "}\n");

            Assert.Equal(ControlStatus.Pass, control.status);
            Assert.Empty(control.Findings);
        }

        /// <summary>
        /// A PII word inside the message text is prose, not a logged value, so it never fails the control.
        /// </summary>
        /// <param name="line">The log line.</param>
        [Theory]
        [InlineData("_logger.LogWarning(\"Credential expiry watch: the alert email was NOT sent\");")]
        [InlineData("_logger.LogInformation($\"applying the address choice for order {orderId.Value}\");")]
        [InlineData("logger.LogInformation(\"Phone verification finished for {OrderId}\", order.Id);")]
        [InlineData("_logger.LogInformation(\"Sent tracking email {Sent}\", result.EmailSent);")]
        [InlineData("_logger.LogInformation(\"Shipped order {Id} via {Carrier}\", order.Id, shipment.Carrier);")]
        [InlineData("LogMessage.Warning($\"created {IndexName} on {users.CollectionNamespace.FullName}.\");")]
        [InlineData("LogMessage.Error($\"failed in {ex.GetType().FullName}\");")]
        [InlineData("LogMessage.Error($\"spill file '{oldest.FullName}' is unreadable\");")]
        public void LogPii_ProseWordEmail_InLiteral_LineIsNotPii(string line)
        {
            Assert.False(GdprLogPiiCollector.LogsPersonalData(line));
        }

        /// <summary>
        /// The log-PII control is built from those markers, so a log call made through a marker that only exists in the
        /// data file is caught while the same call on a pseudonymised value passes. This proves the control uses the
        /// markers instead of an unlisted hard-coded logging library.
        /// </summary>
        [Fact]
        public void LogPii_UsesTheDataMarkers()
        {
            string root = NewTempRoot();
            string path = Path.Combine(root, "src", "AuditLog.cs.txt");
            string? directory = Path.GetDirectoryName(path);
            Assert.NotNull(directory);
            Directory.CreateDirectory(directory);
            File.WriteAllText(
                path,
                "public class User { public string Email { get; set; } }\n"
                + "public class Audit { public void A(User u) { LogMessage.Warning(\"user \" + u.Email); } }\n");

            ControlResult raw = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-LOG-PII");
            Assert.Equal(ControlStatus.Fail, raw.status);
            Assert.Contains(raw.Findings, item => item.FilePath.EndsWith("AuditLog.cs.txt", StringComparison.Ordinal) && item.line == 2);

            File.WriteAllText(
                path,
                "public class User { public string Email { get; set; } }\n"
                + "public class Audit { public void A(User u) { LogMessage.Warning(\"user \" + Pseudonymiser.Hash(u.Email)); } }\n");

            ControlResult masked = FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-LOG-PII");
            Assert.Equal(ControlStatus.Pass, masked.status);
        }

        /// <summary>
        /// The markers are read from the embedded data file rather than from a list in code. This proves the loaded
        /// prefixes, methods and description all occur in the JSON resource, so removing or desynchronising the data
        /// file breaks the audit instead of leaving a hard-coded fallback behind.
        /// </summary>
        [Fact]
        public void Markers_AreReadFromTheEmbeddedDataFile()
        {
            Assembly assembly = typeof(GdprAuditor).Assembly;
            string resourceName = string.Empty;
            foreach (string candidate in assembly.GetManifestResourceNames())
            {
                if (candidate.EndsWith("logging-markers.json", StringComparison.Ordinal))
                {
                    resourceName = candidate;
                    break;
                }
            }

            Assert.False(string.IsNullOrEmpty(resourceName), "The logging marker data must be embedded in the assembly.");
            using Stream? stream = assembly.GetManifestResourceStream(resourceName);
            Assert.NotNull(stream);
            using StreamReader reader = new StreamReader(stream);
            string json = reader.ReadToEnd();

            Assert.NotEmpty(LoggingMarkers.LogPrefixes);
            Assert.NotEmpty(LoggingMarkers.LogMethods);
            Assert.False(string.IsNullOrWhiteSpace(LoggingMarkers.Description));
            Assert.Contains(LoggingMarkers.Description, json, StringComparison.Ordinal);
            foreach (string prefix in LoggingMarkers.LogPrefixes)
            {
                Assert.Contains(prefix, json, StringComparison.Ordinal);
            }

            foreach (string method in LoggingMarkers.LogMethods)
            {
                Assert.Contains(method, json, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Finds one control in a run by id.
        /// </summary>
        /// <param name="run">The run to search.</param>
        /// <param name="controlId">The id to find.</param>
        /// <returns>The control.</returns>
        private static ControlResult FindControl(ComplianceRun run, string controlId)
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
        /// Writes one source file under a fresh throwaway root and returns the log-PII control for it.
        /// </summary>
        /// <param name="source">The source to write.</param>
        /// <returns>The control.</returns>
        private ControlResult LogPiiControlFor(string source)
        {
            string root = NewTempRoot();
            string path = Path.Combine(root, "src", "Watch.cs.txt");
            string? directory = Path.GetDirectoryName(path);
            Assert.NotNull(directory);
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, source);

            return FindControl(GdprAuditor.Audit(new CollectorContext(root), "1.0.0"), "GDPR-LOG-PII");
        }

        /// <summary>
        /// Creates a unique throwaway root and remembers it for cleanup.
        /// </summary>
        /// <returns>The root path.</returns>
        private string NewTempRoot()
        {
            TempRoot = Path.Combine(Path.GetTempPath(), "aa-gdpr-markers-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(TempRoot);
            return TempRoot;
        }
    }
}
