// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>A schema.org <c>Person</c>, used for article authors.</summary>
    public sealed class JsonLdPerson
    {
        /// <summary>Creates a person.</summary>
        /// <param name="name">The person's name. Not null or empty.</param>
        /// <exception cref="ArgumentException"><paramref name="name"/> is null or empty.</exception>
        public JsonLdPerson(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A person needs a name.", nameof(name));
            }
            Name = name;
        }

        /// <summary>The person's name.</summary>
        public string Name { get; }

        /// <summary>A profile URL for the person.</summary>
        public string? Url { get; init; }

        /// <summary>Validates the profile URL.</summary>
        /// <returns>A report with one finding per problem.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();
            JsonLdRules.CheckUrl(report, "jsonld.person.url.invalid", Url, "url", SeoSeverity.Warning);
            return report;
        }

        /// <summary>Writes the person, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "Person";
            target["name"] = Name;
            JsonLdRules.Put(target, "url", Url);
        }
    }
}
