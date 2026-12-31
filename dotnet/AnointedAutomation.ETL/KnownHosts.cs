// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.ETL
{
    /// <summary>An OpenSSH known_hosts parser that supports plain, wildcard and hashed host entries.</summary>
    public sealed class KnownHostsFile
    {
        private static readonly Regex HashedHost = new Regex("^\\|1\\|([^|]+)\\|([^|]+)$", RegexOptions.CultureInvariant);
        private readonly Dictionary<string, List<byte[]>> _entries = new Dictionary<string, List<byte[]>>(StringComparer.Ordinal);

        private KnownHostsFile()
        {
        }

        /// <summary>Loads a known-hosts file. Missing or unreadable files fail; the caller decides whether that is fatal.</summary>
        /// <param name="path">The known-hosts path.</param>
        /// <returns>The parsed entries.</returns>
        /// <exception cref="FileExchangeException">Thrown when the file cannot be read or contains no valid entries.</exception>
        public static KnownHostsFile Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The known-hosts path must not be empty.", nameof(path));
            }

            if (!File.Exists(path))
            {
                throw new FileExchangeException(FileExchangeErrors.HostKeyMismatch, "The known-hosts file was not found: " + path);
            }

            KnownHostsFile result = new KnownHostsFile();
            string[] lines;
            try
            {
                lines = File.ReadAllLines(path);
            }
            catch (IOException ex)
            {
                throw new FileExchangeException(FileExchangeErrors.HostKeyMismatch, "The known-hosts file could not be read: " + path, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new FileExchangeException(FileExchangeErrors.HostKeyMismatch, "Access to the known-hosts file was denied: " + path, ex);
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("@", StringComparison.Ordinal))
                {
                    continue;
                }

                string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 3)
                {
                    continue;
                }

                byte[] keyBlob;
                try
                {
                    keyBlob = Convert.FromBase64String(parts[2]);
                }
                catch (FormatException)
                {
                    continue;
                }

                string[] hosts = parts[0].Split(',');
                for (int h = 0; h < hosts.Length; h++)
                {
                    if (hosts[h].Length == 0)
                    {
                        continue;
                    }

                    if (!result._entries.TryGetValue(hosts[h], out List<byte[]>? values))
                    {
                        values = new List<byte[]>();
                        result._entries[hosts[h]] = values;
                    }

                    values.Add(keyBlob);
                }
            }

            if (result._entries.Count == 0)
            {
                throw new FileExchangeException(FileExchangeErrors.HostKeyMismatch, "The known-hosts file contains no usable entries: " + path);
            }

            return result;
        }

        /// <summary>Returns true when the key blob matches the host and port, including wildcard and hashed entries.</summary>
        /// <param name="host">The host name.</param>
        /// <param name="port">The port; 22 matches both host and [host]:22 entries.</param>
        /// <param name="keyBlob">The host key blob from the protocol.</param>
        /// <param name="found">True when a matching entry exists.</param>
        /// <returns>True when the key is trusted.</returns>
        public bool TryMatch(string host, int port, byte[] keyBlob, out bool found)
        {
            found = false;
            if (string.IsNullOrWhiteSpace(host) || keyBlob == null)
            {
                return false;
            }

            string[] candidates = new string[] { host, "[" + host + "]:" + port.ToString() };
            if (port == 22)
            {
                candidates = new string[] { host, "[" + host + "]:22" };
            }

            for (int c = 0; c < candidates.Length; c++)
            {
                if (_entries.TryGetValue(candidates[c], out List<byte[]>? values))
                {
                    for (int v = 0; v < values.Count; v++)
                    {
                        if (FixedTimeEquals(values[v], keyBlob))
                        {
                            found = true;
                            return true;
                        }
                    }
                }
            }

            List<string> patternKeys = new List<string>(_entries.Keys);
            for (int p = 0; p < patternKeys.Count; p++)
            {
                string key = patternKeys[p];
                if (!IsPattern(key))
                {
                    continue;
                }

                Regex pattern = WildcardToRegex(key);
                if ((pattern.IsMatch(host) ||
                    (port == 22 && pattern.IsMatch("[" + host + "]:22")) ||
                    pattern.IsMatch("[" + host + "]:" + port.ToString())) &&
                    _entries.TryGetValue(key, out List<byte[]>? values))
                {
                    for (int v = 0; v < values.Count; v++)
                    {
                        if (FixedTimeEquals(values[v], keyBlob))
                        {
                            found = true;
                            return true;
                        }
                    }
                }
            }

            List<string> hashedKeys = new List<string>(_entries.Keys);
            for (int h = 0; h < hashedKeys.Count; h++)
            {
                string key = hashedKeys[h];
                Match match = HashedHost.Match(key);
                if (!match.Success)
                {
                    continue;
                }

                string hashed = Convert.ToBase64String(HMACSHA1.HashData(Convert.FromBase64String(match.Groups[1].Value), Encoding.UTF8.GetBytes(host)));
                if (string.Equals(hashed, match.Groups[2].Value, StringComparison.OrdinalIgnoreCase) &&
                    _entries.TryGetValue(key, out List<byte[]>? values))
                {
                    for (int v = 0; v < values.Count; v++)
                    {
                        if (FixedTimeEquals(values[v], keyBlob))
                        {
                            found = true;
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool IsPattern(string value)
        {
            return value.IndexOf('*') >= 0 || value.IndexOf('?') >= 0;
        }

        private static Regex WildcardToRegex(string value)
        {
            StringBuilder builder = new StringBuilder("^");
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '*')
                {
                    builder.Append(".*");
                }
                else if (c == '?')
                {
                    builder.Append('.');
                }
                else
                {
                    builder.Append(Regex.Escape(c.ToString()));
                }
            }

            builder.Append('$');
            return new Regex(builder.ToString(), RegexOptions.CultureInvariant);
        }

        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left.Length != right.Length)
            {
                return false;
            }

            int difference = 0;
            for (int i = 0; i < left.Length; i++)
            {
                difference |= left[i] ^ right[i];
            }

            return difference == 0;
        }
    }

    /// <summary>Host-key pinning and known-hosts verification for SFTP endpoints.</summary>
    public static class HostKeyVerifier
    {
        /// <summary>Computes the SHA-256 fingerprint of an SSH host key blob as <c>sha256:base64</c> without padding.</summary>
        /// <param name="hostKey">The host key blob.</param>
        /// <returns>The canonical fingerprint.</returns>
        public static string ComputeFingerprint(byte[] hostKey)
        {
            if (hostKey == null)
            {
                throw new ArgumentNullException(nameof(hostKey));
            }

            return "sha256:" + Convert.ToBase64String(SHA256.HashData(hostKey)).TrimEnd('=');
        }

        /// <summary>Returns true when the host key is trusted by the endpoint policy and returns a reason when it is not.</summary>
        /// <param name="endpoint">The SFTP endpoint.</param>
        /// <param name="hostKey">The host key blob presented by the server.</param>
        /// <param name="reason">The reason when not trusted; empty when trusted.</param>
        /// <returns>True when trusted.</returns>
        public static bool IsTrusted(FileExchangeEndpoint endpoint, byte[] hostKey, out string reason)
        {
            reason = string.Empty;
            if (endpoint == null)
            {
                reason = "The SFTP endpoint is null.";
                return false;
            }

            if (hostKey == null || hostKey.Length == 0)
            {
                reason = "The server presented an empty host key.";
                return false;
            }

            string? pinned = endpoint.HostKeyFingerprint;
            string? knownHosts = endpoint.KnownHostsPath;

            if (endpoint.HostKeyPolicy == HostKeyPolicy.PinnedFingerprint)
            {
                if (string.IsNullOrWhiteSpace(pinned))
                {
                    reason = "A pinned host-key policy requires a fingerprint.";
                    return false;
                }

                if (MatchesFingerprint(hostKey, pinned))
                {
                    return true;
                }

                reason = "The host key does not match the pinned fingerprint.";
                return false;
            }

            if (endpoint.HostKeyPolicy == HostKeyPolicy.KnownHosts)
            {
                if (string.IsNullOrWhiteSpace(knownHosts))
                {
                    reason = "A known-hosts policy requires a known-hosts path.";
                    return false;
                }

                KnownHostsFile file = KnownHostsFile.Load(knownHosts);
                if (file.TryMatch(endpoint.Host ?? string.Empty, endpoint.EffectivePort, hostKey, out bool found) && found)
                {
                    return true;
                }

                reason = "The host key is not present in the known-hosts file.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(pinned) && MatchesFingerprint(hostKey, pinned))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(knownHosts))
            {
                KnownHostsFile file = KnownHostsFile.Load(knownHosts);
                if (file.TryMatch(endpoint.Host ?? string.Empty, endpoint.EffectivePort, hostKey, out bool found) && found)
                {
                    return true;
                }
            }

            reason = "The host key is not pinned and is not present in the known-hosts file.";
            return false;
        }

        private static bool MatchesFingerprint(byte[] hostKey, string expected)
        {
            if (string.IsNullOrWhiteSpace(expected))
            {
                return false;
            }

            byte[] hash = SHA256.HashData(hostKey);
            string actualBase64 = Convert.ToBase64String(hash).TrimEnd('=');
            string actualHex = Convert.ToHexString(hash).ToLowerInvariant();
            string normalized = NormalizeFingerprint(expected);
            return string.Equals(normalized, actualBase64, StringComparison.Ordinal) ||
                string.Equals(normalized, actualHex, StringComparison.Ordinal);
        }

        private static string NormalizeFingerprint(string expected)
        {
            string normalized = expected.Trim().ToLowerInvariant();
            if (normalized.StartsWith("sha256:", StringComparison.Ordinal))
            {
                normalized = normalized.Substring("sha256:".Length);
            }
            else if (normalized.StartsWith("sha-256:", StringComparison.Ordinal))
            {
                normalized = normalized.Substring("sha-256:".Length);
            }

            return normalized.Replace(":", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal);
        }
    }
}