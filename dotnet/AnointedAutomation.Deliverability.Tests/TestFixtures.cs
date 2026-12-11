// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// The records the check tests share. The RSA keys are real SubjectPublicKeyInfo DER values for 2048, 1024 and
    /// 768 bit keys, so the key length parser is tested against real ASN.1 rather than a made-up string.
    /// </summary>
    internal static class TestFixtures
    {
        /// <summary>A real 2048-bit RSA public key in base64.</summary>
        internal const string Key2048 = "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAumq6sKr5LrhoDehuewpB8k0YZDZvGQPYXEIuv/3U1Kyi/c26R1Ut9WEbIr733mhDFHWjY7m+qbHzzcWS4ncQ6CjPHNC/geKWpo16kLd6VbwqL5J36N6CbF8IsLSK1gt70MbJGSSr+oDsQATwqiCE4WQMVo0f+56X+HQyIhyJ/QBkwUgxFtyTIM+5/0bMnAKFAU2c3+PHNPiqPwO9YEYErFXhc59gvuKzdQp7BoLxHleYG2pBd3yyLtmPFIRQwchMSSzpLBaKC+jkzJKMyk6PP3lGxaYBl4cs+nV1gDJZv73K3S2giqr70fcWu96icXirQLrUA7H4/H8sLJcf+mQ4bQIDAQAB";

        /// <summary>A real 1024-bit RSA public key in base64.</summary>
        internal const string Key1024 = "MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQCpCuJTcbV3PBKmcESL2LN4+ntbT7LGYDrFxqx3ir3aaT7EziqCWA7FNqXBJToX9QWrZfzJ1RZSxdYX82X4toa5d97ULxkDj/hqzBzT2FkiBfPNmtp6HVNUvY1Hzh7X/hwlWxX8ZGrGdt2Ih2VN0Np2QKdoBeL+pr1bP/X69u7IxQIDAQAB";

        /// <summary>A real 768-bit RSA public key in base64, below the 1024-bit floor.</summary>
        internal const string Key768 = "MHwwDQYJKoZIhvcNAQEBBQADawAwaAJhAMt0OYwX2I1w28cGF53BJkSPj58/zD9dG/7HHwDe+S99k3J2nw8OJPKR5NGcoOuvcB3gZE6riLhw1A5cfUTqnz/Tv9ZDFsv7tP6y1a7Rr5TPXfOUeEQIO1s21oP/LO/4kwIDAQAB";

        /// <summary>Builds a TXT answer holding one or more records.</summary>
        /// <param name="records">The records.</param>
        /// <returns>The answer.</returns>
        internal static DnsResult Txt(params string[] records)
        {
            return new DnsResult(DnsStatus.Ok, new List<string>(records));
        }

        /// <summary>Builds an ASN.1 answer holding one value.</summary>
        /// <param name="value">The record.</param>
        /// <returns>The answer.</returns>
        internal static DnsResult Ok(string value)
        {
            return new DnsResult(DnsStatus.Ok, new List<string> { value });
        }

        /// <summary>A DKIM key record for one selector's public key.</summary>
        /// <param name="key">The base64 public key.</param>
        /// <returns>The record.</returns>
        internal static string DkimRecord(string key)
        {
            return "v=DKIM1; k=rsa; p=" + key;
        }
    }
}
