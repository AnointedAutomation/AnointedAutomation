// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.Logging;

namespace AnointedAutomation.SEO.WellKnown
{
    /// <summary>
    /// Fluent builder for <c>/.well-known/api-catalog</c>, the API catalog of RFC 9727, written as a Linkset document in
    /// the JSON form of RFC 9264. Every entry is an <c>anchor</c> (the API) with an <c>item</c> member that links to it,
    /// and the optional <c>service-desc</c>, <c>service-doc</c> and <c>status</c> members that RFC 9727 section 4 names.
    /// </summary>
    /// <remarks>
    /// Serving rules (RFC 9727 section 3): serve at <see cref="WellKnownPaths.ApiCatalog"/> over TLS with
    /// <see cref="WellKnownPaths.ApiCatalogContentType"/>, which carries the profile parameter the RFC asks for. The RFC
    /// also allows a redirect from another location to this one.
    /// </remarks>
    public sealed class ApiCatalogBuilder
    {
        private readonly List<ApiEntry> _entries = new List<ApiEntry>();

        /// <summary>
        /// Adds one API to the catalog (RFC 9727 section 4): the anchor and its optional description, documentation and
        /// status links.
        /// </summary>
        /// <param name="anchor">The API root, an absolute https URL.</param>
        /// <param name="serviceDesc">An https URL to the API description, for example an OpenAPI document, or null.</param>
        /// <param name="serviceDoc">An https URL to human documentation, or null.</param>
        /// <param name="status">An https URL to the service status page, or null.</param>
        /// <returns>This builder, so calls chain.</returns>
        /// <exception cref="ArgumentException">A link is empty or is not https.</exception>
        public ApiCatalogBuilder AddApi(string anchor, string? serviceDesc, string? serviceDoc, string? status)
        {
            _entries.Add(new ApiEntry(
                RequireHttps(anchor, nameof(anchor), "anchor"),
                RequireHttpsOrNull(serviceDesc, nameof(serviceDesc), "service-desc"),
                RequireHttpsOrNull(serviceDoc, nameof(serviceDoc), "service-doc"),
                RequireHttpsOrNull(status, nameof(status), "status")));
            return this;
        }

        /// <summary>
        /// Builds the catalog. RFC 9727 section 4 wants hyperlinks to the API endpoints, so a catalog without an API is
        /// refused rather than served empty.
        /// </summary>
        /// <returns>The catalog, ready for <see cref="ApiCatalog.ToJson"/>.</returns>
        /// <exception cref="InvalidOperationException">No API was added.</exception>
        public ApiCatalog Build()
        {
            if (_entries.Count == 0)
            {
                throw new InvalidOperationException(
                    "An api-catalog needs at least one API (RFC 9727 section 4).");
            }

            return new ApiCatalog(_entries);
        }

        /// <summary>Checks one required https link.</summary>
        /// <param name="value">The link.</param>
        /// <param name="parameterName">The parameter name, used in the error.</param>
        /// <param name="member">The member name, used in the error.</param>
        /// <returns>The link, unchanged.</returns>
        /// <exception cref="ArgumentException">The link is empty or is not https.</exception>
        private static string RequireHttps(string value, string parameterName, string member)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("An api-catalog " + member + " needs a URL.", parameterName);
            }

            if (!value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("An api-catalog " + member + " must be an https URL: " + value, parameterName);
            }

            return value;
        }

        /// <summary>Checks one optional https link.</summary>
        /// <param name="value">The link, or null.</param>
        /// <param name="parameterName">The parameter name, used in the error.</param>
        /// <param name="member">The member name, used in the error.</param>
        /// <returns>The link, unchanged, or null.</returns>
        /// <exception cref="ArgumentException">The link is empty or is not https.</exception>
        private static string? RequireHttpsOrNull(string? value, string parameterName, string member)
        {
            if (value == null)
            {
                return null;
            }

            return RequireHttps(value, parameterName, member);
        }
    }
}
