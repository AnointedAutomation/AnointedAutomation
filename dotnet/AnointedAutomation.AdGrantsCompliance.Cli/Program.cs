// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.AdGrantsCompliance.Cli
{
    /// <summary>
    /// The entry point of the <c>anointed-adgrants</c> dotnet tool. It turns an export that cannot be read, or one that
    /// is malformed, into the documented exit code 2, one error log line and one line on the error writer, so the tool
    /// never ends in a stack trace.
    /// </summary>
    internal static class Program
    {
        /// <summary>The prefix every message of the tool carries.</summary>
        private const string Prefix = "anointed-adgrants: ";

        /// <summary>What failed when a row of an export breaks its format.</summary>
        private const string MalformedExport = "an export is malformed";

        /// <summary>What failed when the exports do not describe a whole account.</summary>
        private const string IncompleteAccount = "the exports do not describe a whole account";

        /// <summary>What failed when a file of the folder cannot be read at all.</summary>
        private const string UnreadableExport = "an export could not be read";

        private static int Main(string[] args)
        {
            return Run(args, Console.Out, Console.Error);
        }

        /// <summary>Runs the command and reports a failed read or a malformed export as exit code 2.</summary>
        /// <param name="args">The command line, without the program name. Not null.</param>
        /// <param name="output">Where the report goes. Not null.</param>
        /// <param name="error">Where the one-line failure message goes. Not null.</param>
        /// <returns>0 on pass, 1 on gate failure, 2 on invalid arguments or an unreadable export.</returns>
        internal static int Run(string[] args, TextWriter output, TextWriter error)
        {
            try
            {
                return AdGrantsCli.Run(args, output, error);
            }
            catch (AdGrantsFormatException exception)
            {
                LogMessage.Error(Prefix + MalformedExport + ": " + exception.Message, exception);
                return Fail(error, MalformedExport, exception);
            }
            catch (InvalidOperationException exception)
            {
                LogMessage.Error(Prefix + IncompleteAccount + ": " + exception.Message, exception);
                return Fail(error, IncompleteAccount, exception);
            }
            catch (IOException exception)
            {
                LogMessage.Error(Prefix + UnreadableExport + ": " + exception.Message, exception);
                return Fail(error, UnreadableExport, exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Error(Prefix + UnreadableExport + ": " + exception.Message, exception);
                return Fail(error, UnreadableExport, exception);
            }
        }

        /// <summary>
        /// Writes one line to the error writer that names the file the exception message carries and the next step, and
        /// returns exit code 2. The caller writes the exception to the log first.
        /// </summary>
        /// <param name="error">Where the one-line message goes. Not null.</param>
        /// <param name="what">What failed, for example <see cref="UnreadableExport"/>. Not null.</param>
        /// <param name="exception">The caught exception. Not null.</param>
        /// <returns>2, the exit code of an unreadable or malformed export.</returns>
        private static int Fail(TextWriter error, string what, Exception exception)
        {
            error.WriteLine(Prefix + what + ": " + Sentence(exception.Message) + " Fix the export and run the command again.");
            return 2;
        }

        /// <summary>Closes a message that does not end in a sentence mark, so the next sentence reads as one.</summary>
        /// <param name="message">The exception message. Not null.</param>
        /// <returns>The message, ending in a period, exclamation mark or question mark.</returns>
        private static string Sentence(string message)
        {
            string text = message.TrimEnd();
            if (text.EndsWith(".", StringComparison.Ordinal)
                || text.EndsWith("!", StringComparison.Ordinal)
                || text.EndsWith("?", StringComparison.Ordinal))
            {
                return text;
            }

            return text + ".";
        }
    }
}
