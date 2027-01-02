// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>One <c>ListItem</c> of a <c>BreadcrumbList</c>.</summary>
    public sealed class JsonLdBreadcrumbItem
    {
        /// <summary>Creates a breadcrumb item.</summary>
        /// <param name="name">The visible label. Not null or empty.</param>
        /// <param name="item">The page URL; the last crumb may omit it.</param>
        /// <exception cref="ArgumentException"><paramref name="name"/> is null or empty.</exception>
        public JsonLdBreadcrumbItem(string name, string? item = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A breadcrumb item needs a name.", nameof(name));
            }
            Name = name;
            Item = item;
        }

        /// <summary>The page URL, when the crumb links somewhere.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Item { get; }

        /// <summary>The visible label.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Writes the item at a 1-based position.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <param name="position">The 1-based position in the trail.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target, int position)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "ListItem";
            target["position"] = position;
            target["name"] = Name;
            JsonLdRules.Put(target, "item", Item);
        }
    }
}
