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
    public class GdprLoggingMarkerTests : IDisposable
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
        /// Finds one control in a run by id.
        /// </summary>
        /// <param name="run">The run to search.</param>
        /// <param name="controlId">The id to find.</param>
        /// <returns>The control.</returns>
        private static ControlResult FindControl(ComplianceRun run, string controlId)
        {
            foreach (ControlResult control in run.Controls)
            {
                if (control.ControlId == controlId)
                {
                    return control;
                }
            }

            throw new InvalidOperationException("The run has no control " + controlId + ".");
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
