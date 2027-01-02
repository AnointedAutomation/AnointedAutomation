// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// The versioned contract: its version, page bounds and the JSON form of results and pages.
    /// </summary>
    public static class AuditContract
    {
        /// <summary>The largest finding page.</summary>
        public const int MaxPageSize = 500;

        /// <summary>The contract version. A breaking change bumps the major number.</summary>
        public const string Version = "1.0";

        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Include,
            Converters = new List<JsonConverter> { new StringEnumConverter { AllowIntegerValues = false } }
        };

        /// <summary>
        /// Reads a result from JSON and validates it.
        /// </summary>
        /// <param name="json">The JSON.</param>
        /// <returns>The result. Its <see cref="AuditResult.Findings"/> is empty, because findings travel as pages.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The JSON holds no result, or the result is not consistent.</exception>
        public static AuditResult DeserializeResult(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            AuditResult? result = JsonConvert.DeserializeObject<AuditResult>(json, Settings);
            if (result == null)
            {
                throw new InvalidOperationException("Not an audit result.");
            }

            result.Validate();
            return result;
        }

        /// <summary>
        /// Validates a result and writes it as JSON.
        /// </summary>
        /// <param name="result">The result.</param>
        /// <returns>The JSON.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The result is not consistent.</exception>
        public static string Serialize(AuditResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            result.Validate();
            return JsonConvert.SerializeObject(result, Settings);
        }

        /// <summary>
        /// Validates every finding on a page and writes it as JSON.
        /// </summary>
        /// <param name="page">The page.</param>
        /// <returns>The JSON.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="page"/> is null.</exception>
        /// <exception cref="InvalidOperationException">A finding is not consistent.</exception>
        public static string Serialize(AuditFindingPage page)
        {
            if (page == null)
            {
                throw new ArgumentNullException(nameof(page));
            }

            foreach (AuditFinding finding in page.Items)
            {
                finding.Validate();
            }
            return JsonConvert.SerializeObject(page, Settings);
        }

        /// <summary>
        /// Tells whether a path is empty or relative to the checkout without climbing out of it.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <returns>True for an empty or project relative path.</returns>
        internal static bool IsProjectRelative(string? path)
        {
            if (path == null)
            {
                return false;
            }

            if (path.Length == 0)
            {
                return true;
            }

            if (Path.IsPathRooted(path) || path.StartsWith("/", StringComparison.Ordinal) || path.StartsWith("\\", StringComparison.Ordinal)
                || (path.Length > 1 && path[1] == ':'))
            {
                return false;
            }

            return Array.TrueForAll(path.Replace('\\', '/').Split('/'), segment => !string.Equals(segment, "..", StringComparison.Ordinal));
        }
    }
}
