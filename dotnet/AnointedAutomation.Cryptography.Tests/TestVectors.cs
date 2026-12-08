// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Locates, loads and decodes the vector corpus that every cryptography test verifies against, so each later
    /// test reads the same files through the same code.
    /// </summary>
    internal static class TestVectors
    {
        /// <summary>
        /// Returns the full path of one vector file, as copied next to the test assembly.
        /// </summary>
        /// <param name="group">The vector group, either <c>Wycheproof</c> or <c>Own</c>.</param>
        /// <param name="file">The file name inside the group, for example <c>x25519_test.json</c>.</param>
        /// <returns>The full path of the vector file.</returns>
        internal static string Path(string group, string file)
        {
            return System.IO.Path.Combine(AppContext.BaseDirectory, "Vectors", group, file);
        }

        /// <summary>
        /// Reads one vector file and parses it as JSON.
        /// </summary>
        /// <param name="group">The vector group, either <c>Wycheproof</c> or <c>Own</c>.</param>
        /// <param name="file">The file name inside the group, for example <c>x25519_test.json</c>.</param>
        /// <returns>The parsed document. The caller owns it and should dispose it.</returns>
        /// <exception cref="FileNotFoundException">The vector file does not exist.</exception>
        internal static JsonDocument Load(string group, string file)
        {
            return JsonDocument.Parse(File.ReadAllBytes(Path(group, file)));
        }

        /// <summary>
        /// Decodes a hexadecimal string, accepting both upper and lower case digits.
        /// </summary>
        /// <param name="hex">The hexadecimal text to decode.</param>
        /// <returns>The decoded bytes.</returns>
        /// <exception cref="FormatException">The text has an odd length or holds a character that is not a hex digit.</exception>
        internal static byte[] FromHex(string hex)
        {
            ArgumentNullException.ThrowIfNull(hex);
            if (hex.Length % 2 != 0)
            {
                throw new FormatException("A hexadecimal string must have an even number of characters, but it has " + hex.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");
            }

            byte[] bytes = new byte[hex.Length / 2];
            for (int index = 0; index < bytes.Length; index++)
            {
                int high = HexDigit(hex[index * 2]);
                int low = HexDigit(hex[(index * 2) + 1]);
                bytes[index] = (byte)((high << 4) | low);
            }

            return bytes;
        }

        private static int HexDigit(char character)
        {
            if (character >= '0' && character <= '9')
            {
                return character - '0';
            }

            if (character >= 'a' && character <= 'f')
            {
                return (character - 'a') + 10;
            }

            if (character >= 'A' && character <= 'F')
            {
                return (character - 'A') + 10;
            }

            throw new FormatException("'" + character + "' is not a hexadecimal digit.");
        }
    }
}
