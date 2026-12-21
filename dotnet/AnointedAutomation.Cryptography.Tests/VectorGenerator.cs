// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Writes our own regression vectors into the source tree, and only when the person running the tests asks for it
    /// by setting <c>GENERATE_VECTORS</c> to <c>1</c>. A normal test run never writes a vector file.
    /// </summary>
    internal static class VectorGenerator
    {
        private const string ProjectFile = "AnointedAutomation.Cryptography.Tests.csproj";

        /// <summary>
        /// Gets a value indicating whether vector files may be written, which is true only when the environment
        /// variable <c>GENERATE_VECTORS</c> equals <c>1</c>.
        /// </summary>
        internal static bool Enabled
        {
            get
            {
                return string.Equals(Environment.GetEnvironmentVariable("GENERATE_VECTORS"), "1", StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Returns the <c>Vectors/Own</c> folder of the source tree, the only place a generated vector may be written.
        /// </summary>
        /// <returns>The full path of the owned-vector folder.</returns>
        internal static string OwnDirectory()
        {
            return System.IO.Path.Combine(ProjectDirectory(), "Vectors", "Own");
        }

        /// <summary>
        /// Writes one generated vector file under <c>Vectors/Own</c> in the source tree. Does nothing unless
        /// <see cref="Enabled"/> is true.
        /// </summary>
        /// <param name="file">The file name, for example <c>handshake.json</c>.</param>
        /// <param name="json">The complete JSON text of the vector file.</param>
        internal static void Write(string file, string json)
        {
            if (Enabled == false)
            {
                return;
            }

            string directory = OwnDirectory();
            Directory.CreateDirectory(directory);
            File.WriteAllText(System.IO.Path.Combine(directory, file), json);
        }

        private static string ProjectDirectory()
        {
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (File.Exists(System.IO.Path.Combine(current.FullName, ProjectFile)))
                {
                    return current.FullName;
                }

                current = current.Parent;
            }

            throw new InvalidOperationException("Could not find " + ProjectFile + " above " + AppContext.BaseDirectory + ".");
        }
    }
}
