// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.OpenData.Socrata
{
    /// <summary>Socrata answered a non-success status other than 429, or returned a body that is not a JSON array.</summary>
    public sealed class SocrataException : Exception
    {
        /// <summary>The longest body excerpt carried in the message.</summary>
        public const int MaxBodyExcerpt = 500;

        /// <summary>Creates the exception.</summary>
        /// <param name="statusCode">The HTTP status code.</param>
        /// <param name="body">The response body; only the first 500 characters are kept.</param>
        /// <param name="innerException">The cause, or null.</param>
        public SocrataException(int statusCode, string body, Exception? innerException = null)
            : base($"Socrata request failed with HTTP {statusCode}: {Excerpt(body)}", innerException)
        {
            StatusCode = statusCode;
        }

        /// <summary>The HTTP status code.</summary>
        public int StatusCode { get; }

        /// <summary>Shortens a response body so it can be put in an exception message.</summary>
        /// <param name="body">The response body.</param>
        /// <returns>The body, cut to the maximum excerpt length.</returns>
        private static string Excerpt(string body)
        {
            ArgumentNullException.ThrowIfNull(body);
            return body.Length > MaxBodyExcerpt ? body.Substring(0, MaxBodyExcerpt) : body;
        }
    }
}
