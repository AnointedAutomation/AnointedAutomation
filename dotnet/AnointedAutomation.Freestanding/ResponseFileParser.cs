// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using AnointedAutomation.Freestanding.Linking;

namespace AnointedAutomation.Freestanding
{
    /// <summary>
    /// Parses a freestanding build response file.
    /// </summary>
    public static class ResponseFileParser
    {
        /// <summary>
        /// Parses a response file into a build request.
        /// </summary>
        /// <param name="path">The response file path.</param>
        /// <returns>The build request.</returns>
        public static FreestandingBuildRequest Parse(string path)
        {
            if (path == null)
            {
                throw new ArgumentNullException("path");
            }

            string fullPath = Path.GetFullPath(path);
            string baseDirectory = Path.GetDirectoryName(fullPath);
            if (baseDirectory == null)
            {
                throw new ArgumentException("Response file directory was not found.", "path");
            }

            string[] lines = File.ReadAllLines(fullPath);
            List<string> sources = new List<string>();
            List<string> references = new List<string>();
            List<FreestandingObject> objects = new List<FreestandingObject>();
            List<string> allowedExterns = new List<string>();
            string imageBaseText = string.Empty;
            string entry = string.Empty;
            string outputDirectory = string.Empty;
            string outputName = string.Empty;
            string defineConstants = string.Empty;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.Equals(line, string.Empty, StringComparison.Ordinal))
                {
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq < 0)
                {
                    if (string.Equals(defineConstants, string.Empty, StringComparison.Ordinal))
                    {
                        throw new ArgumentException("Invalid response file line: " + line, "path");
                    }

                    defineConstants = string.Concat(defineConstants, ";", line);
                    continue;
                }

                string key = line.Substring(0, eq);
                string value = line.Substring(eq + 1);
                if (string.Equals(key, "source", StringComparison.Ordinal))
                {
                    sources.Add(ResolvePath(baseDirectory, value));
                }
                else if (string.Equals(key, "reference", StringComparison.Ordinal))
                {
                    references.Add(ResolvePath(baseDirectory, value));
                }
                else if (string.Equals(key, "object", StringComparison.Ordinal))
                {
                    ParseObject(value, objects, baseDirectory);
                }
                else if (string.Equals(key, "allowed-extern", StringComparison.Ordinal))
                {
                    allowedExterns.Add(value);
                }
                else if (string.Equals(key, "image-base", StringComparison.Ordinal))
                {
                    imageBaseText = value;
                }
                else if (string.Equals(key, "entry", StringComparison.Ordinal))
                {
                    entry = value;
                }
                else if (string.Equals(key, "output-dir", StringComparison.Ordinal))
                {
                    outputDirectory = ResolvePath(baseDirectory, value);
                }
                else if (string.Equals(key, "output-name", StringComparison.Ordinal))
                {
                    outputName = value;
                }
                else if (string.Equals(key, "define", StringComparison.Ordinal))
                {
                    defineConstants = value;
                }
                else
                {
                    throw new ArgumentException("Unknown response file key: " + key, "path");
                }
            }

            if (string.Equals(imageBaseText, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("Missing image-base.", "path");
            }

            ulong imageBase = ParseHex(imageBaseText);
            return new FreestandingBuildRequest(sources.ToImmutableArray(), references.ToImmutableArray(), objects.ToImmutableArray(), allowedExterns.ToImmutableArray(), imageBase, entry, outputDirectory, outputName, defineConstants);
        }

        private static void ParseObject(string value, List<FreestandingObject> objects, string baseDirectory)
        {
            string[] parts = value.Split('|');
            string path = ResolvePath(baseDirectory, parts[0]);
            ImmutableArray<string>.Builder allowed = ImmutableArray.CreateBuilder<string>();
            for (int i = 1; i < parts.Length; i++)
            {
                if (string.Equals(parts[i], string.Empty, StringComparison.Ordinal))
                {
                    continue;
                }

                string[] symbols = parts[i].Split(';');
                for (int j = 0; j < symbols.Length; j++)
                {
                    if (!string.Equals(symbols[j], string.Empty, StringComparison.Ordinal))
                    {
                        allowed.Add(symbols[j]);
                    }
                }
            }

            byte[] bytes = File.ReadAllBytes(path);
            objects.Add(new FreestandingObject(path, bytes, allowed.ToImmutable()));
        }

        private static string ResolvePath(string baseDirectory, string value)
        {
            if (Path.IsPathRooted(value))
            {
                return Path.GetFullPath(value);
            }

            return Path.GetFullPath(Path.Combine(baseDirectory, value));
        }

        private static ulong ParseHex(string value)
        {
            string text = value;
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                text = text.Substring(2);
            }

            return ulong.Parse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }
    }
}
