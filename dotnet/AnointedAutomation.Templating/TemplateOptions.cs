// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Templating
{
    /// <summary>
    /// How a template writes substituted values: as plain text, or HTML-encoded with
    /// <see cref="System.Net.WebUtility.HtmlEncode(string)"/>.
    /// </summary>
    public enum TemplateOutputMode
    {
        /// <summary>Substituted values are written unchanged.</summary>
        PlainText = 0,

        /// <summary>Substituted values are HTML-encoded; literal template text is never encoded.</summary>
        Html = 1
    }

    /// <summary>
    /// The options a template is parsed and rendered with. Every value is required and validated on creation.
    /// </summary>
    public sealed class TemplateOptions
    {
        /// <summary>
        /// Creates the options and checks the nesting depth and output mode up front.
        /// </summary>
        /// <param name="maxNestingDepth">The deepest allowed nesting of <c>{{#if}}</c> blocks, in [1, 64].</param>
        /// <param name="strict">True to throw on a missing key when rendering; false to render an empty string and report the key.</param>
        /// <param name="outputMode">Plain text or HTML-escaped values.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="maxNestingDepth"/> is outside [1, 64], or <paramref name="outputMode"/> is not a defined
        /// <see cref="TemplateOutputMode"/> value.
        /// </exception>
        public TemplateOptions(int maxNestingDepth, bool strict, TemplateOutputMode outputMode)
        {
            if (maxNestingDepth < 1 || maxNestingDepth > 64)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxNestingDepth),
                    maxNestingDepth,
                    "The maximum nesting depth must be in [1, 64], but it is " + maxNestingDepth + ".");
            }

            bool outputModeKnown = outputMode == TemplateOutputMode.PlainText || outputMode == TemplateOutputMode.Html;
            if (!outputModeKnown)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(outputMode),
                    outputMode,
                    "The output mode must be PlainText or Html, but it is " + outputMode + ".");
            }

            MaxNestingDepth = maxNestingDepth;
            Strict = strict;
            OutputMode = outputMode;
        }

        /// <summary>Gets the deepest allowed nesting of <c>{{#if}}</c> blocks, in [1, 64].</summary>
        public int MaxNestingDepth { get; }

        /// <summary>Gets the output mode used for substituted values.</summary>
        public TemplateOutputMode OutputMode { get; }

        /// <summary>Gets whether a missing key throws instead of rendering an empty string.</summary>
        public bool Strict { get; }
    }
}
