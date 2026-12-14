// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Diagnostics;
using Xunit;

namespace AnointedAutomation.Agents.Terminal.Tests
{
    /// <summary>
    /// A fact that needs the tmux program: it is skipped (not ignored forever) on a machine where <c>tmux -V</c> cannot run.
    /// CI installs tmux, so there it always runs.
    /// </summary>
    public sealed class RequiresTmuxFactAttribute : FactAttribute
    {
        private static readonly string? SkipReason = DetectSkipReason();

        /// <summary>
        /// Creates the attribute and sets the skip reason when tmux is missing.
        /// </summary>
        public RequiresTmuxFactAttribute()
        {
            if (SkipReason != null)
            {
                Skip = SkipReason;
            }
        }

        private static string? DetectSkipReason()
        {
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo("tmux", "-V") { RedirectStandardOutput = true, UseShellExecute = false };
                using (Process process = Process.Start(startInfo)!)
                {
                    process.WaitForExit();
                    return process.ExitCode == 0 ? null : "tmux -V exited with " + process.ExitCode;
                }
            }
            catch (System.ComponentModel.Win32Exception exception)
            {
                return "tmux is not installed: " + exception.Message;
            }
        }
    }
}
