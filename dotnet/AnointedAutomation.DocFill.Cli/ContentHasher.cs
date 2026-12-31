// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// Hashes a declaration so a changed member is told apart from a reformatted or newly documented one.
    /// </summary>
    public static class ContentHasher
    {
        /// <summary>
        /// Hashes the text of a declaration without its leading trivia, with every run of whitespace as one space.
        /// </summary>
        /// <param name="declaration">The declaration.</param>
        /// <returns>The SHA-256 hash in lower-case hex.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="declaration"/> is null.</exception>
        public static string Hash(SyntaxNode declaration)
        {
            ArgumentNullException.ThrowIfNull(declaration);

            // ToString leaves out the leading trivia, which is where the doc comment is.
            string normalized = string.Join(
                " ",
                declaration.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
        }
    }
}
