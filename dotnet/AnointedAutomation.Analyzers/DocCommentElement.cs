// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// One top-level element of a doc comment, located in the tree of the declaration that carries it.
    /// </summary>
    internal sealed class DocCommentElement
    {
        internal readonly bool hasContent;
        internal readonly bool hasCref;
        internal readonly Location Location;
        internal readonly string Name;
        internal readonly string Tag;

        /// <summary>Creates an element.</summary>
        /// <param name="tag">The element name.</param>
        /// <param name="name">Where to report a missing element.</param>
        /// <param name="hasContent">Whether the element has content.</param>
        /// <param name="hasCref">Whether the element has a cref.</param>
        /// <param name="location">Where to report.</param>
        internal DocCommentElement(string tag, string name, bool hasContent, bool hasCref, Location location)
        {
            Tag = tag;
            Name = name;
            this.hasContent = hasContent;
            this.hasCref = hasCref;
            Location = location;
        }
    }
}
