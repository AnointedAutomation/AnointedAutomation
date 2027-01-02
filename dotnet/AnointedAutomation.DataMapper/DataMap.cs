// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json.Nodes;

namespace AnointedAutomation.DataMapper
{
    /// <summary>
    /// Represents a validated, immutable collection of field mappings ready for mapping operations.
    /// </summary>
    public sealed class DataMap
    {
        private const string PathQuote = " path '";

        private readonly ImmutableArray<ParsedMapping> _mappings;

        private DataMap(ImmutableArray<ParsedMapping> mappings)
        {
            _mappings = mappings;
        }

        /// <summary>
        /// Gets the parsed mappings.
        /// </summary>
        internal ImmutableArray<ParsedMapping> Mappings
        {
            get { return _mappings; }
        }

        /// <summary>
        /// Creates a new <see cref="DataMap"/> from the given field mappings, validating the definition.
        /// </summary>
        /// <param name="mappings">The field mappings to include in the data map. Must not be null.</param>
        /// <returns>A new <see cref="DataMap"/> instance.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="mappings"/> is null.</exception>
        /// <exception cref="DataMapDefinitionException">The definition contains errors (duplicate target, parent/child targets, mismatched array segments, or invalid path syntax).</exception>
        public static DataMap Create(IEnumerable<FieldMapping> mappings)
        {
            if (mappings == null)
            {
                throw new ArgumentNullException(nameof(mappings));
            }

            List<ParsedMapping> parsed = new List<ParsedMapping>();
            List<string> problems = new List<string>();

            foreach (FieldMapping mapping in mappings)
            {
                ParsedMapping? parsedMapping = ParseMapping(mapping, problems);
                if (parsedMapping != null)
                {
                    parsed.Add(parsedMapping);
                }
            }

            ValidateMappings(parsed, problems);

            if (problems.Count > 0)
            {
                throw new DataMapDefinitionException(problems);
            }

            return new DataMap(parsed.ToImmutableArray());
        }

        private static bool IsParentPath(string parent, string child)
        {
            if (child.Length <= parent.Length)
            {
                return false;
            }

            if (!child.StartsWith(parent, StringComparison.Ordinal))
            {
                return false;
            }

            char nextChar = child[parent.Length];
            return nextChar == '.';
        }

        private static ParsedMapping? ParseMapping(FieldMapping mapping, List<string> problems)
        {
            PathSegments sourceSegments = ParsePath(mapping.SourcePath, "source", problems);
            PathSegments targetSegments = ParsePath(mapping.TargetPath, "target", problems);

            if (sourceSegments.ArraySegmentCount != targetSegments.ArraySegmentCount)
            {
                problems.Add("Mapping from '" + mapping.SourcePath + "' to '" + mapping.TargetPath + "' has mismatched array segment counts (source: " + sourceSegments.ArraySegmentCount + ", target: " + targetSegments.ArraySegmentCount + ").");
                return null;
            }

            return new ParsedMapping
            {
                SourceSegments = sourceSegments,
                TargetSegments = targetSegments,
                IsRequired = mapping.IsRequired,
                DefaultValue = mapping.DefaultValue,
                Converter = mapping.Converter
            };
        }

        private static PathSegments ParsePath(string path, string pathType, List<string> problems)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                problems.Add("The " + pathType + " path must not be empty or whitespace.");
                return new PathSegments(path, Array.Empty<PathSegment>(), 0);
            }

            List<PathSegment> segments = new List<PathSegment>();
            int arraySegmentCount = 0;

            string[] parts = path.Split('.');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length == 0)
                {
                    problems.Add("The " + pathType + PathQuote + path + "' contains an empty segment.");
                    return new PathSegments(path, Array.Empty<PathSegment>(), 0);
                }

                bool isArray = false;
                string name = part;

                if (part.EndsWith("[]", StringComparison.Ordinal))
                {
                    isArray = true;
                    name = part.Substring(0, part.Length - 2);
                    if (name.Length == 0)
                    {
                        problems.Add("The " + pathType + PathQuote + path + "' contains an empty array segment.");
                        return new PathSegments(path, Array.Empty<PathSegment>(), 0);
                    }
                    arraySegmentCount++;
                }

                if (name.IndexOf('[') >= 0 || name.IndexOf(']') >= 0)
                {
                    problems.Add("The " + pathType + PathQuote + path + "' contains invalid path syntax in segment '" + part + "'.");
                    return new PathSegments(path, Array.Empty<PathSegment>(), 0);
                }

                segments.Add(new PathSegment(name, isArray));
            }

            return new PathSegments(path, segments.ToArray(), arraySegmentCount);
        }

        private static void ValidateMappings(List<ParsedMapping> mappings, List<string> problems)
        {
            for (int i = 0; i < mappings.Count; i++)
            {
                for (int j = i + 1; j < mappings.Count; j++)
                {
                    ParsedMapping a = mappings[i];
                    ParsedMapping b = mappings[j];

                    string targetPathA = a.TargetSegments.OriginalPath;
                    string targetPathB = b.TargetSegments.OriginalPath;

                    if (string.Equals(targetPathA, targetPathB, StringComparison.Ordinal))
                    {
                        problems.Add("Duplicate target path: '" + targetPathA + "'.");
                    }
                    else if (IsParentPath(targetPathA, targetPathB))
                    {
                        problems.Add("Target path '" + targetPathA + "' is a parent of '" + targetPathB + "'.");
                    }
                    else if (IsParentPath(targetPathB, targetPathA))
                    {
                        problems.Add("Target path '" + targetPathB + "' is a parent of '" + targetPathA + "'.");
                    }
                }
            }
        }

        /// <summary>
        /// Represents a parsed field mapping ready for execution.
        /// </summary>
        internal sealed class ParsedMapping
        {
            public bool IsRequired;
            public PathSegments SourceSegments;
            public PathSegments TargetSegments;
            public IValueConverter? Converter;
            public JsonNode? DefaultValue;
        }

        /// <summary>
        /// Represents a single segment in a path.
        /// </summary>
        internal readonly struct PathSegment
        {
            public readonly bool IsArray;
            public readonly string Name;

            public PathSegment(string name, bool isArray)
            {
                Name = name;
                IsArray = isArray;
            }
        }

        /// <summary>
        /// Represents a parsed path with its segments.
        /// </summary>
        internal readonly struct PathSegments
        {
            public readonly int ArraySegmentCount;
            public readonly string OriginalPath;
            public readonly PathSegment[] Segments;

            public PathSegments(string originalPath, PathSegment[] segments, int arraySegmentCount)
            {
                OriginalPath = originalPath;
                Segments = segments;
                ArraySegmentCount = arraySegmentCount;
            }
        }
    }
}