// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>The kind of a loaded template node.</summary>
    internal enum TemplateNodeKind
    {
        /// <summary>Not determined; no node has this kind.</summary>
        None = 0,

        /// <summary>A mapping of keys to values.</summary>
        Mapping = 1,

        /// <summary>A sequence of values.</summary>
        Sequence = 2,

        /// <summary>One scalar value, or null for an empty or null value.</summary>
        Scalar = 3,
    }

    /// <summary>
    /// One node of the intermediate tree that both template readers build, with its 1-based file position. The
    /// builder turns this tree into a <see cref="ReportTemplate"/>.
    /// </summary>
    internal sealed class TemplateNode
    {
        private static readonly IReadOnlyList<KeyValuePair<string, TemplateNode>> NoEntries =
            Array.Empty<KeyValuePair<string, TemplateNode>>();

        private static readonly IReadOnlyList<TemplateNode> NoItems = Array.Empty<TemplateNode>();

        private TemplateNode(
            TemplateNodeKind kind,
            int line,
            int column,
            string? Scalar,
            IReadOnlyList<KeyValuePair<string, TemplateNode>> Entries,
            IReadOnlyList<TemplateNode> Items)
        {
            this.kind = kind;
            this.line = line;
            this.column = column;
            this.Scalar = Scalar;
            this.Entries = Entries;
            this.Items = Items;
        }

        /// <summary>What the node holds.</summary>
        internal TemplateNodeKind kind { get; }

        /// <summary>The 1-based line where the node starts.</summary>
        internal int line { get; }

        /// <summary>The 1-based column where the node starts.</summary>
        internal int column { get; }

        /// <summary>The scalar text, or null when the value is empty or JSON null.</summary>
        internal string? Scalar { get; }

        /// <summary>The entries of a mapping, in file order.</summary>
        internal IReadOnlyList<KeyValuePair<string, TemplateNode>> Entries { get; }

        /// <summary>The items of a sequence, in file order.</summary>
        internal IReadOnlyList<TemplateNode> Items { get; }

        /// <summary>Makes a scalar node.</summary>
        /// <param name="value">The text, or null for an empty value.</param>
        /// <param name="line">The 1-based line. 1 or more.</param>
        /// <param name="column">The 1-based column. 1 or more.</param>
        /// <returns>The node.</returns>
        /// <exception cref="ArgumentException">A position is below 1.</exception>
        internal static TemplateNode CreateScalar(string? value, int line, int column)
        {
            RequirePosition(line, column);
            return new TemplateNode(TemplateNodeKind.Scalar, line, column, value, NoEntries, NoItems);
        }

        /// <summary>Makes a mapping node.</summary>
        /// <param name="entries">The entries, in file order. Not null, and no duplicate key.</param>
        /// <param name="line">The 1-based line. 1 or more.</param>
        /// <param name="column">The 1-based column. 1 or more.</param>
        /// <returns>The node.</returns>
        /// <exception cref="ArgumentException">A position is below 1, an entry is null or a key repeats.</exception>
        internal static TemplateNode CreateMapping(
            IReadOnlyList<KeyValuePair<string, TemplateNode>> entries,
            int line,
            int column)
        {
            RequirePosition(line, column);
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < entries.Count; i++)
            {
                string key = entries[i].Key;
                if (string.IsNullOrEmpty(key))
                {
                    throw new ArgumentException("A mapping entry needs a key.", nameof(entries));
                }
                if (entries[i].Value == null)
                {
                    throw new ArgumentException("Mapping key '" + key + "' has no value.", nameof(entries));
                }
                if (!keys.Add(key))
                {
                    throw new ArgumentException("Mapping key '" + key + "' appears twice.", nameof(entries));
                }
            }
            return new TemplateNode(TemplateNodeKind.Mapping, line, column, null, entries, NoItems);
        }

        /// <summary>Makes a sequence node.</summary>
        /// <param name="items">The items, in file order. Not null, and no null item.</param>
        /// <param name="line">The 1-based line. 1 or more.</param>
        /// <param name="column">The 1-based column. 1 or more.</param>
        /// <returns>The node.</returns>
        /// <exception cref="ArgumentException">A position is below 1, or an item is null.</exception>
        internal static TemplateNode CreateSequence(IReadOnlyList<TemplateNode> items, int line, int column)
        {
            RequirePosition(line, column);
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null)
                {
                    throw new ArgumentException("A sequence item must not be null.", nameof(items));
                }
            }
            return new TemplateNode(TemplateNodeKind.Sequence, line, column, null, NoEntries, items);
        }

        private static void RequirePosition(int line, int column)
        {
            if (line < 1)
            {
                throw new ArgumentException("A line number starts at 1, not " + line + ".", nameof(line));
            }
            if (column < 1)
            {
                throw new ArgumentException("A column number starts at 1, not " + column + ".", nameof(column));
            }
        }
    }
}
