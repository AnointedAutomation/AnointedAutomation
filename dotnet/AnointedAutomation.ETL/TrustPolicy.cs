// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography.X509Certificates;

namespace AnointedAutomation.ETL
{

    /// <summary>
    /// Trust policy for TLS certificate validation. This is the single source of truth for TLS:
    /// <see cref="RequireSsl"/> controls whether TLS is required.
    /// </summary>
    public sealed class TrustPolicy
    {
        private readonly X509ChainPolicy? _chainPolicy;
        private readonly TimeProvider _timeProvider;

        /// <summary>Creates a trust policy.</summary>
        /// <param name="requireSsl">When true, TLS is required.</param>
        /// <param name="allowInvalidCertificate">When true, certificate validation is skipped. Requires TLS.</param>
        /// <param name="allowedSubjectNames">Optional allowed subject name(s). The list is copied.</param>
        /// <exception cref="ArgumentNullException">Thrown when the subject name list is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a subject name is empty or invalid.</exception>
        public TrustPolicy(bool requireSsl = true, bool allowInvalidCertificate = false, params string[] allowedSubjectNames)
            : this(requireSsl, allowInvalidCertificate, TimeProvider.System, null, allowedSubjectNames)
        {
        }

        /// <summary>Creates a trust policy with an explicit clock for certificate expiry checks.</summary>
        /// <param name="requireSsl">When true, TLS is required.</param>
        /// <param name="allowInvalidCertificate">When true, certificate validation is skipped. Requires TLS.</param>
        /// <param name="timeProvider">The clock used for certificate validity checks.</param>
        /// <param name="chainPolicy">Optional chain policy; null uses the system trust store with online revocation checks.</param>
        /// <param name="allowedSubjectNames">Optional allowed subject name(s). The list is copied.</param>
        /// <exception cref="ArgumentNullException">Thrown when the clock or the subject name list is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a subject name is empty or invalid.</exception>
        public TrustPolicy(bool requireSsl, bool allowInvalidCertificate, TimeProvider timeProvider, X509ChainPolicy? chainPolicy, params string[] allowedSubjectNames)
        {
            if (timeProvider == null)
            {
                throw new ArgumentNullException(nameof(timeProvider));
            }

            if (allowedSubjectNames == null)
            {
                throw new ArgumentNullException(nameof(allowedSubjectNames));
            }

            if (!requireSsl && allowInvalidCertificate)
            {
                throw new ArgumentException("Allowing an invalid certificate requires TLS to be required.", nameof(allowInvalidCertificate));
            }

            List<string> copy = new List<string>(allowedSubjectNames.Length);
            for (int i = 0; i < allowedSubjectNames.Length; i++)
            {
                string name = allowedSubjectNames[i];
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new ArgumentException("An allowed subject name must not be empty.", nameof(allowedSubjectNames));
                }

                copy.Add(name);
            }

            RequireSsl = requireSsl;
            AllowInvalidCertificate = allowInvalidCertificate;
            AllowedSubjectNames = new ReadOnlyCollection<string>(copy);
            _chainPolicy = chainPolicy;
            _timeProvider = timeProvider;
        }

        /// <summary>Gets the immutable allowed subject names for certificate validation.</summary>
        public IReadOnlyList<string> AllowedSubjectNames { get; }

        /// <summary>Gets whether invalid certificates are allowed.</summary>
        public bool AllowInvalidCertificate { get; }

        /// <summary>Gets whether TLS is required.</summary>
        public bool RequireSsl { get; }

        /// <summary>Validates a certificate against this trust policy, building the certificate chain.</summary>
        /// <param name="certificate">The server certificate to check.</param>
        /// <param name="host">The endpoint host name to match when no allowed subject names are set.</param>
        /// <exception cref="ArgumentNullException">Thrown when the certificate is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the host is empty.</exception>
        /// <exception cref="TlsCertificateValidationException">Thrown when the certificate is expired, not yet valid, does not match the host or allowed subject names, or does not chain to a trusted root.</exception>
        public void ValidateCertificate(X509Certificate2 certificate, string host)
        {
            if (certificate == null)
            {
                throw new ArgumentNullException(nameof(certificate));
            }

            if (string.IsNullOrWhiteSpace(host))
            {
                throw new ArgumentException("The host must not be empty.", nameof(host));
            }

            if (AllowInvalidCertificate)
            {
                return;
            }

            RequireValidityTime(certificate, host);
            RequireMatchingName(certificate, host);
            RequireTrustedChain(certificate, host);
        }

        private void RequireValidityTime(X509Certificate2 certificate, string host)
        {
            DateTime nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            if (certificate.NotBefore.ToUniversalTime() > nowUtc || certificate.NotAfter.ToUniversalTime() < nowUtc)
            {
                throw new TlsCertificateValidationException("The certificate for host '" + host + "' is expired or not yet valid.");
            }
        }

        private void RequireMatchingName(X509Certificate2 certificate, string host)
        {
            if (AllowedSubjectNames.Count > 0)
            {
                bool matched = false;
                for (int i = 0; i < AllowedSubjectNames.Count; i++)
                {
                    if (MatchesName(certificate, AllowedSubjectNames[i]))
                    {
                        matched = true;
                        break;
                    }
                }

                if (!matched)
                {
                    throw new TlsCertificateValidationException("The certificate for host '" + host + "' does not match an allowed subject name.");
                }

                return;
            }

            if (!MatchesName(certificate, host))
            {
                throw new TlsCertificateValidationException("The certificate subject does not match host '" + host + "'.");
            }
        }

        private void RequireTrustedChain(X509Certificate2 certificate, string host)
        {
            using (X509Chain chain = new X509Chain())
            {
                if (_chainPolicy != null)
                {
                    chain.ChainPolicy = _chainPolicy.Clone();
                }
                else
                {
                    chain.ChainPolicy.RevocationMode = X509RevocationMode.Online;
                }

                chain.ChainPolicy.VerificationTime = _timeProvider.GetUtcNow().UtcDateTime;

                if (chain.Build(certificate))
                {
                    return;
                }

                string status = "unknown";
                if (chain.ChainStatus.Length > 0)
                {
                    status = chain.ChainStatus[0].Status.ToString();
                }

                throw new TlsCertificateValidationException("The certificate for host '" + host + "' does not chain to a trusted root (" + status + ").");
            }
        }

        private static bool MatchesName(X509Certificate2 certificate, string name)
        {
            X509SubjectAlternativeNameExtension? san = null;
            foreach (X509Extension extension in certificate.Extensions)
            {
                X509SubjectAlternativeNameExtension? found = extension as X509SubjectAlternativeNameExtension;
                if (found != null)
                {
                    san = found;
                    break;
                }
            }

            if (san != null && san.EnumerateDnsNames().Any(dnsName => string.Equals(dnsName, name, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            string simpleName = certificate.GetNameInfo(X509NameType.SimpleName, false);
            return string.Equals(simpleName, name, StringComparison.OrdinalIgnoreCase);
        }
    }
}
