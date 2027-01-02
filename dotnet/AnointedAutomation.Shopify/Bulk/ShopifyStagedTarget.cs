// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// The one stagedUploadsCreate builder: the request, the target reader and the multipart form an upload needs.

using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using AnointedAutomation.Shopify.GraphQL;

namespace AnointedAutomation.Shopify.Bulk
{
    /// <summary>One staged upload target: POST the parameters as form fields, then the file, to <see cref="Url"/>.</summary>
    public sealed record ShopifyStagedTarget(string Url, string? ResourceUrl, IReadOnlyList<KeyValuePair<string, string>> Parameters)
    {
        /// <summary>The "key" form parameter: what bulkOperationRunMutation takes as stagedUploadPath. Throws when missing.</summary>
        public string Key
        {
            get
            {
                string? key = Parameters.FirstOrDefault(p =>
                    string.Equals(p.Key, "key", StringComparison.Ordinal) && !string.IsNullOrEmpty(p.Value)).Value;
                if (key != null)
                {
                    return key;
                }
                throw new InvalidOperationException("The staged upload target has no 'key' parameter.");
            }
        }
    }
}
