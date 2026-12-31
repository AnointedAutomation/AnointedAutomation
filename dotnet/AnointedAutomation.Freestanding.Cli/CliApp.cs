// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using AnointedAutomation.Freestanding.Audit;

namespace AnointedAutomation.Freestanding.Cli
{
    /// <summary>
    /// The command line for freestanding image tools.
    /// </summary>
    internal static class CliApp
    {
        /// <summary>The exit code when the audit passed.</summary>
        internal const int ExitSuccess = 0;

        /// <summary>The exit code when the audit failed.</summary>
        internal const int ExitAuditFailed = 1;

        /// <summary>The exit code for usage errors.</summary>
        internal const int ExitUsage = 2;

        private static readonly string[] UsageLines = new string[]
        {
            "Usage: anointed-freestanding audit --elf <path> --bin <path> --map <path> --out <path>",
            string.Empty,
            "Commands:",
            "  audit   Audit a linked freestanding image and write a JSON result.",
        };

        /// <summary>
        /// Runs one command.
        /// </summary>
        /// <param name="args">The command line arguments.</param>
        /// <param name="stdout">Standard output.</param>
        /// <param name="stderr">Standard error.</param>
        /// <returns>The exit code.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal static int Run(string[] args, TextWriter stdout, TextWriter stderr)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            if (stdout == null)
            {
                throw new ArgumentNullException(nameof(stdout));
            }

            if (stderr == null)
            {
                throw new ArgumentNullException(nameof(stderr));
            }

            if (args.Length == 0)
            {
                WriteUsage(stderr);
                return ExitUsage;
            }

            string command = args[0];
            if (string.Equals(command, "help", StringComparison.Ordinal)
                || string.Equals(command, "--help", StringComparison.Ordinal)
                || string.Equals(command, "-h", StringComparison.Ordinal))
            {
                WriteUsage(stdout);
                return ExitSuccess;
            }

            if (string.Equals(command, "audit", StringComparison.Ordinal))
            {
                return RunAudit(args, stdout, stderr);
            }

            stderr.WriteLine("unknown command '" + command + "'");
            WriteUsage(stderr);
            return ExitUsage;
        }

        private static int RunAudit(string[] args, TextWriter stdout, TextWriter stderr)
        {
            string? elfPath = null;
            string? binPath = null;
            string? mapPath = null;
            string? outPath = null;

            for (int i = 1; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, "--elf", StringComparison.Ordinal))
                {
                    i = i + 1;
                    if (i >= args.Length)
                    {
                        stderr.WriteLine("error: missing value for --elf");
                        return ExitUsage;
                    }

                    elfPath = args[i];
                    continue;
                }

                if (string.Equals(arg, "--bin", StringComparison.Ordinal))
                {
                    i = i + 1;
                    if (i >= args.Length)
                    {
                        stderr.WriteLine("error: missing value for --bin");
                        return ExitUsage;
                    }

                    binPath = args[i];
                    continue;
                }

                if (string.Equals(arg, "--map", StringComparison.Ordinal))
                {
                    i = i + 1;
                    if (i >= args.Length)
                    {
                        stderr.WriteLine("error: missing value for --map");
                        return ExitUsage;
                    }

                    mapPath = args[i];
                    continue;
                }

                if (string.Equals(arg, "--out", StringComparison.Ordinal))
                {
                    i = i + 1;
                    if (i >= args.Length)
                    {
                        stderr.WriteLine("error: missing value for --out");
                        return ExitUsage;
                    }

                    outPath = args[i];
                    continue;
                }

                stderr.WriteLine("error: unknown argument '" + arg + "'");
                return ExitUsage;
            }

            if (elfPath == null || binPath == null || mapPath == null || outPath == null)
            {
                stderr.WriteLine("error: audit requires --elf, --bin, --map and --out");
                return ExitUsage;
            }

            AuditResult result = ImageAuditor.Audit(elfPath, binPath, mapPath);
            AuditResultWriter.Write(result, outPath);
            for (int i = 0; i < result.Findings.Count; i++)
            {
                AuditFinding finding = result.Findings[i];
                stderr.WriteLine("error " + finding.Code + ": " + finding.Message);
            }

            if (string.Equals(result.Verdict, "pass", StringComparison.Ordinal))
            {
                stdout.WriteLine("audit: pass " + result.ImageSha256);
                return ExitSuccess;
            }

            stdout.WriteLine("audit: fail " + result.ImageSha256);
            return ExitAuditFailed;
        }

        private static void WriteUsage(TextWriter writer)
        {
            for (int i = 0; i < UsageLines.Length; i++)
            {
                writer.WriteLine(UsageLines[i]);
            }
        }
    }
}
