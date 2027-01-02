// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.SEO.Meta
{
    /// <summary>
    /// One <c>&lt;meta&gt;</c> tag: the identifying attribute it uses (<c>name</c> or <c>property</c>) and its content.
    /// </summary>
    public sealed class MetaTag
    {
        /// <summary>Creates a meta tag.</summary>
        /// <param name="name">The <c>name</c> attribute, when present.</param>
        /// <param name="property">The <c>property</c> attribute (Open Graph), when present.</param>
        /// <param name="content">The <c>content</c> attribute. Null becomes an empty string.</param>
        public MetaTag(string? name, string? property, string content)
        {
            Name = name;
            Property = property;
            Content = content == null ? string.Empty : content;
        }

        /// <summary>The <c>content</c> attribute.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Content { get; }

        /// <summary>The <c>name</c> attribute, when present.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? Name { get; }

        /// <summary>The <c>property</c> attribute (Open Graph), when present.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Property { get; }
    }
}
