// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Text;

namespace AnointedAutomation.ETL
{
    /// <summary>Helpers for named checksum algorithms used by manifests, state and receipts.</summary>
    internal static class ChecksumAlgorithmName
    {
        /// <summary>Maps the public checksum algorithm to a canonical lower-case name.</summary>
        /// <param name="algorithm">The public algorithm.</param>
        /// <returns>The canonical name.</returns>
        public static string FromEnum(ChecksumAlgorithm algorithm)
        {
            return algorithm == ChecksumAlgorithm.Sha256 ? "sha256" : "sha512";
        }

        /// <summary>Creates a hash algorithm for a canonical or public name.</summary>
        /// <param name="name">The algorithm name.</param>
        /// <returns>The hash algorithm; the caller owns and disposes it.</returns>
        /// <exception cref="ArgumentException">Thrown when the algorithm is unsupported.</exception>
        public static HashAlgorithm Create(string name)
        {
            if (string.Equals(name, "sha256", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "sha-256", StringComparison.OrdinalIgnoreCase))
            {
                return SHA256.Create();
            }

            if (string.Equals(name, "sha512", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "sha-512", StringComparison.OrdinalIgnoreCase))
            {
                return SHA512.Create();
            }

            throw new ArgumentException("The checksum algorithm is not supported: " + name, nameof(name));
        }

        /// <summary>Computes a lowercase hexadecimal checksum of a stream.</summary>
        /// <param name="stream">The stream to read; it is not reset or disposed.</param>
        /// <param name="algorithm">The algorithm name.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The lowercase hexadecimal checksum.</returns>
        public static string Compute(Stream stream, string algorithm, CancellationToken cancellationToken)
        {
            using (HashAlgorithm hash = Create(algorithm))
            {
                byte[] buffer = new byte[81920];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    hash.TransformBlock(buffer, 0, read, null, 0);
                }

                hash.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                return Convert.ToHexString(hash.Hash ?? Array.Empty<byte>()).ToLowerInvariant();
            }
        }

        /// <summary>Computes a lowercase hexadecimal checksum of bytes.</summary>
        /// <param name="bytes">The bytes to hash.</param>
        /// <param name="algorithm">The algorithm name.</param>
        /// <returns>The lowercase hexadecimal checksum.</returns>
        public static string Compute(byte[] bytes, string algorithm)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            using (HashAlgorithm hash = Create(algorithm))
            {
                byte[] hashBytes = hash.ComputeHash(bytes);
                return Convert.ToHexString(hashBytes).ToLowerInvariant();
            }
        }

        /// <summary>Computes a lowercase hexadecimal checksum of a file path.</summary>
        /// <param name="path">The file path.</param>
        /// <param name="algorithm">The algorithm name.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The lowercase hexadecimal checksum.</returns>
        public static string ComputeFile(string path, string algorithm, CancellationToken cancellationToken)
        {
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.SequentialScan))
            {
                return Compute(stream, algorithm, cancellationToken);
            }
        }

        /// <summary>Encodes bytes as base64 for a JSON-safe representation when needed.</summary>
        /// <param name="bytes">The bytes.</param>
        /// <returns>The base64 text.</returns>
        public static string ToBase64(byte[] bytes)
        {
            return Convert.ToBase64String(bytes ?? Array.Empty<byte>());
        }

        /// <summary>Decodes base64 text, rejecting invalid input.</summary>
        /// <param name="value">The base64 text.</param>
        /// <returns>The bytes.</returns>
        public static byte[] FromBase64(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("The base64 value must not be empty.", nameof(value));
            }

            return Convert.FromBase64String(value);
        }

        /// <summary>Encodes text as UTF-8.</summary>
        /// <param name="value">The text.</param>
        /// <returns>The UTF-8 bytes.</returns>
        public static byte[] Utf8(string value)
        {
            return Encoding.UTF8.GetBytes(value ?? string.Empty);
        }
    }
}