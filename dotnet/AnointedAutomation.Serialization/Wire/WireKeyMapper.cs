// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Serialization.Wire
{
    /// <summary>
    /// The pure key rules of the wire boundary: split a vendor key into words, render the words as an Anointed key or as
    /// a vendor key of a given <see cref="WireStyle"/>. The same algorithm is implemented in the API's Python migration
    /// and both are held identical by the checked-in vector file.
    /// </summary>
    public static class WireKeyMapper
    {
        /// <summary>
        /// True when a key is data, not a field name, and must be kept verbatim: empty, first char a digit, a char outside
        /// [A-Za-z0-9_.-], a 24-digit hex ObjectId, a GUID, or no words at all.
        /// </summary>
        public static bool IsAutoOpaque(string key)
        {
            ArgumentNullException.ThrowIfNull(key);
            if (key.Length == 0 || IsAsciiDigit(key[0]))
            {
                return true;
            }

            for (int i = 0; i < key.Length; i++)
            {
                if (!IsKeyChar(key[i]))
                {
                    return true;
                }
            }

            if (IsObjectId(key) || Guid.TryParseExact(key, "D", out Guid _))
            {
                return true;
            }

            return Tokenize(key).Count == 0;
        }

        /// <summary>Renders the words in <paramref name="style"/> (the words are lower-cased first).</summary>
        public static string Render(IReadOnlyList<string> words, WireStyle style)
        {
            ArgumentNullException.ThrowIfNull(words);
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < words.Count; i++)
            {
                string word = words[i].ToLowerInvariant();
                switch (style)
                {
                    case WireStyle.Camel:
                        if (i == 0)
                        {
                            builder.Append(word);
                        }
                        else
                        {
                            AppendPascalWord(builder, word);
                        }

                        break;
                    case WireStyle.Pascal:
                        AppendPascalWord(builder, word);
                        break;
                    case WireStyle.Snake:
                        AppendSeparated(builder, word, '_', i);
                        break;
                    case WireStyle.ScreamingSnake:
                        AppendSeparated(builder, word.ToUpperInvariant(), '_', i);
                        break;
                    case WireStyle.Kebab:
                        AppendSeparated(builder, word, '-', i);
                        break;
                    case WireStyle.Dotted:
                        AppendSeparated(builder, word, '.', i);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(style), style, "Unknown WireStyle.");
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// Splits <paramref name="key"/> into words. '_', '-' and '.' end a word and are dropped; a new word also starts at
        /// lower-or-digit to Upper ("orderId", "line2Text") and at Upper followed by Upper+lower ("SKUList" gives SKU, List).
        /// Digits attach to the current word. Empty words are dropped; the words keep their original letters.
        /// </summary>
        public static IReadOnlyList<string> Tokenize(string key)
        {
            ArgumentNullException.ThrowIfNull(key);
            List<string> words = new List<string>();
            StringBuilder current = new StringBuilder();
            for (int i = 0; i < key.Length; i++)
            {
                char c = key[i];
                if (c == '_' || c == '-' || c == '.')
                {
                    Flush(words, current);
                    continue;
                }

                if (current.Length > 0 && char.IsUpper(c) && OpensWord(key, i))
                {
                    Flush(words, current);
                }

                current.Append(c);
            }

            Flush(words, current);
            return words;
        }

        /// <summary>
        /// The Anointed key for <paramref name="vendorKey"/>: Reference gives PascalCase, Value gives the same with the first
        /// character lowered (camelCase). Acronyms render as one word ("SKU" gives "Sku").
        /// </summary>
        public static string ToOurs(string vendorKey, WireValueKind kind)
        {
            ArgumentNullException.ThrowIfNull(vendorKey);
            string pascal = ToPascal(Tokenize(vendorKey));
            if (kind == WireValueKind.Value && pascal.Length > 0)
            {
                return char.ToLowerInvariant(pascal[0]) + pascal.Substring(1);
            }

            return pascal;
        }

        /// <summary>PascalCase of the words: each word first char upper, the rest lower, concatenated.</summary>
        public static string ToPascal(IReadOnlyList<string> words)
        {
            ArgumentNullException.ThrowIfNull(words);
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < words.Count; i++)
            {
                AppendPascalWord(builder, words[i]);
            }

            return builder.ToString();
        }

        /// <summary>
        /// The vendor key for an Anointed key: the profile's exception for the PascalCase form of <paramref name="ourKey"/>
        /// when there is one, else the key re-rendered in the profile's style.
        /// </summary>
        /// <exception cref="ArgumentException">The key has no words (see <see cref="IsAutoOpaque"/>).</exception>
        public static string ToVendor(string ourKey, WireProfile profile)
        {
            ArgumentNullException.ThrowIfNull(ourKey);
            ArgumentNullException.ThrowIfNull(profile);
            if (ourKey.Length == 0)
            {
                throw new ArgumentException("An empty key has no vendor form.", nameof(ourKey));
            }

            string pascal = char.ToUpperInvariant(ourKey[0]) + ourKey.Substring(1);
            string? exception;
            if (profile.KeyExceptions.TryGetValue(pascal, out exception))
            {
                return exception;
            }

            IReadOnlyList<string> words = Tokenize(pascal);
            if (words.Count == 0)
            {
                throw new ArgumentException($"The key '{ourKey}' has no words, so it has no vendor form.", nameof(ourKey));
            }

            return Render(words, profile.Style);
        }

        private static void AppendPascalWord(StringBuilder builder, string word)
        {
            if (word.Length == 0)
            {
                return;
            }

            builder.Append(char.ToUpperInvariant(word[0]));
            builder.Append(word.Substring(1).ToLowerInvariant());
        }

        private static void AppendSeparated(StringBuilder builder, string word, char separator, int index)
        {
            if (index > 0)
            {
                builder.Append(separator);
            }

            builder.Append(word);
        }

        private static void Flush(List<string> words, StringBuilder current)
        {
            if (current.Length > 0)
            {
                words.Add(current.ToString());
                current.Clear();
            }
        }

        private static bool IsAsciiDigit(char c) => c >= '0' && c <= '9';

        private static bool IsKeyChar(char c) =>
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || IsAsciiDigit(c) || c == '_' || c == '.' || c == '-';

        private static bool IsObjectId(string key)
        {
            if (key.Length != 24)
            {
                return false;
            }

            for (int i = 0; i < key.Length; i++)
            {
                char c = key[i];
                bool hex = IsAsciiDigit(c) || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool OpensWord(string key, int index)
        {
            char previous = key[index - 1];
            bool lowerOrDigitToUpper = char.IsLower(previous) || char.IsDigit(previous);
            bool acronymEnd = char.IsUpper(previous) && index + 1 < key.Length && char.IsLower(key[index + 1]);
            return lowerOrDigitToUpper || acronymEnd;
        }
    }
}
