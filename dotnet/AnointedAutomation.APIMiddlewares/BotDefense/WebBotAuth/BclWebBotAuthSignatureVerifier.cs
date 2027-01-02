// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using AnointedAutomation.Logging;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{

    /// <summary>
    /// The base class library verifier: ECDSA P-256/P-384 (JOSE ES256/ES384, RFC 9421 ecdsa-p256-sha256 and
    /// ecdsa-p384-sha384) and RSA PKCS#1 v1.5 and PSS (RS256, PS256, PS512, rsa-v1_5-sha256, rsa-pss-sha256 and
    /// rsa-pss-sha512). Ed25519/EdDSA is reported as unsupported: .NET has no Ed25519 implementation, so a host
    /// that needs it registers its own <see cref="IWebBotAuthSignatureVerifier"/> first.
    /// </summary>
    public sealed class BclWebBotAuthSignatureVerifier : IWebBotAuthSignatureVerifier
    {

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
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(signatureBase);
            ArgumentNullException.ThrowIfNull(signature);
            string normalized = Normalize(algorithm);
            switch (normalized)
            {
                case "es256":
                    return VerifyEcdsa(key, "P-256", HashAlgorithmName.SHA256, signatureBase, signature);
                case "es384":
                    return VerifyEcdsa(key, "P-384", HashAlgorithmName.SHA384, signatureBase, signature);
                case "es512":
                    return VerifyEcdsa(key, "P-521", HashAlgorithmName.SHA512, signatureBase, signature);
                default:
                    return VerifyRsaAlgorithm(normalized, key, signatureBase, signature);
            }
        }

        private static ECCurve CurveFor(string curve)
        {
            if (string.Equals(curve, "P-384", StringComparison.Ordinal))
            {
                return ECCurve.NamedCurves.nistP384;
            }
            return string.Equals(curve, "P-521", StringComparison.Ordinal) ? ECCurve.NamedCurves.nistP521 : ECCurve.NamedCurves.nistP256;
        }

        private static string FailureMessage(string algorithm, WebBotAuthKey key)
        {
            string keyId = key.Kid == null ? "unknown" : key.Kid;
            return "Web Bot Auth " + algorithm + " verification failed for key '" + keyId + "'.";
        }

        private static HashAlgorithmName HashFor(string normalized)
        {
            switch (normalized.Substring(2))
            {
                case "384":
                    return HashAlgorithmName.SHA384;
                case "512":
                    return HashAlgorithmName.SHA512;
                default:
                    return HashAlgorithmName.SHA256;
            }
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

        private static WebBotAuthSignatureCheck VerifyNamedRsa(string normalized, WebBotAuthKey key, byte[] signatureBase, byte[] signature)
        {
            switch (normalized)
            {
                case "rsa-v1_5-sha256":
                    return VerifyRsa(key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1, signatureBase, signature);
                case "rsa-v1_5-sha384":
                    return VerifyRsa(key, HashAlgorithmName.SHA384, RSASignaturePadding.Pkcs1, signatureBase, signature);
                case "rsa-v1_5-sha512":
                    return VerifyRsa(key, HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1, signatureBase, signature);
                case "rsa-pss-sha256":
                    return VerifyRsa(key, HashAlgorithmName.SHA256, RSASignaturePadding.Pss, signatureBase, signature);
                case "rsa-pss-sha384":
                    return VerifyRsa(key, HashAlgorithmName.SHA384, RSASignaturePadding.Pss, signatureBase, signature);
                case "rsa-pss-sha512":
                    return VerifyRsa(key, HashAlgorithmName.SHA512, RSASignaturePadding.Pss, signatureBase, signature);
                default:
                    return WebBotAuthSignatureCheck.Unsupported;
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

        private static WebBotAuthSignatureCheck VerifyRsaAlgorithm(string normalized, WebBotAuthKey key, byte[] signatureBase, byte[] signature)
        {
            switch (normalized)
            {
                case "rs256":
                case "rs384":
                case "rs512":
                    return VerifyRsa(key, HashFor(normalized), RSASignaturePadding.Pkcs1, signatureBase, signature);
                case "ps256":
                case "ps384":
                case "ps512":
                    return VerifyRsa(key, HashFor(normalized), RSASignaturePadding.Pss, signatureBase, signature);
                default:
                    return VerifyNamedRsa(normalized, key, signatureBase, signature);
            }
        }

    }
}
