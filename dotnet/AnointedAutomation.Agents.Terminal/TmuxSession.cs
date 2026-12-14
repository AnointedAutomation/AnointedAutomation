// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Agents.Terminal
{
    /// <summary>
    /// Drives one terminal program (a coding-agent CLI) inside a detached tmux session.
    /// </summary>
    /// <remarks>
    /// Every call runs <c>tmux -L &lt;sessionName&gt; ...</c>, so each session owns its tmux server socket. A tmux server keeps
    /// the environment of the process that started it, so a shared default server would hand an already-running server's
    /// environment to the new session; with its own server the program sees only the variables passed to
    /// <see cref="StartAsync"/>. The tmux processes themselves also start from a cleared environment.
    /// </remarks>
    public sealed class TmuxSession
    {
        private const int WindowColumns = 220;
        private const int WindowRows = 50;
        private static readonly Regex SessionNamePattern = new Regex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant);

        private readonly IReadOnlyDictionary<string, string> _environment;

        private TmuxSession(string sessionName, IReadOnlyDictionary<string, string> environment)
        {
            SessionName = sessionName;
            _environment = environment;
        }

        /// <summary>
        /// The tmux session name, which is also the name of its server socket.
        /// </summary>
        public string SessionName { get; }

        /// <summary>
        /// Starts a detached tmux session running a command.
        /// </summary>
        /// <param name="sessionName">Letters, digits, dash and underscore only; used as the session name and the socket name.</param>
        /// <param name="workingDirectory">The directory the command starts in.</param>
        /// <param name="command">The program and its arguments, run without a shell.</param>
        /// <param name="environment">The ONLY environment variables the tmux processes and the command receive.</param>
        /// <param name="cancellationToken">Cancels the wait for tmux.</param>
        /// <returns>The running session.</returns>
        /// <exception cref="ArgumentException">Thrown when the name, directory or command is empty or the name has other characters.</exception>
        /// <exception cref="TmuxCommandException">Thrown when tmux cannot create the session.</exception>
        public static async Task<TmuxSession> StartAsync(
            string sessionName,
            string workingDirectory,
            IReadOnlyList<string> command,
            IReadOnlyDictionary<string, string> environment,
            CancellationToken cancellationToken)
        {
            if (sessionName == null)
            {
                throw new ArgumentNullException(nameof(sessionName));
            }

            if (!SessionNamePattern.IsMatch(sessionName))
            {
                throw new ArgumentException("The session name must be letters, digits, dash or underscore.", nameof(sessionName));
            }

            if (string.IsNullOrWhiteSpace(workingDirectory))
            {
                throw new ArgumentException("The working directory is required.", nameof(workingDirectory));
            }

            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            if (command.Count == 0)
            {
                throw new ArgumentException("The command needs at least the program name.", nameof(command));
            }

            if (environment == null)
            {
                throw new ArgumentNullException(nameof(environment));
            }

            Dictionary<string, string> copy = new Dictionary<string, string>(environment);
            TmuxSession session = new TmuxSession(sessionName, copy);
            List<string> arguments = new List<string>
            {
                "new-session", "-d", "-s", sessionName, "-c", workingDirectory,
                "-x", WindowColumns.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "-y", WindowRows.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "--"
            };
            arguments.AddRange(command);
            await session.RunAsync(arguments, cancellationToken).ConfigureAwait(false);
            return session;
        }

        /// <summary>
        /// Types text into the session literally and presses Enter.
        /// </summary>
        /// <param name="text">The text to type. A newline in it submits early, so callers send single-line prompts.</param>
        /// <param name="cancellationToken">Cancels the wait for tmux.</param>
        /// <exception cref="TmuxSessionGoneException">Thrown when the session no longer exists.</exception>
        /// <exception cref="TmuxCommandException">Thrown when tmux fails for another reason.</exception>
        public async Task SendTextAsync(string text, CancellationToken cancellationToken)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            await RunAsync(new List<string> { "send-keys", "-t", SessionName, "-l", "--", text }, cancellationToken).ConfigureAwait(false);
            await RunAsync(new List<string> { "send-keys", "-t", SessionName, "Enter" }, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Sends named tmux keys (for example <c>Escape</c>, <c>C-c</c>, <c>Enter</c>) without typing text.
        /// </summary>
        /// <param name="keys">The tmux key names, sent in order.</param>
        /// <param name="cancellationToken">Cancels the wait for tmux.</param>
        /// <exception cref="TmuxSessionGoneException">Thrown when the session no longer exists.</exception>
        /// <exception cref="TmuxCommandException">Thrown when tmux fails for another reason.</exception>
        public async Task SendKeysAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken)
        {
            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys));
            }

            if (keys.Count == 0)
            {
                throw new ArgumentException("At least one key is required.", nameof(keys));
            }

            List<string> arguments = new List<string> { "send-keys", "-t", SessionName };
            arguments.AddRange(keys);
            await RunAsync(arguments, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Reads what the session's screen shows now.
        /// </summary>
        /// <param name="includeEscapes">True keeps the ANSI colour escapes (<c>capture-pane -e</c>).</param>
        /// <param name="cancellationToken">Cancels the wait for tmux.</param>
        /// <returns>The screen text.</returns>
        /// <exception cref="TmuxSessionGoneException">Thrown when the session no longer exists.</exception>
        /// <exception cref="TmuxCommandException">Thrown when tmux fails for another reason.</exception>
        public async Task<string> CapturePaneAsync(bool includeEscapes, CancellationToken cancellationToken)
        {
            List<string> arguments = new List<string> { "capture-pane", "-p", "-t", SessionName };
            if (includeEscapes)
            {
                arguments.Add("-e");
            }

            return await RunAsync(arguments, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Tells whether the session still exists.
        /// </summary>
        /// <param name="cancellationToken">Cancels the wait for tmux.</param>
        /// <returns>True when tmux finds the session, false when the session or its server is gone.</returns>
        /// <exception cref="TmuxCommandException">Thrown when tmux fails for a reason other than a vanished session.</exception>
        public async Task<bool> IsAliveAsync(CancellationToken cancellationToken)
        {
            TmuxResult result = await ExecuteAsync(new List<string> { "has-session", "-t", SessionName }, cancellationToken).ConfigureAwait(false);
            if (result.ExitCode == 0)
            {
                return true;
            }

            if (TmuxErrors.IsSessionGone(result.Stderr))
            {
                return false;
            }

            throw new TmuxCommandException(result.Arguments, result.ExitCode, result.Stderr);
        }

        /// <summary>
        /// Stops the session by killing its tmux server.
        /// </summary>
        /// <param name="cancellationToken">Cancels the wait for tmux.</param>
        /// <exception cref="TmuxSessionGoneException">Thrown when the session was already gone.</exception>
        /// <exception cref="TmuxCommandException">Thrown when tmux fails for another reason.</exception>
        public async Task KillAsync(CancellationToken cancellationToken)
        {
            await RunAsync(new List<string> { "kill-server" }, cancellationToken).ConfigureAwait(false);
        }

        private async Task<string> RunAsync(List<string> arguments, CancellationToken cancellationToken)
        {
            TmuxResult result = await ExecuteAsync(arguments, cancellationToken).ConfigureAwait(false);
            if (result.ExitCode == 0)
            {
                return result.Stdout;
            }

            if (TmuxErrors.IsSessionGone(result.Stderr))
            {
                throw new TmuxSessionGoneException(SessionName, result.Stderr);
            }

            throw new TmuxCommandException(result.Arguments, result.ExitCode, result.Stderr);
        }

        private async Task<TmuxResult> ExecuteAsync(List<string> arguments, CancellationToken cancellationToken)
        {
            List<string> full = new List<string> { "-L", SessionName };
            full.AddRange(arguments);

            ProcessStartInfo startInfo = new ProcessStartInfo("tmux")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            foreach (string argument in full)
            {
                startInfo.ArgumentList.Add(argument);
            }

            startInfo.Environment.Clear();
            foreach (KeyValuePair<string, string> pair in _environment)
            {
                startInfo.Environment[pair.Key] = pair.Value;
            }

            using (Process process = new Process { StartInfo = startInfo })
            {
                process.Start();
                Task<string> stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
                Task<string> stderr = process.StandardError.ReadToEndAsync(cancellationToken);
                try
                {
                    await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    process.Kill(true);
                    throw;
                }

                string output = await stdout.ConfigureAwait(false);
                string error = await stderr.ConfigureAwait(false);
                return new TmuxResult(full, process.ExitCode, output, error);
            }
        }

        private sealed record TmuxResult(IReadOnlyList<string> Arguments, int ExitCode, string Stdout, string Stderr);
    }
}
