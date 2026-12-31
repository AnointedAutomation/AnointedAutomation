// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The prompt of one model call and the members it asks about.
    /// </summary>
    public sealed class DocPrompt
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocPrompt"/> class.
        /// </summary>
        /// <param name="text">The prompt.</param>
        /// <param name="items">The members asked about.</param>
        public DocPrompt(string text, IReadOnlyList<DocWorkItem> items)
        {
            Text = text;
            Items = items;
        }

        /// <summary>
        /// Gets the members asked about.
        /// </summary>
        public IReadOnlyList<DocWorkItem> Items { get; }

        /// <summary>
        /// Gets the prompt.
        /// </summary>
        public string Text { get; }
    }
}
