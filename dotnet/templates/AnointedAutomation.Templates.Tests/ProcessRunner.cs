// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Xunit.Sdk;

namespace AnointedAutomation.Templates.Tests
{

    internal static class ProcessRunner
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

        public static async Task<ProcessResult> RunAsync(string fileName, IEnumerable<string> arguments, string workingDirectory)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo(fileName)
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using (Process process = new Process { StartInfo = startInfo })
            {
                process.Start();
                using CancellationTokenSource timeout = new CancellationTokenSource(Timeout);
                // A child can inherit a pipe and keep it open after the direct process exits.
                StringBuilder output = new StringBuilder();
                StringBuilder error = new StringBuilder();
                Task stdout = DrainAsync(process.StandardOutput, output, timeout.Token);
                Task stderr = DrainAsync(process.StandardError, error, timeout.Token);
                try
                {
                    await process.WaitForExitAsync(timeout.Token);
                    await Task.WhenAll(stdout, stderr).WaitAsync(timeout.Token);
                    return new ProcessResult(process.ExitCode, output.ToString() + error.ToString());
                }
                catch (OperationCanceledException ex) when (timeout.IsCancellationRequested)
                {
                    string message = fileName + " exceeded " + Timeout + " while running or draining output.";
                    Trace.TraceError(message);
                    string shutdown = await StopAsync(process);
                    throw new XunitException(message + " " + shutdown + Environment.NewLine
                        + Snapshot(output) + Environment.NewLine + Snapshot(error), ex);
                }
            }
        }

        private static async Task DrainAsync(StreamReader reader, StringBuilder buffer, CancellationToken token)
        {
            char[] chunk = new char[4096];
            int count;
            while ((count = await reader.ReadAsync(chunk.AsMemory(), token)) > 0)
            {
                lock (buffer)
                {
                    buffer.Append(chunk, 0, count);
                }
            }
        }

        private static string Snapshot(StringBuilder buffer)
        {
            lock (buffer)
            {
                return buffer.ToString();
            }
        }

        private static async Task<string> StopAsync(Process process)
        {
            if (process.HasExited)
            {
                return "Process already exited.";
            }

            using CancellationTokenSource shutdown = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            try
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(shutdown.Token);
                return "Kill completed.";
            }
            catch (OperationCanceledException ex) when (shutdown.IsCancellationRequested)
            {
                Trace.TraceError("Shutdown timed out. {0}", ex);
                return "Kill did not complete within ten seconds. " + ex.Message;
            }
            catch (Exception ex) when (ex.GetType() == typeof(InvalidOperationException) || ex.GetType() == typeof(System.ComponentModel.Win32Exception) || ex.GetType() == typeof(AggregateException))
            {
                Trace.TraceError("Shutdown failed. {0}", ex);
                return "Kill failed. " + ex.Message;
            }
        }
    }
}
