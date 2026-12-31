// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;

namespace AnointedAutomation.Templating
{
    /// <summary>
    /// A parsed, immutable and thread-safe template. Create one with <see cref="TemplateParser.Parse(string, TemplateOptions)"/>.
    /// </summary>
    public sealed class Template
    {
        private static readonly Type[] IntegerAndDecimalTypes =
        {
            typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(int),
            typeof(uint), typeof(long), typeof(ulong), typeof(decimal)
        };

        /// <summary>
        /// Creates a template from its root nodes and options.
        /// </summary>
        /// <param name="rootNodes">The root nodes in source order.</param>
        /// <param name="options">The options the source was parsed with.</param>
        /// <exception cref="ArgumentNullException"><paramref name="rootNodes"/> or <paramref name="options"/> is null, or a root node is null.</exception>
        internal Template(IReadOnlyList<TemplateNode> rootNodes, TemplateOptions options)
        {
            if (object.ReferenceEquals(rootNodes, null))
            {
                throw new ArgumentNullException(nameof(rootNodes));
            }

            if (object.ReferenceEquals(options, null))
            {
                throw new ArgumentNullException(nameof(options));
            }

            List<TemplateNode> copy = new List<TemplateNode>(rootNodes.Count);
            for (int i = 0; i < rootNodes.Count; i++)
            {
                TemplateNode node = rootNodes[i];
                if (object.ReferenceEquals(node, null))
                {
                    throw new ArgumentNullException(nameof(rootNodes), "The root node at index " + i + " is null.");
                }

                copy.Add(node);
            }

            RootNodes = copy.AsReadOnly();
            Options = options;
        }

        /// <summary>Gets the options the template was parsed with.</summary>
        public TemplateOptions Options { get; }

        /// <summary>Gets the root nodes in source order.</summary>
        internal IReadOnlyList<TemplateNode> RootNodes { get; }

        /// <summary>
        /// Renders the template against <paramref name="values"/>, substituting variables and evaluating
        /// <c>{{#if}}</c> blocks.
        /// </summary>
        /// <param name="values">The values to look up. A path walks nested <see cref="IReadOnlyDictionary{TKey,TValue}"/> values only.</param>
        /// <returns>The rendered text and the missing keys in first-seen order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="values"/> is null.</exception>
        /// <exception cref="TemplateRenderException">
        /// A key is missing and <see cref="TemplateOptions.Strict"/> is true, or a value cannot be formatted as text.
        /// </exception>
        public RenderResult Render(IReadOnlyDictionary<string, object?> values)
        {
            if (object.ReferenceEquals(values, null))
            {
                throw new ArgumentNullException(nameof(values));
            }

            RenderContext context = new RenderContext(values, Options);
            RenderNodes(RootNodes, context);
            return new RenderResult(context.Output.ToString(), context.MissingKeys);
        }

        /// <summary>
        /// Encodes a substituted value for HTML mode; plain text mode returns it unchanged.
        /// </summary>
        /// <param name="text">The text to encode.</param>
        /// <param name="mode">The output mode.</param>
        /// <returns>The encoded text, or the original text in plain text mode.</returns>
        private static string Encode(string text, TemplateOutputMode mode)
        {
            if (mode == TemplateOutputMode.Html)
            {
                return WebUtility.HtmlEncode(text);
            }

            return text;
        }

        /// <summary>
        /// Formats one value as text: null as empty, a string as is, a boolean as true or false, and any other
        /// <see cref="IFormattable"/> with the invariant culture. HTML mode encodes the result.
        /// </summary>
        /// <param name="value">The value to format.</param>
        /// <param name="path">The dotted path of the variable, used in the error message.</param>
        /// <param name="line">The 1-based line of the tag.</param>
        /// <param name="column">The 1-based column of the tag.</param>
        /// <param name="mode">The output mode.</param>
        /// <returns>The formatted text.</returns>
        /// <exception cref="TemplateRenderException">The value is not a string, a boolean or an <see cref="IFormattable"/>.</exception>
        private static string FormatValue(object? value, string path, int line, int column, TemplateOutputMode mode)
        {
            if (object.ReferenceEquals(value, null))
            {
                return string.Empty;
            }

            Type type = value.GetType();
            if (type == typeof(string))
            {
                return Encode((string)value, mode);
            }

            if (type == typeof(bool))
            {
                return Encode(((bool)value) ? "true" : "false", mode);
            }

            if (typeof(IFormattable).IsAssignableFrom(type))
            {
                string text = ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture);
                return Encode(text, mode);
            }

            throw new TemplateRenderException(
                "The value at '" + path + "' has type " + type.FullName + ", which cannot be formatted as text.",
                path,
                line,
                column);
        }

        /// <summary>
        /// Tells whether a numeric value is zero. Non-numeric values return false.
        /// </summary>
        /// <param name="value">The value to check.</param>
        /// <returns>True for a numeric zero, false otherwise.</returns>
        private static bool IsNumericZero(object value)
        {
            Type type = value.GetType();
            if (type == typeof(float) || type == typeof(double))
            {
                return Convert.ToDouble(value) == 0d;
            }

            for (int i = 0; i < IntegerAndDecimalTypes.Length; i++)
            {
                if (type == IntegerAndDecimalTypes[i])
                {
                    return Convert.ToDecimal(value) == 0m;
                }
            }

            return false;
        }

        /// <summary>
        /// Applies the truth rule: false for null, false, an empty string, a numeric zero, or an
        /// <see cref="ICollection"/> with count zero; true otherwise.
        /// </summary>
        /// <param name="value">The value to test.</param>
        /// <returns>True when the value is truthy.</returns>
        private static bool IsTrue(object? value)
        {
            if (object.ReferenceEquals(value, null))
            {
                return false;
            }

            Type type = value.GetType();
            if (type == typeof(bool))
            {
                return (bool)value;
            }

            if (type == typeof(string))
            {
                return !string.IsNullOrEmpty((string)value);
            }

            if (IsNumericZero(value))
            {
                return false;
            }

            if (typeof(ICollection).IsAssignableFrom(type))
            {
                return ((ICollection)value).Count != 0;
            }

            return true;
        }

