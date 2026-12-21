// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.APIMiddleware.Utility
{
    /// <summary>Correlate network events within one process without retaining the source address in logs.</summary>
    internal static class AddressLog
    {
        private static readonly byte[] Key = RandomNumberGenerator.GetBytes(32);

        /// <summary>Returns an opaque process-local token. Never use it for access decisions.</summary>
        internal static string ForLog(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "(no client address)";
            }
            byte[] digest = HMACSHA256.HashData(Key, Encoding.UTF8.GetBytes(value));
            return "client-" + System.Convert.ToHexString(digest, 0, 12);
        }
    }
}
