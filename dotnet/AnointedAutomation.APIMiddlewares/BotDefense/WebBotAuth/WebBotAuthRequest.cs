// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{

    /// <summary>
    /// A transport-neutral request to verify: method, absolute target URI and headers. Keeping it out of
    /// <see cref="HttpRequest"/> lets the verifier run in tests and outside ASP.NET Core. Header lookup is
    /// case-insensitive.
    /// </summary>
    public sealed class WebBotAuthRequest
    {
        private readonly Dictionary<string, string> _headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Creates a request to verify.</summary>
        /// <param name="method">The HTTP method, for example GET.</param>
        /// <param name="targetUri">The absolute target URI as the server received it.</param>
        /// <param name="headers">The request headers; names are matched case-insensitively.</param>
        /// <exception cref="ArgumentException">The method or target URI is null or blank.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="headers"/> is null.</exception>
        public WebBotAuthRequest(string method, string targetUri, IReadOnlyDictionary<string, string> headers)
        {
            if (string.IsNullOrWhiteSpace(method))
            {
                throw new ArgumentException("A request needs a method.", nameof(method));
            }
            if (string.IsNullOrWhiteSpace(targetUri))
            {
                throw new ArgumentException("A request needs a target URI.", nameof(targetUri));
            }
            if (headers == null)
            {
                throw new ArgumentNullException(nameof(headers));
            }
            Method = method;
            TargetUri = targetUri;
            foreach (KeyValuePair<string, string> header in headers)
            {
                _headers[header.Key] = header.Value;
            }
        }

        /// <summary>The headers, matched case-insensitively.</summary>
        public IReadOnlyDictionary<string, string> Headers
        {
            get { return _headers; }
        }

        /// <summary>The HTTP method.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Method { get; }

        /// <summary>The absolute target URI.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string TargetUri { get; }

        /// <summary>Builds the verifier input from an ASP.NET Core request.</summary>
        /// <param name="request">The request.</param>
        /// <returns>The transport-neutral request.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
        public static WebBotAuthRequest FromHttpRequest(HttpRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues> header in request.Headers)
            {
                headers[header.Key] = header.Value.ToString();
            }
            string targetUri = request.Scheme + "://" + request.Host.Value + request.PathBase.Value + request.Path.Value + request.QueryString.Value;
            return new WebBotAuthRequest(request.Method, targetUri, headers);
        }

        /// <summary>Reads one header, or null when it is absent.</summary>
        /// <param name="name">The header name (case-insensitive).</param>
        /// <returns>The header value, or null.</returns>
        public string? Header(string name)
        {
            string? value;
            return _headers.TryGetValue(name, out value) ? value : null;
        }
    }
}
