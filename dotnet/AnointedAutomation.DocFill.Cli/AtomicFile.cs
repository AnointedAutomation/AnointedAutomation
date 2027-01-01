// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// Replaces a file in one step, so a stopped run never leaves half of one.
    /// </summary>
    internal static class AtomicFile
    {
        /// <summary>
        /// Writes to a temporary file next to the target, then moves it over the target.
        /// </summary>
        /// <param name="path">The target.</param>
        /// <param name="content">The text.</param>
        /// <param name="encoding">The encoding, with its byte order mark if it has one.</param>
        /// <param name="ct">The token that stops the write.</param>
        public static async Task Write(string path, string content, Encoding encoding, CancellationToken ct)
        {
            string temporary = TemporaryPath(path);
            await File.WriteAllTextAsync(temporary, content, encoding, ct).ConfigureAwait(false);
            File.Move(temporary, path, overwrite: true);
        }

        /// <summary>
        /// Names a temporary file next to the target, creating the folder if needed.
        /// </summary>
        /// <param name="path">The target.</param>
        /// <returns>The temporary path.</returns>
        internal static string TemporaryPath(string path)
        {
            string full = Path.GetFullPath(path);
            string? directory = Path.GetDirectoryName(full);
            if (directory == null)
            {
                throw new IOException("'" + path + "' has no folder.");
            }

            Directory.CreateDirectory(directory);
            return full + "." + Guid.NewGuid().ToString("N") + ".tmp";
        }
    }
}
