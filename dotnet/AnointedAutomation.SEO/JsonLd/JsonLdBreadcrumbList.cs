// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>
    /// A schema.org <c>BreadcrumbList</c>. At least one item is required and has no default; positions are assigned
    /// from the list order, starting at 1.
    /// </summary>
    public sealed class JsonLdBreadcrumbList : JsonLdNode
    {
        /// <summary>Creates a breadcrumb trail.</summary>
        /// <param name="items">The trail, from the root to the current page. Not null or empty.</param>
        /// <exception cref="ArgumentException">No item is supplied.</exception>
        public JsonLdBreadcrumbList(IEnumerable<JsonLdBreadcrumbItem> items)
            : base("BreadcrumbList")
        {
            if (items == null)
            {
                throw new ArgumentException("A breadcrumb list needs items.", nameof(items));
            }
            List<JsonLdBreadcrumbItem> list = new List<JsonLdBreadcrumbItem>(items);
            if (list.Count == 0)
            {
                throw new ArgumentException("A breadcrumb list needs at least one item.", nameof(items));
            }
            Items = list;
        }

        /// <summary>The trail, from the root to the current page.</summary>
        public IReadOnlyList<JsonLdBreadcrumbItem> Items { get; }

        /// <summary>Validates that every crumb but the last links to an absolute URL.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                bool isLast = i == Items.Count - 1;
                if (string.IsNullOrWhiteSpace(Items[i].Item))
                {
                    if (!isLast)
                    {
                        report.Add(new SeoFinding("jsonld.breadcrumb.item.missing", SeoSeverity.Error, "Every breadcrumb but the last needs a URL.", Items[i].Name));
                    }
                    continue;
                }
                JsonLdRules.CheckUrl(report, "jsonld.breadcrumb.item.invalid", Items[i].Item, "itemListElement[" + i + "].item", SeoSeverity.Warning);
            }
        }

        /// <summary>Writes the trail, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            JsonArray array = new JsonArray();
            for (int i = 0; i < Items.Count; i++)
            {
                JsonObject item = new JsonObject();
                Items[i].WriteTo(item, i + 1);
                array.Add(item);
            }
            properties["itemListElement"] = array;
        }
    }
}
