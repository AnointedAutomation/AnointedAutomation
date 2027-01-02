// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails on plaintext http endpoints, passes when TLS is enforced, and does not apply when the checkout makes no
    /// network call.
    /// </summary>
    internal sealed class SharedEncryptionInTransitCollector : SharedCollector
    {
        /// <summary>
        /// The maximum number of insecure endpoints one control reports.
        /// </summary>
        private const int MaxFindings = 10;

        /// <summary>
        /// The URL fragments that are not a service call, so a plaintext schema or documentation link is not reported.
        /// </summary>
        private static readonly string[] InsecureExemptions =
        {
            "localhost", "127.0.0.1", "[::1]", "0.0.0.0", "schemas.", "xmlns", "w3.org", "example.com", "example.org",
            "json-schema.org", "opensource.org", "apache.org", "gnu.org", "creativecommons.org", "schema.org",
            "purl.org", "maven.apache.org", "dotnet.microsoft.com"
        };

        /// <summary>
        /// The markers that show the checkout makes network calls.
        /// </summary>
        private static readonly string[] NetworkTokens =
        {
            "httpclient", "fetch(", "axios", "requests.", "webclient", "urllib", "grpc", "okhttp", "resttemplate",
            "socket", "http://", "https://"
        };

        /// <summary>
        /// The markers that prove TLS is enforced or used.
        /// </summary>
        private static readonly string[] TlsTokens =
        {
            "https://", "useredirection", "usehttpsredirection", "requirehttps", "sslmode", "ssl=true", "tls",
            "certificate", "httpsredirection", "hsts"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedEncryptionInTransitCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports plaintext endpoints in product source only, passes on TLS evidence and is not applicable without
        /// network calls: a test that calls a local stub over http is not a product endpoint.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            CheckPlaintextEndpoints(result);

            if (result.Findings.Count > 0)
            {
                return;
            }

            foreach (string token in TlsTokens)
            {
                ScannedFile? file = FirstNonTestCodeOrConfigWith(new[] { token }, out _);
                if (file != null)
                {
                    Pass(result, "TLS is enforced or used ('" + token + "').", file.Path, file.LineOf(token));
                    return;
                }
            }

            foreach (string token in NetworkTokens)
            {
                ScannedFile? file = FirstNonTestCodeOrConfigWith(new[] { token }, out _);
                if (file != null)
                {
                    Fail(result, InFile(
                        file.Path,
                        file.LineOf(token),
                        FindingSeverity.High,
                        "The checkout makes network calls but no TLS enforcement or HTTPS use was found."));
                    return;
                }
            }

            NotApplicable(result, "The checkout makes no network call, so encryption in transit does not apply to its code.");
        }

        private void CheckPlaintextEndpoints(ControlResult result)
        {
            int reported = 0;
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && reported < MaxFindings; i++)
                {
                    int index = PlaintextEndpointIndex(lines[i]);
                    if (index < 0 || IsExempt(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.High,
                        "A plaintext http endpoint is configured; data in transit can be read or changed on the path."));
                    reported++;
                }
            }
        }

        /// <summary>
        /// Tells whether a line with a plaintext URL is a schema, a documentation link or a local address.
        /// </summary>
        /// <param name="line">The line to check.</param>
        /// <returns>True when the line is exempt.</returns>
        private static bool IsExempt(string line)
        {
            return InsecureExemptions.Any(marker => line.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>Finds a plaintext URI while skipping scheme-only prefix comparisons.</summary>
        /// <param name="line">A single source or configuration line to inspect.</param>
        /// <returns>The first candidate endpoint index, or -1 when the line contains none.</returns>
        private static int PlaintextEndpointIndex(string line)
        {
            const string scheme = "http://";
            int start = 0;
            int index;
            while ((index = line.IndexOf(scheme, start, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                start = index + scheme.Length;
                if (index == 0 || start >= line.Length || line[index - 1] != line[start])
                {
                    return index;
                }
                char quote = line[start];
                if ((quote != '"' && quote != '\'') ||
                    !line.Substring(0, index - 1).TrimEnd().EndsWith(".StartsWith(", StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }
            return -1;
        }
    }
}
