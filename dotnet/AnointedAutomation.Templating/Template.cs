// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Templating
{
    /// <summary>
    /// A parsed, immutable and thread-safe template. Create one with <see cref="TemplateParser.Parse(string, TemplateOptions)"/>.
    /// Rendering ships in AnointedAutomation/AnointedAutomation#1160.
    /// </summary>
    public sealed class Template
    {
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
    }
}
