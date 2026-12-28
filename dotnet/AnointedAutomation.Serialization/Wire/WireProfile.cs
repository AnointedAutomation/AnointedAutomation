// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

using static AnointedAutomation.Serialization.Wire.WireSegments;

namespace AnointedAutomation.Serialization.Wire
{
    /// <summary>
    /// The wire pattern of one vendor API surface: the key style it writes, the keys its style does not produce, and the
    /// objects whose keys are data. Profiles are code, one static instance per vendor surface; <see cref="Name"/> must be
    /// unique per distinct profile (it keys the stamp and the cached typed options).
    /// </summary>
    public sealed class WireProfile
    {
        private const string AllObjects = "**";
        private const string AnyKey = "*";

        private readonly bool _everyObjectOpaque;
        private readonly IReadOnlyList<string[]> _opaqueSegments;

        /// <summary>Creates a profile.</summary>
        /// <param name="name">Profile name, written into every <see cref="WireStamp"/>.</param>
        /// <param name="style">The key style the vendor writes.</param>
        /// <param name="keyExceptions">Our PascalCase key to the vendor key, for keys the style does not produce; applies anywhere in the blob.</param>
        /// <param name="opaquePaths">Objects whose keys are data: vendor key segments joined with '/', '*' = any key, '[]' = any array element, "" = the root, "**" = every object.</param>
        /// <exception cref="ArgumentException">The name is empty, an exception key is not PascalCase, or an opaque path is malformed.</exception>
        public WireProfile(string name, WireStyle style, IReadOnlyDictionary<string, string> keyExceptions, IReadOnlyList<string> opaquePaths)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(keyExceptions);
            ArgumentNullException.ThrowIfNull(opaquePaths);

            Dictionary<string, string> exceptions = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in keyExceptions)
            {
                if (!IsPascalTokenizable(pair.Key))
                {
                    throw new ArgumentException($"The key exception '{pair.Key}' is not a PascalCase key.", nameof(keyExceptions));
                }

                if (string.IsNullOrEmpty(pair.Value))
                {
                    throw new ArgumentException($"The key exception '{pair.Key}' has an empty vendor key.", nameof(keyExceptions));
                }

                exceptions.Add(pair.Key, pair.Value);
            }

            List<string[]> segments = new List<string[]>();
            List<string> paths = new List<string>(opaquePaths.Count);
            bool everyObject = false;
            foreach (string path in opaquePaths)
            {
                if (path == null)
                {
                    throw new ArgumentException("An opaque path is null.", nameof(opaquePaths));
                }

                paths.Add(path);
                if (string.Equals(path, AllObjects, StringComparison.Ordinal))
                {
                    everyObject = true;
                    continue;
                }

                segments.Add(ParsePath(path));
            }

            Name = name;
            Style = style;
            KeyExceptions = exceptions;
            OpaquePaths = paths;
            _opaqueSegments = segments;
            _everyObjectOpaque = everyObject;
        }

        /// <summary>Our PascalCase key to the vendor key, applying anywhere in the blob.</summary>
        public IReadOnlyDictionary<string, string> KeyExceptions { get; }

        /// <summary>The profile name written into every stamp.</summary>
        public string Name { get; }

        /// <summary>The opaque paths this profile was built with.</summary>
        public IReadOnlyList<string> OpaquePaths { get; }

        /// <summary>The key style the vendor writes.</summary>
        public WireStyle Style { get; }

        /// <summary>
        /// True when the object at <paramref name="vendorPath"/> (vendor key segments from the root, array elements as "[]")
        /// has data-valued keys that must be kept verbatim.
        /// </summary>
        public bool IsOpaqueObject(IReadOnlyList<string> vendorPath)
        {
            ArgumentNullException.ThrowIfNull(vendorPath);
            if (_everyObjectOpaque)
            {
                return true;
            }

            foreach (string[] segments in _opaqueSegments)
            {
                if (segments.Length != vendorPath.Count)
                {
                    continue;
                }

                bool matches = true;
                for (int i = 0; i < segments.Length && matches; i++)
                {
                    if (string.Equals(segments[i], AnyKey, StringComparison.Ordinal))
                    {
                        matches = !string.Equals(vendorPath[i], ArrayElement, StringComparison.Ordinal);
                    }
                    else
                    {
                        matches = string.Equals(segments[i], vendorPath[i], StringComparison.Ordinal);
                    }
                }

                if (matches)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsLetterOrDigit(char c) =>
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');

        private static bool IsPascalTokenizable(string key)
        {
            if (string.IsNullOrEmpty(key) || key[0] < 'A' || key[0] > 'Z')
            {
                return false;
            }

            for (int i = 0; i < key.Length; i++)
            {
                if (!IsLetterOrDigit(key[i]))
                {
                    return false;
                }
            }

            return WireKeyMapper.Tokenize(key).Count > 0;
        }

        private static string[] ParsePath(string path)
        {
            if (path.Length == 0)
            {
                return Array.Empty<string>();
            }

            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i].Length == 0 || string.Equals(segments[i], AllObjects, StringComparison.Ordinal))
                {
                    throw new ArgumentException($"The opaque path '{path}' is malformed.", nameof(path));
                }
            }

            return segments;
        }
    }
}