        /// <summary>
        /// Renders one conditional block: the then nodes when the condition is truthy, the else nodes otherwise.
        /// </summary>
        /// <param name="node">The conditional block.</param>
        /// <param name="context">The render state.</param>
        /// <exception cref="TemplateRenderException">The condition is missing and strict mode is on.</exception>
        private static void RenderConditional(IfNode node, RenderContext context)
        {
            object? value;
            if (!context.TryResolve(node.Segments, out value))
            {
                if (context.Options.Strict)
                {
                    throw new TemplateRenderException(
                        "The variable '" + node.Path + "' is missing.",
                        node.Path,
                        node.Line,
                        node.Column);
                }

                RenderNodes(node.ElseNodes, context);
                return;
            }

            if (IsTrue(value))
            {
                RenderNodes(node.ThenNodes, context);
                return;
            }

            RenderNodes(node.ElseNodes, context);
        }

        /// <summary>
        /// Renders one node into the context output.
        /// </summary>
        /// <param name="node">The node to render.</param>
        /// <param name="context">The render state.</param>
        /// <exception cref="InvalidOperationException">The node type is unknown.</exception>
        private static void RenderNode(TemplateNode node, RenderContext context)
        {
            switch (node)
            {
                case TextNode text:
                    context.Output.Append(text.Text);
                    break;
                case VariableNode variable:
                    RenderVariable(variable, context);
                    break;
                case IfNode conditional:
                    RenderConditional(conditional, context);
                    break;
                default:
                    throw new InvalidOperationException(
                        "Unknown template node type '" + node.GetType().FullName + "'.");
            }
        }

        /// <summary>
        /// Renders a list of nodes in order into the context output.
        /// </summary>
        /// <param name="nodes">The nodes to render.</param>
        /// <param name="context">The render state.</param>
        private static void RenderNodes(IReadOnlyList<TemplateNode> nodes, RenderContext context)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                RenderNode(nodes[i], context);
            }
        }

        /// <summary>
        /// Renders one variable substitution, or records the path as missing in non-strict mode.
        /// </summary>
        /// <param name="node">The variable node.</param>
        /// <param name="context">The render state.</param>
        /// <exception cref="TemplateRenderException">The path is missing in strict mode or the value cannot be formatted.</exception>
        private static void RenderVariable(VariableNode node, RenderContext context)
        {
            object? value;
            if (!context.TryResolve(node.Segments, out value))
            {
                if (context.Options.Strict)
                {
                    throw new TemplateRenderException(
                        "The variable '" + node.Path + "' is missing.",
                        node.Path,
                        node.Line,
                        node.Column);
                }

                context.AddMissing(node.Path);
                return;
            }

            string text = FormatValue(value, node.Path, node.Line, node.Column, context.Options.OutputMode);
            context.Output.Append(text);
        }

        /// <summary>
        /// The mutable render state for one template render: the output, the source values, the options and the
        /// missing keys reported in first-seen order.
        /// </summary>
        private sealed class RenderContext
        {
            /// <summary>
            /// Creates the state for one render.
            /// </summary>
            /// <param name="values">The values the template renders against.</param>
            /// <param name="options">The options the template was parsed with.</param>
            internal RenderContext(IReadOnlyDictionary<string, object?> values, TemplateOptions options)
            {
                Values = values;
                Options = options;
                Output = new StringBuilder();
                MissingKeys = new List<string>();
                MissingKeySet = new HashSet<string>();
            }

            /// <summary>Gets the missing keys in first-seen order.</summary>
            internal List<string> MissingKeys { get; }

            /// <summary>Gets the missing keys already reported.</summary>
            internal HashSet<string> MissingKeySet { get; }

            /// <summary>Gets the options the template was parsed with.</summary>
            internal TemplateOptions Options { get; }

            /// <summary>Gets the output written so far.</summary>
            internal StringBuilder Output { get; }

            /// <summary>Gets the values the template renders against.</summary>
            internal IReadOnlyDictionary<string, object?> Values { get; }

            /// <summary>
            /// Records a missing key once, in first-seen order.
            /// </summary>
            /// <param name="path">The missing path.</param>
            internal void AddMissing(string path)
            {
                if (MissingKeySet.Add(path))
                {
                    MissingKeys.Add(path);
                }
            }

            /// <summary>
            /// Resolves a dotted path through nested read-only dictionaries.
            /// </summary>
            /// <param name="segments">The path segments in order.</param>
            /// <param name="value">Receives the value when the whole path is present; null otherwise.</param>
            /// <returns>True when the whole path is present, false when a key is missing or an intermediate value is not a dictionary.</returns>
            internal bool TryResolve(IReadOnlyList<string> segments, out object? value)
            {
                value = null;
                object? current = Values;
                for (int i = 0; i < segments.Count; i++)
                {
                    if (object.ReferenceEquals(current, null))
                    {
                        value = null;
                        return false;
                    }

                    Type currentType = current.GetType();
                    if (!typeof(IReadOnlyDictionary<string, object?>).IsAssignableFrom(currentType))
                    {
                        value = null;
                        return false;
                    }

                    IReadOnlyDictionary<string, object?> dictionary = (IReadOnlyDictionary<string, object?>)current;
                    if (!dictionary.TryGetValue(segments[i], out value))
                    {
                        value = null;
                        return false;
                    }

                    current = value;
                }

                return true;
            }
        }
    }
}
