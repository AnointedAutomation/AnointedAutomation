// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The organization data a report is filled from, as one JSON object. A template field names a value by path, so
    /// the same data fills a JSON-defined template and a YAML-defined template alike. The data is read once and never
    /// changes, and no network call is made.
    /// </summary>
    public sealed class ProgramData
    {
        private readonly TemplateNode root;
        private readonly JsonElement jsonRoot;

        private ProgramData(TemplateNode root, JsonElement jsonRoot)
        {
            this.root = root;
            this.jsonRoot = jsonRoot;
        }

        /// <summary>Reads program data from a JSON object.</summary>
        /// <param name="json">The whole JSON text. Not blank.</param>
        /// <returns>The program data.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="json"/> is blank.</exception>
        /// <exception cref="GrantKitFormatException">An object repeats a key, or text follows the value.</exception>
        /// <exception cref="System.Text.Json.JsonException">The text is not valid JSON.</exception>
        public static ProgramData FromJson(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("The program data JSON is blank.", nameof(json));
            }

            TemplateNode nodeRoot = JsonTemplateReader.Read(json);
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                return new ProgramData(nodeRoot, document.RootElement.Clone());
            }
        }

        /// <summary>The program data as one JSON element, for the path resolver and the transform runner.</summary>
        internal JsonElement JsonRoot
        {
            get { return jsonRoot; }
        }

        /// <summary>
        /// Finds the value at a path. A path is a dotted key walk, and <c>[n]</c> takes one item of a sequence, for
        /// example <c>organization.name</c> or <c>programs[0].served</c>.
        /// </summary>
        /// <param name="path">The path. Not blank.</param>
        /// <returns>The value, or null when the data has no value there.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="path"/> is blank or is not a valid path.</exception>
        internal TemplateNode? Find(string path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A program data path must not be blank.", nameof(path));
            }

            IReadOnlyList<ProgramPathStep> steps = Parse(path);
            TemplateNode? current = root;
            for (int i = 0; i < steps.Count; i++)
            {
                if (current == null)
                {
                    return null;
                }

                current = Step(current, steps[i]);
            }

            return current;
        }

        private static TemplateNode? Step(TemplateNode node, ProgramPathStep step)
        {
            if (node.kind != TemplateNodeKind.Mapping)
            {
                return null;
            }

            TemplateNode? found = null;
            for (int i = 0; i < node.Entries.Count; i++)
            {
                if (string.Equals(node.Entries[i].Key, step.Key, StringComparison.Ordinal))
                {
                    found = node.Entries[i].Value;
                    break;
                }
            }

            if (found == null)
            {
                return null;
            }
            if (step.index < 0)
            {
                return found;
            }
            if (found.kind != TemplateNodeKind.Sequence)
            {
                return null;
            }
            if (step.index >= found.Items.Count)
            {
                return null;
            }

            return found.Items[step.index];
        }

        private static IReadOnlyList<ProgramPathStep> Parse(string path)
        {
            List<ProgramPathStep> steps = new List<ProgramPathStep>();
            int position = 0;
            while (position < path.Length)
            {
                int keyStart = position;
                while (position < path.Length
                    && path[position] != '.'
                    && path[position] != '['
                    && path[position] != ']')
                {
                    position++;
                }

                if (position == keyStart)
                {
                    throw new ArgumentException(
                        "Program data path '" + path + "' has an empty key.", nameof(path));
                }

                string key = path.Substring(keyStart, position - keyStart);
                int index = -1;
                if (position < path.Length && path[position] == '[')
                {
                    position++;
                    int indexStart = position;
                    while (position < path.Length && IsAsciiDigit(path[position]))
                    {
                        position++;
                    }

                    if (position == indexStart)
                    {
                        throw new ArgumentException(
                            "Program data path '" + path + "' has an index without digits.", nameof(path));
                    }
                    if (position >= path.Length || path[position] != ']')
                    {
                        throw new ArgumentException(
                            "Program data path '" + path + "' has an index without a closing bracket.", nameof(path));
                    }

                    string digits = path.Substring(indexStart, position - indexStart);
                    if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out index))
                    {
                        throw new ArgumentException(
                            "Program data path '" + path + "' has an index that is too large.", nameof(path));
                    }

                    position++;
                }

                steps.Add(new ProgramPathStep(key, index));
                if (position < path.Length)
                {
                    if (path[position] != '.')
                    {
                        throw new ArgumentException(
                            "Program data path '" + path + "' has a character no segment or index can hold.",
                            nameof(path));
                    }

                    position++;
                    if (position == path.Length)
                    {
                        throw new ArgumentException(
                            "Program data path '" + path + "' ends with a dot.", nameof(path));
                    }
                }
            }

            return steps.AsReadOnly();
        }

        private static bool IsAsciiDigit(char value)
        {
            return value >= '0' && value <= '9';
        }
    }

    /// <summary>One key of a program data path, with an optional sequence index.</summary>
    internal sealed class ProgramPathStep
    {
        /// <summary>Creates one path step.</summary>
        /// <param name="Key">The mapping key. Not blank.</param>
        /// <param name="index">The sequence index, or -1 when the step takes no item.</param>
        internal ProgramPathStep(string Key, int index)
        {
            this.Key = Key;
            this.index = index;
        }

        /// <summary>The mapping key.</summary>
        internal string Key { get; }

        /// <summary>The sequence index, or -1 when the step takes no item.</summary>
        internal int index { get; }
    }
}
