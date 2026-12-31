// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Templating
{
    /// <summary>
    /// One parsed piece of a template: literal text, a variable substitution or a conditional block.
    /// </summary>
    internal abstract class TemplateNode
    {
        /// <summary>
        /// Creates a node with the 1-based source position where it starts.
        /// </summary>
        /// <param name="line">The 1-based line where the node starts.</param>
        /// <param name="column">The 1-based column where the node starts.</param>
        protected TemplateNode(int line, int column)
        {
            if (line < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(line),
                    line,
                    "The line must be 1 or greater, but it is " + line + ".");
            }

            if (column < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(column),
                    column,
                    "The column must be 1 or greater, but it is " + column + ".");
            }

            Line = line;
            Column = column;
        }

        /// <summary>Gets the 1-based column where the node starts.</summary>
        internal int Column { get; }

        /// <summary>Gets the 1-based line where the node starts.</summary>
        internal int Line { get; }
    }

    /// <summary>
    /// Literal template text, including text produced by an escaped delimiter.
    /// </summary>
    internal sealed class TextNode : TemplateNode
    {
        /// <summary>
        /// Creates a text node.
        /// </summary>
        /// <param name="text">The literal text; never null.</param>
        /// <param name="line">The 1-based line where the text starts.</param>
        /// <param name="column">The 1-based column where the text starts.</param>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        internal TextNode(string text, int line, int column)
            : base(line, column)
        {
            if (object.ReferenceEquals(text, null))
            {
                throw new ArgumentNullException(nameof(text));
            }

            Text = text;
        }

        /// <summary>Gets the literal text.</summary>
        internal string Text { get; }
    }

    /// <summary>
    /// A <c>{{path}}</c> variable substitution.
    /// </summary>
    internal sealed class VariableNode : TemplateNode
    {
        /// <summary>
        /// Creates a variable node.
        /// </summary>
        /// <param name="path">The dotted variable path as written, for example <c>user.name</c>.</param>
        /// <param name="segments">The path segments in order; at least one.</param>
        /// <param name="line">The 1-based line of the tag.</param>
        /// <param name="column">The 1-based column of the tag.</param>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> or <paramref name="segments"/> is null, or a segment is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="path"/> is empty, or <paramref name="segments"/> is empty.</exception>
        internal VariableNode(string path, IReadOnlyList<string> segments, int line, int column)
            : base(line, column)
        {
            Path = CheckPath(path);
            Segments = CopySegments(segments);
        }

        /// <summary>Gets the dotted variable path as written.</summary>
        internal string Path { get; }

        /// <summary>Gets the path segments in order.</summary>
        internal IReadOnlyList<string> Segments { get; }

        /// <summary>
        /// Checks the path text and returns it.
        /// </summary>
        /// <param name="path">The path text.</param>
        /// <returns>The path text.</returns>
        /// <exception cref="ArgumentNullException">The path is null.</exception>
        /// <exception cref="ArgumentException">The path is empty.</exception>
        private static string CheckPath(string path)
        {
            if (object.ReferenceEquals(path, null))
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (path.Length == 0)
            {
                throw new ArgumentException("A variable path must not be empty.", nameof(path));
            }

            return path;
        }

        /// <summary>
        /// Copies the path segments and refuses a null entry or an empty list.
        /// </summary>
        /// <param name="segments">The path segments.</param>
        /// <returns>A read-only copy of the segments.</returns>
        /// <exception cref="ArgumentNullException">The list is null or holds a null entry.</exception>
        /// <exception cref="ArgumentException">The list is empty.</exception>
        private static IReadOnlyList<string> CopySegments(IReadOnlyList<string> segments)
        {
            if (object.ReferenceEquals(segments, null))
            {
                throw new ArgumentNullException(nameof(segments));
            }

            if (segments.Count == 0)
            {
                throw new ArgumentException("A variable path needs at least one segment.", nameof(segments));
            }

            List<string> copy = new List<string>(segments.Count);
            for (int i = 0; i < segments.Count; i++)
            {
                string segment = segments[i];
                if (object.ReferenceEquals(segment, null))
                {
                    throw new ArgumentNullException(nameof(segments), "The path segment at index " + i + " is null.");
                }

                copy.Add(segment);
            }

            return copy.AsReadOnly();
        }
    }

    /// <summary>
    /// A <c>{{#if path}}...{{else}}...{{/if}}</c> conditional block.
    /// </summary>
    internal sealed class IfNode : TemplateNode
    {
        /// <summary>
        /// Creates an empty conditional block and records its opening tag position.
        /// </summary>
        /// <param name="path">The dotted condition path as written.</param>
        /// <param name="segments">The path segments in order; at least one.</param>
        /// <param name="line">The 1-based line of the opening tag.</param>
        /// <param name="column">The 1-based column of the opening tag.</param>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> or <paramref name="segments"/> is null, or a segment is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="path"/> is empty, or <paramref name="segments"/> is empty.</exception>
        internal IfNode(string path, IReadOnlyList<string> segments, int line, int column)
            : base(line, column)
        {
            Path = CheckPath(path);
            Segments = CopySegments(segments);
            ThenNodes = new List<TemplateNode>();
            ElseNodes = new List<TemplateNode>();
        }

        /// <summary>Gets the nodes rendered when the condition is false.</summary>
        internal List<TemplateNode> ElseNodes { get; }

        /// <summary>Gets or sets whether an <c>{{else}}</c> tag has opened the else branch.</summary>
        internal bool InElse { get; set; }

        /// <summary>Gets the dotted condition path as written.</summary>
        internal string Path { get; }

        /// <summary>Gets the path segments in order.</summary>
        internal IReadOnlyList<string> Segments { get; }

        /// <summary>Gets the nodes rendered when the condition is true.</summary>
        internal List<TemplateNode> ThenNodes { get; }

        /// <summary>
        /// Checks the path text and returns it.
        /// </summary>
        /// <param name="path">The path text.</param>
        /// <returns>The path text.</returns>
        /// <exception cref="ArgumentNullException">The path is null.</exception>
        /// <exception cref="ArgumentException">The path is empty.</exception>
        private static string CheckPath(string path)
        {
            if (object.ReferenceEquals(path, null))
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (path.Length == 0)
            {
                throw new ArgumentException("A condition path must not be empty.", nameof(path));
            }

            return path;
        }

        /// <summary>
        /// Copies the path segments and refuses a null entry or an empty list.
        /// </summary>
        /// <param name="segments">The path segments.</param>
        /// <returns>A read-only copy of the segments.</returns>
        /// <exception cref="ArgumentNullException">The list is null or holds a null entry.</exception>
        /// <exception cref="ArgumentException">The list is empty.</exception>
        private static IReadOnlyList<string> CopySegments(IReadOnlyList<string> segments)
        {
            if (object.ReferenceEquals(segments, null))
            {
                throw new ArgumentNullException(nameof(segments));
            }

            if (segments.Count == 0)
            {
                throw new ArgumentException("A condition path needs at least one segment.", nameof(segments));
            }

            List<string> copy = new List<string>(segments.Count);
            for (int i = 0; i < segments.Count; i++)
            {
                string segment = segments[i];
                if (object.ReferenceEquals(segment, null))
                {
                    throw new ArgumentNullException(nameof(segments), "The path segment at index " + i + " is null.");
                }

                copy.Add(segment);
            }

            return copy.AsReadOnly();
        }
    }
}
