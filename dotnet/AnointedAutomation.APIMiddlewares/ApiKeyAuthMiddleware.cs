// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using Microsoft.AspNetCore.Http;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware
{
    /// <summary>
    /// Gates requests under a path prefix with a configurable API-key header. The header
    /// name, expected key, and protected prefix are all passed in (the consuming app reads
    /// them from its own config/env), so this middleware is reusable across services. The
    /// key comparison is constant-time so a wrong key cannot be guessed by timing.
    /// </summary>
    public class ApiKeyAuthMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly string _headerName;
        private readonly byte[] _expectedKey;
        private readonly string _protectedPathPrefix;

        /// <summary>
        /// Initializes a new instance of the <see cref="ApiKeyAuthMiddleware"/> class.
        /// </summary>
        /// <param name="next">The next middleware in the pipeline.</param>
        /// <param name="headerName">The request header that carries the API key.</param>
        /// <param name="expectedKey">The API key a request must present.</param>
        /// <param name="protectedPathPrefix">The path prefix the key is required for.</param>
        public ApiKeyAuthMiddleware(RequestDelegate next, string headerName, string expectedKey, string protectedPathPrefix)
        {
            if (string.IsNullOrEmpty(expectedKey))
            {
                throw new ArgumentException("expectedKey must be set; an empty key would lock every protected path", nameof(expectedKey));
            }
            ArgumentNullException.ThrowIfNull(next);
            ArgumentException.ThrowIfNullOrEmpty(headerName);
            ArgumentNullException.ThrowIfNull(protectedPathPrefix);
            _next = next;
            _headerName = headerName;
            _expectedKey = Encoding.UTF8.GetBytes(expectedKey);
            _protectedPathPrefix = protectedPathPrefix;
        }

        /// <summary>Constant-time comparison of a presented key against the expected bytes.</summary>
        public static bool IsAuthorized(string? presentedKey, byte[] expectedKey)
        {
            ArgumentNullException.ThrowIfNull(expectedKey);
            if (string.IsNullOrEmpty(presentedKey))
            {
                return false;
            }
            byte[] presented = Encoding.UTF8.GetBytes(presentedKey);
            return CryptographicOperations.FixedTimeEquals(presented, expectedKey);
        }

        /// <summary>
        /// Rejects a request under the protected path that lacks the expected API key, and passes every other request on.
        /// </summary>
        /// <param name="context">The current HTTP context.</param>
        /// <returns>A task that completes when the request has been handled.</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path.StartsWithSegments(_protectedPathPrefix))
            {
                string presented = context.Request.Headers[_headerName].ToString();
                if (!IsAuthorized(presented, _expectedKey))
                {
                    context.Response.StatusCode = 401;
                    return;
                }
            }
            await _next(context);
        }
    }
}
