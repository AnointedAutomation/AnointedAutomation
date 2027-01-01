// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Freestanding.Audit;

namespace AnointedAutomation.Freestanding.Cli
{
    /// <summary>
    /// The command line for freestanding image tools.
    /// </summary>
    internal static class CliApp
    {
        /// <summary>The exit code when the audit failed.</summary>
        internal const int ExitCodeAuditFailed = 1;

        /// <summary>The exit code when the audit passed.</summary>
        internal const int ExitCodeSuccess = 0;

        /// <summary>The exit code for usage errors.</summary>
        internal const int ExitCodeUsage = 2;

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
            ValidateArguments(args, stdout, stderr);

            if (args.Length == 0)
            {
                WriteUsage(stderr);
                return ExitCodeUsage;
            }

            string command = args[0];
            if (string.Equals(command, "help", StringComparison.Ordinal)
                || string.Equals(command, "--help", StringComparison.Ordinal)
                || string.Equals(command, "-h", StringComparison.Ordinal))
            {
                WriteUsage(stdout);
                return ExitCodeSuccess;
            }

            if (string.Equals(command, "audit", StringComparison.Ordinal))
            {
                return RunAudit(args, stdout, stderr);
            }

            stderr.WriteLine("unknown command '" + command + "'");
            WriteUsage(stderr);
            return ExitCodeUsage;
        }

        private static bool ApplyOption(string option, string value, ref string? elfPath, ref string? binPath, ref string? mapPath, ref string? outPath)
        {
            if (string.Equals(option, "--elf", StringComparison.Ordinal))
            {
                elfPath = value;
                return true;
            }

            if (string.Equals(option, "--bin", StringComparison.Ordinal))
            {
                binPath = value;
                return true;
            }

            if (string.Equals(option, "--map", StringComparison.Ordinal))
            {
                mapPath = value;
                return true;
            }

            if (string.Equals(option, "--out", StringComparison.Ordinal))
            {
                outPath = value;
                return true;
            }

            return false;
        }

        private static bool IsKnownOption(string option)
        {
            return string.Equals(option, "--elf", StringComparison.Ordinal)
                || string.Equals(option, "--bin", StringComparison.Ordinal)
                || string.Equals(option, "--map", StringComparison.Ordinal)
                || string.Equals(option, "--out", StringComparison.Ordinal);
        }

        private static int RunAudit(string[] args, TextWriter stdout, TextWriter stderr)
        {
            if (!TryParseOptions(args, stderr, out var options))
            {
                return ExitCodeUsage;
            }

            AuditResult result = ImageAuditor.Audit(options.ElfPath, options.BinPath, options.MapPath);
            AuditResultWriter.Write(result, options.OutPath);
            WriteFindings(result.Findings, stderr);
            if (string.Equals(result.Verdict, "pass", StringComparison.Ordinal))
            {
                stdout.WriteLine("audit: pass " + result.ImageSha256);
                return ExitCodeSuccess;
            }

            stdout.WriteLine("audit: fail " + result.ImageSha256);
            return ExitCodeAuditFailed;
        }

        private static bool TryGetOption(string[] args, ref int index, string option, out string value, TextWriter stderr)
        {
            if (index + 1 >= args.Length)
            {
                stderr.WriteLine("error: missing value for " + option);
                value = string.Empty;
                return false;
            }

            value = args[index + 1];
            index += 2;
            return true;
        }

        private static bool TryParseOptions(string[] args, TextWriter stderr, out (string ElfPath, string BinPath, string MapPath, string OutPath) options)
        {
            options = default;
            string? elfPath = null;
            string? binPath = null;
            string? mapPath = null;
            string? outPath = null;

            int index = 1;
            while (index < args.Length)
            {
                string arg = args[index];
                if (!IsKnownOption(arg))
                {
                    stderr.WriteLine("error: unknown argument '" + arg + "'");
                    return false;
                }

                string value;
                if (!TryGetOption(args, ref index, arg, out value, stderr))
                {
                    return false;
                }

                if (!ApplyOption(arg, value, ref elfPath, ref binPath, ref mapPath, ref outPath))
                {
                    return false;
                }
            }

            if (elfPath == null || binPath == null || mapPath == null || outPath == null)
            {
                stderr.WriteLine("error: audit requires --elf, --bin, --map and --out");
                return false;
            }

            options = (elfPath, binPath, mapPath, outPath);
            return true;
        }

        private static void ValidateArguments(string[] args, TextWriter stdout, TextWriter stderr)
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
        }

        private static void WriteFindings(IReadOnlyList<AuditFinding> findings, TextWriter stderr)
        {
            for (int i = 0; i < findings.Count; i++)
            {
                AuditFinding finding = findings[i];
                stderr.WriteLine("error " + finding.Code + ": " + finding.Message);
            }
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
