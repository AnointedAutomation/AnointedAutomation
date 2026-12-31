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
        private readonly ImmutableArray<ParsedMapping> _mappings;

        /// <summary>Creates a map from mappings that have already been parsed and validated.</summary>
        /// <param name="mappings">The parsed mappings.</param>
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

        /// <summary>Decides whether one path is a proper ancestor of another, followed by a dot or an array marker.</summary>
        /// <param name="parent">The candidate ancestor path.</param>
        /// <param name="child">The candidate descendant path.</param>
        /// <returns>True when the child path lies under the parent path.</returns>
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

        /// <summary>Parses the source and target paths of one field mapping and checks that their array segment counts agree.</summary>
        /// <param name="mapping">The mapping to parse.</param>
        /// <param name="problems">Receives a message for each definition problem found.</param>
        /// <returns>The parsed mapping, or null when the array segment counts differ.</returns>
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

        /// <summary>Splits a dotted path into its segments, recording which segments are arrays.</summary>
        /// <param name="path">The dotted path to parse.</param>
        /// <param name="pathType">The word used for the path in problem messages, such as source or target.</param>
        /// <param name="problems">Receives a message for each problem found.</param>
        /// <returns>The parsed segments, empty when the path is blank.</returns>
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
                    problems.Add("The " + pathType + " path '" + path + "' contains an empty segment.");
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
                        problems.Add("The " + pathType + " path '" + path + "' contains an empty array segment.");
                        return new PathSegments(path, Array.Empty<PathSegment>(), 0);
                    }
                    arraySegmentCount++;
                }

                if (name.IndexOf('[') >= 0 || name.IndexOf(']') >= 0)
                {
                    problems.Add("The " + pathType + " path '" + path + "' contains invalid path syntax in segment '" + part + "'.");
                    return new PathSegments(path, Array.Empty<PathSegment>(), 0);
                }

                segments.Add(new PathSegment(name, isArray));
            }

            return new PathSegments(path, segments.ToArray(), arraySegmentCount);
        }

        /// <summary>Reports mappings whose target paths are duplicated or collide with one another.</summary>
        /// <param name="mappings">The parsed mappings to compare pairwise.</param>
        /// <param name="problems">Receives a message for each conflict found.</param>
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

            /// <summary>Creates one segment of a mapping path.</summary>
            /// <param name="name">The property name of the segment.</param>
            /// <param name="isArray">Whether the segment names an array.</param>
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

            /// <summary>Creates the parsed form of a mapping path.</summary>
            /// <param name="originalPath">The path text as written.</param>
            /// <param name="segments">The segments of the path, in order.</param>
            /// <param name="arraySegmentCount">How many of the segments are arrays.</param>
            public PathSegments(string originalPath, PathSegment[] segments, int arraySegmentCount)
            {
                OriginalPath = originalPath;
                Segments = segments;
                ArraySegmentCount = arraySegmentCount;
            }
        }
    }
}