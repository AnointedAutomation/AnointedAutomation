// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware
{
    /// <summary>Tracks recent requests by path without managing process memory.</summary>
    public class EndpointAccessMiddleware
    {
        private static readonly ConcurrentDictionary<string, DateTime> _lastAccessed = new ConcurrentDictionary<string, DateTime>();
        private readonly RequestDelegate _next;

        /// <summary>Creates a tracker for the next request handler.</summary>
        public EndpointAccessMiddleware(RequestDelegate next)
        {
            ArgumentNullException.ThrowIfNull(next);
            _next = next;
        }

        /// <summary>
        /// Checks if a specific endpoint has been accessed within the last 5 minutes.
        /// </summary>
        /// <param name="path">The endpoint path to check.</param>
        /// <returns>True if the endpoint has been accessed recently, false otherwise.</returns>
        public static bool HasBeenHitRecently(string path)
        {
            ArgumentNullException.ThrowIfNull(path);
            if (_lastAccessed.TryGetValue(path, out DateTime lastAccessed))
            {
                return (DateTime.UtcNow - lastAccessed) < TimeSpan.FromMinutes(5);
            }
            return false; // Endpoint hasn't been hit recently
        }

        /// <summary>
        /// Invokes the middleware to track endpoint access.
        /// </summary>
        /// <param name="context">The HTTP context.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task Invoke(HttpContext context)
        {
            string path = context.Request.Path.ToString();

            // Update the last accessed time
            _lastAccessed[path] = DateTime.UtcNow;

            await _next(context);
        }
    }
}
