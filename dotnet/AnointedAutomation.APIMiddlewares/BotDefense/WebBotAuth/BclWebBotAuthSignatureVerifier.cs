// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// What a signature verifier decided. <see cref="None"/> is the undetermined value (the enum convention for
    /// value 0) and is never returned.
    /// </summary>
    public enum WebBotAuthSignatureCheck
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The signature is valid for this key and base.</summary>
        Valid = 1,

        /// <summary>The signature is not valid.</summary>
        Invalid = 2,

        /// <summary>This verifier does not implement the algorithm.</summary>
        Unsupported = 3
    }

    /// <summary>
    /// Verifies one signature. The default implementation covers ECDSA P-256/P-384 and RSA; a host can register
    /// another implementation for Ed25519, which the .NET base class library does not provide.
    /// </summary>
    public interface IWebBotAuthSignatureVerifier
    {
        /// <summary>Verifies a signature over a signature base.</summary>
        /// <param name="algorithm">The algorithm, in JOSE (ES256) or RFC 9421 (ecdsa-p256-sha256) spelling.</param>
        /// <param name="key">The public key from the agent's directory.</param>
        /// <param name="signatureBase">The UTF-8 signature base bytes.</param>
        /// <param name="signature">The signature bytes.</param>
        /// <returns>Valid, Invalid or Unsupported.</returns>
        WebBotAuthSignatureCheck Verify(string algorithm, WebBotAuthKey key, byte[] signatureBase, byte[] signature);
    }

    /// <summary>
    /// The base class library verifier: ECDSA P-256/P-384 (JOSE ES256/ES384, RFC 9421 ecdsa-p256-sha256 and
    /// ecdsa-p384-sha384) and RSA PKCS#1 v1.5 and PSS (RS256, PS256, PS512, rsa-v1_5-sha256, rsa-pss-sha256 and
    /// rsa-pss-sha512). Ed25519/EdDSA is reported as unsupported: .NET has no Ed25519 implementation, so a host
    /// that needs it registers its own <see cref="IWebBotAuthSignatureVerifier"/> first.
    /// </summary>
    public sealed class BclWebBotAuthSignatureVerifier : IWebBotAuthSignatureVerifier
    {
        private static readonly Dictionary<string, (bool Ecdsa, string Curve, HashAlgorithmName Hash, RSASignaturePadding Padding)> AlgorithmMap =
            new Dictionary<string, (bool, string, HashAlgorithmName, RSASignaturePadding)>(StringComparer.Ordinal)
            {
                { "es256", (true, "P-256", HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1) },
                { "es384", (true, "P-384", HashAlgorithmName.SHA384, RSASignaturePadding.Pkcs1) },
                { "es512", (true, "P-521", HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1) },
                { "rs256", (false, string.Empty, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1) },
                { "rs384", (false, string.Empty, HashAlgorithmName.SHA384, RSASignaturePadding.Pkcs1) },
                { "rs512", (false, string.Empty, HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1) },
                { "ps256", (false, string.Empty, HashAlgorithmName.SHA256, RSASignaturePadding.Pss) },
                { "ps384", (false, string.Empty, HashAlgorithmName.SHA384, RSASignaturePadding.Pss) },
                { "ps512", (false, string.Empty, HashAlgorithmName.SHA512, RSASignaturePadding.Pss) },
                { "rsa-v1_5-sha256", (false, string.Empty, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1) },
                { "rsa-v1_5-sha384", (false, string.Empty, HashAlgorithmName.SHA384, RSASignaturePadding.Pkcs1) },
                { "rsa-v1_5-sha512", (false, string.Empty, HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1) },
                { "rsa-pss-sha256", (false, string.Empty, HashAlgorithmName.SHA256, RSASignaturePadding.Pss) },
                { "rsa-pss-sha384", (false, string.Empty, HashAlgorithmName.SHA384, RSASignaturePadding.Pss) },
                { "rsa-pss-sha512", (false, string.Empty, HashAlgorithmName.SHA512, RSASignaturePadding.Pss) }
            };

        /// <summary>Maps a JOSE or RFC 9421 algorithm name to one spelling, lower case without hyphens where they are noise.</summary>
        /// <param name="algorithm">The algorithm name.</param>
        /// <returns>The normalized name, or an empty string when the name is blank.</returns>
        public static string Normalize(string? algorithm)
        {
            if (string.IsNullOrWhiteSpace(algorithm))
            {
                return string.Empty;
            }
            string value = algorithm.Trim().ToLowerInvariant();
            switch (value)
            {
                case "ecdsa-p256-sha256":
                    return "es256";
                case "ecdsa-p384-sha384":
                    return "es384";
                case "ecdsa-p521-sha512":
                    return "es512";
                case "ed25519":
                case "eddsa":
                    return "eddsa";
                default:
                    return value;
            }
        }

        /// <inheritdoc />
        public WebBotAuthSignatureCheck Verify(string algorithm, WebBotAuthKey key, byte[] signatureBase, byte[] signature)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }
            if (signatureBase == null)
            {
                throw new ArgumentNullException(nameof(signatureBase));
            }
            if (signature == null)
            {
                throw new ArgumentNullException(nameof(signature));
            }
            string normalized = Normalize(algorithm);
            if (!AlgorithmMap.TryGetValue(normalized, out (bool Ecdsa, string Curve, HashAlgorithmName Hash, RSASignaturePadding Padding) spec))
            {
                return WebBotAuthSignatureCheck.Unsupported;
            }
            if (spec.Ecdsa)
            {
                return VerifyEcdsa(key, spec.Curve, spec.Hash, signatureBase, signature);
            }
            return VerifyRsa(key, spec.Hash, spec.Padding, signatureBase, signature);
        }

        private static ECCurve CurveFor(string curve)
        {
            if (string.Equals(curve, "P-384", StringComparison.Ordinal))
            {
                return ECCurve.NamedCurves.nistP384;
            }
            if (string.Equals(curve, "P-521", StringComparison.Ordinal))
            {
                return ECCurve.NamedCurves.nistP521;
            }
            return ECCurve.NamedCurves.nistP256;
        }

        private static string FailureMessage(string algorithm, WebBotAuthKey key)
        {
            string keyId = key.Kid == null ? "unknown" : key.Kid;
            return "Web Bot Auth " + algorithm + " verification failed for key '" + keyId + "'.";
        }

        private static WebBotAuthSignatureCheck VerifyEcdsa(WebBotAuthKey key, string curve, HashAlgorithmName hash, byte[] signatureBase, byte[] signature)
        {
            if (!string.Equals(key.Kty, "EC", StringComparison.OrdinalIgnoreCase) || key.X == null || key.Y == null)
            {
                return WebBotAuthSignatureCheck.Invalid;
            }
            if (key.Crv != null && !string.Equals(key.Crv, curve, StringComparison.OrdinalIgnoreCase))
            {
                return WebBotAuthSignatureCheck.Invalid;
            }
            try
            {
                using ECDsa ecdsa = ECDsa.Create(new ECParameters
                {
                    Curve = CurveFor(curve),
                    Q = new ECPoint { X = Base64Url.Decode(key.X), Y = Base64Url.Decode(key.Y) }
                });
                return ecdsa.VerifyData(signatureBase, signature, hash, DSASignatureFormat.IeeeP1363FixedFieldConcatenation)
                    ? WebBotAuthSignatureCheck.Valid
                    : WebBotAuthSignatureCheck.Invalid;
            }
            catch (CryptographicException ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning(FailureMessage("ECDSA", key), ex));
                return WebBotAuthSignatureCheck.Invalid;
            }
            catch (FormatException ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning(FailureMessage("ECDSA", key), ex));
                return WebBotAuthSignatureCheck.Invalid;
            }
            catch (ArgumentException ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning(FailureMessage("ECDSA", key), ex));
                return WebBotAuthSignatureCheck.Invalid;
            }
        }

        private static WebBotAuthSignatureCheck VerifyRsa(WebBotAuthKey key, HashAlgorithmName hash, RSASignaturePadding padding, byte[] signatureBase, byte[] signature)
        {
            if (!string.Equals(key.Kty, "RSA", StringComparison.OrdinalIgnoreCase) || key.N == null || key.E == null)
            {
                return WebBotAuthSignatureCheck.Invalid;
            }
            try
            {
                using RSA rsa = RSA.Create(new RSAParameters { Modulus = Base64Url.Decode(key.N), Exponent = Base64Url.Decode(key.E) });
                return rsa.VerifyData(signatureBase, signature, hash, padding)
                    ? WebBotAuthSignatureCheck.Valid
                    : WebBotAuthSignatureCheck.Invalid;
            }
            catch (CryptographicException ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning(FailureMessage("RSA", key), ex));
                return WebBotAuthSignatureCheck.Invalid;
            }
            catch (FormatException ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning(FailureMessage("RSA", key), ex));
                return WebBotAuthSignatureCheck.Invalid;
            }
            catch (ArgumentException ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning(FailureMessage("RSA", key), ex));
                return WebBotAuthSignatureCheck.Invalid;
            }
        }
    }

    /// <summary>Base64url without padding, the encoding JWK members and HTTP Message Signature bytes use.</summary>
    public static class Base64Url
    {
        /// <summary>Decodes base64url (padding optional).</summary>
        /// <param name="value">The encoded text.</param>
        /// <returns>The bytes.</returns>
        /// <exception cref="FormatException">The text is not valid base64url.</exception>
        public static byte[] Decode(string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            string padded = value.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2:
                    padded += "==";
                    break;
                case 3:
                    padded += "=";
                    break;
            }
            return Convert.FromBase64String(padded);
        }

        /// <summary>Encodes bytes as base64url without padding.</summary>
        /// <param name="value">The bytes.</param>
        /// <returns>The encoded text.</returns>
        public static string Encode(byte[] value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            return Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
