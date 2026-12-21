// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AnointedAutomation.DataMapper
{
    /// <summary>
    /// Static class for mapping JSON records using a DataMap.
    /// </summary>
    public static class RecordMapper
    {
        private const string ButFound = "' but found ";
        private const string ExpectedObjectAt = "Expected object at '";
        private const string RequiredField = "Required field '";
        private const string ShapeMismatchCode = "shape-mismatch";

        /// <summary>
        /// Maps a single source JSON object to a target JSON object using the given data map.
        /// </summary>
        /// <param name="map">The data map defining the field mappings. Must not be null.</param>
        /// <param name="source">The source JSON object. Must not be null.</param>
        /// <returns>A <see cref="MapResult"/> containing the target object (or null if errors) and any errors.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="map"/> or <paramref name="source"/> is null.</exception>
        public static MapResult Map(DataMap map, JsonObject source)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            JsonObject target = new JsonObject();
            List<MapError> errors = new List<MapError>();

            MapAllMappings(source, target, map.Mappings, null, errors);

            JsonObject? resultTarget = errors.Count == 0 ? target : null;
            return new MapResult(resultTarget, errors);
        }

        /// <summary>
        /// Maps a batch of source JSON objects to target JSON objects using the given data map.
        /// </summary>
        /// <param name="map">The data map defining the field mappings. Must not be null.</param>
        /// <param name="sources">The list of source JSON objects. Must not be null.</param>
        /// <returns>A read-only list of <see cref="MapResult"/> instances, one per source object.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="map"/> or <paramref name="sources"/> is null.</exception>
        public static IReadOnlyList<MapResult> MapBatch(DataMap map, IReadOnlyList<JsonObject> sources)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources));
            }

            List<MapResult> results = new List<MapResult>();

            for (int i = 0; i < sources.Count; i++)
            {
                JsonObject source = sources[i];
                JsonObject target = new JsonObject();
                List<MapError> errors = new List<MapError>();

                MapAllMappings(source, target, map.Mappings, i, errors);

                JsonObject? resultTarget = errors.Count == 0 ? target : null;
                results.Add(new MapResult(resultTarget, errors));
            }

            return results.ToImmutableArray();
        }

        private static void AddGroupError(List<MappingCursor> cursors, int? rowIndex, string code, string message, List<MapError> errors)
        {
            foreach (DataMap.ParsedMapping mapping in cursors.Select(cursor => cursor.Mapping))
            {
                errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, code, message));
            }
        }

        private static void AddMissingRequiredErrors(List<MappingCursor> cursors, int? rowIndex, int? elementIndex, List<MapError> errors)
        {
            foreach (DataMap.ParsedMapping mapping in cursors.Select(cursor => cursor.Mapping))
            {
                if (mapping.IsRequired)
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "missing", AppendElementIndex(RequiredField + mapping.SourceSegments.OriginalPath + "' is absent.", elementIndex)));
                }
            }
        }

        private static string AppendElementIndex(string message, int? elementIndex)
        {
            if (elementIndex == null)
            {
                return message;
            }
            return message + " At array index " + elementIndex.Value + ".";
        }

        private static List<MappingCursor> BuildChildCursors(List<MappingCursor> cursors)
        {
            List<MappingCursor> childCursors = new List<MappingCursor>();

            foreach (MappingCursor cursor in cursors)
            {
                int sourceArrayIndex = FindArraySegmentIndex(cursor.Mapping.SourceSegments, cursor.SourceIndex);
                int targetArrayIndex = FindArraySegmentIndex(cursor.Mapping.TargetSegments, cursor.TargetIndex);
                childCursors.Add(new MappingCursor(cursor.Mapping, sourceArrayIndex + 1, targetArrayIndex + 1));
            }

            return childCursors;
        }

        private static JsonObject? BuildDefaultElement(List<MappingCursor> cursors, int? rowIndex, int? elementIndex, List<MapError> errors)
        {
            int errorsBefore = errors.Count;
            JsonObject defaultElement = new JsonObject();

            foreach (MappingCursor cursor in cursors)
            {
                DataMap.ParsedMapping mapping = cursor.Mapping;
                if (mapping.DefaultValue != null)
                {
                    int targetArrayIndex = FindArraySegmentIndex(mapping.TargetSegments, cursor.TargetIndex);
                    DataMap.PathSegments remainingTarget = Slice(mapping.TargetSegments, targetArrayIndex + 1);
                    SetValueAtPath(defaultElement, remainingTarget, mapping.DefaultValue.DeepClone(), mapping, rowIndex, elementIndex, errors);
                }
                else if (mapping.IsRequired)
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "missing", AppendElementIndex(RequiredField + mapping.SourceSegments.OriginalPath + "' is absent.", elementIndex)));
                }
            }

            return errors.Count > errorsBefore ? null : defaultElement;
        }

        private static string BuildPrefixKey(DataMap.PathSegments segments, int startIndex, int count)
        {
            StringBuilder key = new StringBuilder();

            for (int i = 0; i < count; i++)
            {
                DataMap.PathSegment segment = segments.Segments[startIndex + i];
                if (i > 0)
                {
                    key.Append('.');
                }
                key.Append(segment.Name);
                if (segment.IsArray)
                {
                    key.Append("[]");
                }
            }

            return key.ToString();
        }

        private static string DescribeKind(JsonNode? node)
        {
            if (node == null)
            {
                return "null";
            }
            return node.GetValueKind().ToString();
        }

        private static JsonObject? EnsureTargetParent(JsonObject root, DataMap.ParsedMapping mapping, DataMap.PathSegments segments, int startIndex, int segmentCount, MapPosition position, List<MapError> errors)
        {
            JsonObject current = root;

            for (int i = 0; i < segmentCount; i++)
            {
                DataMap.PathSegment segment = segments.Segments[startIndex + i];

                if (segment.IsArray)
                {
                    errors.Add(new MapError(position.RowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, ShapeMismatchCode, AppendElementIndex("Cannot navigate into array segment '" + segment.Name + "[]' before another array segment.", position.ElementIndex)));
                    return null;
                }

                JsonNode? nextNode;
                if (!current.TryGetPropertyValue(segment.Name, out nextNode))
                {
                    JsonObject newObj = new JsonObject();
                    current[segment.Name] = newObj;
                    current = newObj;
                }
                else if (nextNode is JsonObject nextObj)
                {
                    current = nextObj;
                }
                else
                {
                    errors.Add(new MapError(position.RowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, ShapeMismatchCode, AppendElementIndex(ExpectedObjectAt + segment.Name + ButFound + DescribeKind(nextNode) + ".", position.ElementIndex)));
                    return null;
                }
            }

            return current;
        }

        private static int FindArraySegmentIndex(DataMap.PathSegments segments, int startIndex)
        {
            for (int i = startIndex; i < segments.Segments.Length; i++)
            {
                if (segments.Segments[i].IsArray)
                {
                    return i;
                }
            }
            return -1;
        }

        private static PathLookup LookupArray(JsonObject root, DataMap.PathSegments segments, int startIndex, int prefixLength)
        {
            JsonNode? current = root;
            int arrayOffset = startIndex + prefixLength - 1;
            DataMap.PathSegment arraySegment = segments.Segments[arrayOffset];

            for (int i = startIndex; i < arrayOffset; i++)
            {
                DataMap.PathSegment segment = segments.Segments[i];
                if (segment.IsArray)
                {
                    return PathLookup.Error(ShapeMismatchCode, "Unexpected array segment '" + segment.Name + "[]' before '" + arraySegment.Name + "[]'.");
                }

                if (current == null)
                {
                    return PathLookup.Error(ShapeMismatchCode, ExpectedObjectAt + segment.Name + "' but found null.");
                }

                if (current is not JsonObject currentObject)
                {
                    return PathLookup.Error(ShapeMismatchCode, ExpectedObjectAt + segment.Name + ButFound + DescribeKind(current) + ".");
                }

                JsonNode? next;
                if (!currentObject.TryGetPropertyValue(segment.Name, out next))
                {
                    return PathLookup.Absent();
                }

                current = next;
            }

            if (current == null)
            {
                return PathLookup.Error(ShapeMismatchCode, ExpectedObjectAt + arraySegment.Name + "' but found null.");
            }

            if (current is not JsonObject parent)
            {
                return PathLookup.Error(ShapeMismatchCode, ExpectedObjectAt + arraySegment.Name + ButFound + DescribeKind(current) + ".");
            }

            JsonNode? arrayNode;
            if (!parent.TryGetPropertyValue(arraySegment.Name, out arrayNode))
            {
                return PathLookup.Absent();
            }

            if (arrayNode is JsonArray array)
            {
                return PathLookup.FoundValue(array);
            }

            return PathLookup.Error(ShapeMismatchCode, "Expected array at '" + arraySegment.Name + "[]' but found " + DescribeKind(arrayNode) + ".");
        }

        private static PathLookup LookupScalar(JsonObject root, DataMap.PathSegments segments)
        {
            JsonNode? current = root;

            for (int i = 0; i < segments.Segments.Length; i++)
            {
                DataMap.PathSegment segment = segments.Segments[i];
                if (segment.IsArray)
                {
                    return PathLookup.Error(ShapeMismatchCode, "Unexpected array segment '" + segment.Name + "[]' in scalar path '" + segments.OriginalPath + "'.");
                }

                if (current == null)
                {
                    return PathLookup.Error(ShapeMismatchCode, ExpectedObjectAt + segment.Name + "' but found null.");
                }

                if (current is not JsonObject currentObject)
                {
                    return PathLookup.Error(ShapeMismatchCode, ExpectedObjectAt + segment.Name + ButFound + DescribeKind(current) + ".");
                }

                JsonNode? next;
                if (!currentObject.TryGetPropertyValue(segment.Name, out next))
                {
                    return PathLookup.Absent();
                }

                current = next;
            }

            return PathLookup.FoundValue(current);
        }

        private static void MapAbsentCollection(JsonObject target, List<MappingCursor> cursors, int? rowIndex, int? elementIndex, List<MapError> errors)
        {
            bool hasDefault = cursors.Any(cursor => cursor.Mapping.DefaultValue != null);

            if (!hasDefault)
            {
                AddMissingRequiredErrors(cursors, rowIndex, elementIndex, errors);
                return;
            }

            MappingCursor first = cursors[0];
            int firstTargetArrayIndex = FindArraySegmentIndex(first.Mapping.TargetSegments, first.TargetIndex);
            int targetPrefixLength = firstTargetArrayIndex - first.TargetIndex + 1;
            DataMap.PathSegment targetArraySegment = first.Mapping.TargetSegments.Segments[firstTargetArrayIndex];

            JsonObject? defaultElement = BuildDefaultElement(cursors, rowIndex, elementIndex, errors);
            if (defaultElement == null)
            {
                return;
            }

            JsonObject? targetParent = EnsureTargetParent(target, first.Mapping, first.Mapping.TargetSegments, first.TargetIndex, targetPrefixLength - 1, new MapPosition(rowIndex, elementIndex), errors);
            if (targetParent == null)
            {
                return;
            }

            JsonArray targetArray = new JsonArray();
            targetArray.Add(defaultElement);
            targetParent[targetArraySegment.Name] = targetArray;
        }

        private static void MapAllMappings(JsonObject source, JsonObject target, ImmutableArray<DataMap.ParsedMapping> mappings, int? rowIndex, List<MapError> errors)
        {
            List<MappingCursor> cursors = new List<MappingCursor>();
            foreach (DataMap.ParsedMapping mapping in mappings)
            {
                cursors.Add(new MappingCursor(mapping, 0, 0));
            }

            MapContext(source, target, cursors, rowIndex, null, errors);
        }

        private static JsonArray MapCollectionElements(JsonArray sourceArray, DataMap.PathSegment sourceArraySegment, List<MappingCursor> cursors, int? rowIndex, int? elementIndex, List<MapError> errors)
        {
            JsonArray targetArray = new JsonArray();

            for (int sourceElementIndex = 0; sourceElementIndex < sourceArray.Count; sourceElementIndex++)
            {
                JsonNode? elementNode = sourceArray[sourceElementIndex];
                if (elementNode is not JsonObject sourceElement)
                {
                    string message = AppendElementIndex("Expected object in array '" + sourceArraySegment.Name + "[]' at index " + sourceElementIndex + ButFound + DescribeKind(elementNode) + ".", elementIndex);
                    AddGroupError(cursors, rowIndex, ShapeMismatchCode, message, errors);
                    continue;
                }

                JsonObject targetElement = new JsonObject();
                int errorsBefore = errors.Count;
                List<MappingCursor> childCursors = BuildChildCursors(cursors);

                MapContext(sourceElement, targetElement, childCursors, rowIndex, sourceElementIndex, errors);

                if (errors.Count == errorsBefore)
                {
                    targetArray.Add(targetElement);
                }
            }

            return targetArray;
        }

        private static void MapCollectionGroup(JsonObject source, JsonObject target, List<MappingCursor> cursors, int? rowIndex, int? elementIndex, List<MapError> errors)
        {
            MappingCursor first = cursors[0];
            int firstSourceArrayIndex = FindArraySegmentIndex(first.Mapping.SourceSegments, first.SourceIndex);
            int firstTargetArrayIndex = FindArraySegmentIndex(first.Mapping.TargetSegments, first.TargetIndex);
            int sourcePrefixLength = firstSourceArrayIndex - first.SourceIndex + 1;
            int targetPrefixLength = firstTargetArrayIndex - first.TargetIndex + 1;

            PathLookup arrayLookup = LookupArray(source, first.Mapping.SourceSegments, first.SourceIndex, sourcePrefixLength);
            if (arrayLookup.ErrorCode.Length > 0)
            {
                AddGroupError(cursors, rowIndex, arrayLookup.ErrorCode, AppendElementIndex(arrayLookup.ErrorMessage, elementIndex), errors);
                return;
            }

            if (!arrayLookup.Found)
            {
                MapAbsentCollection(target, cursors, rowIndex, elementIndex, errors);
                return;
            }

            if (arrayLookup.Value is not JsonArray sourceArray)
            {
                AddGroupError(cursors, rowIndex, ShapeMismatchCode, AppendElementIndex("Expected array but found " + DescribeKind(arrayLookup.Value) + ".", elementIndex), errors);
                return;
            }

            DataMap.PathSegment sourceArraySegment = first.Mapping.SourceSegments.Segments[firstSourceArrayIndex];
            DataMap.PathSegment targetArraySegment = first.Mapping.TargetSegments.Segments[firstTargetArrayIndex];

            JsonObject? targetParent = EnsureTargetParent(target, first.Mapping, first.Mapping.TargetSegments, first.TargetIndex, targetPrefixLength - 1, new MapPosition(rowIndex, elementIndex), errors);
            if (targetParent == null)
            {
                return;
            }

            targetParent[targetArraySegment.Name] = MapCollectionElements(sourceArray, sourceArraySegment, cursors, rowIndex, elementIndex, errors);
        }

        private static void MapContext(JsonObject source, JsonObject target, List<MappingCursor> cursors, int? rowIndex, int? elementIndex, List<MapError> errors)
        {
            List<MappingCursor> scalarCursors = new List<MappingCursor>();
            Dictionary<string, List<MappingCursor>> groups = new Dictionary<string, List<MappingCursor>>(StringComparer.Ordinal);

            foreach (MappingCursor cursor in cursors)
            {
                int sourceArrayIndex = FindArraySegmentIndex(cursor.Mapping.SourceSegments, cursor.SourceIndex);
                if (sourceArrayIndex < 0)
                {
                    scalarCursors.Add(cursor);
                    continue;
                }

                int targetArrayIndex = FindArraySegmentIndex(cursor.Mapping.TargetSegments, cursor.TargetIndex);
                string key = BuildPrefixKey(cursor.Mapping.SourceSegments, cursor.SourceIndex, sourceArrayIndex - cursor.SourceIndex + 1)
                    + "|" + BuildPrefixKey(cursor.Mapping.TargetSegments, cursor.TargetIndex, targetArrayIndex - cursor.TargetIndex + 1);

                if (!groups.ContainsKey(key))
                {
                    groups[key] = new List<MappingCursor>();
                }
                groups[key].Add(cursor);
            }

            foreach (MappingCursor cursor in scalarCursors)
            {
                MapScalar(source, target, cursor, rowIndex, elementIndex, errors);
            }

            foreach (KeyValuePair<string, List<MappingCursor>> group in groups)
            {
                MapCollectionGroup(source, target, group.Value, rowIndex, elementIndex, errors);
            }
        }

        private static void MapScalar(JsonObject source, JsonObject target, MappingCursor cursor, int? rowIndex, int? elementIndex, List<MapError> errors)
        {
            DataMap.ParsedMapping mapping = cursor.Mapping;
            DataMap.PathSegments sourceSegments = Slice(mapping.SourceSegments, cursor.SourceIndex);
            DataMap.PathSegments targetSegments = Slice(mapping.TargetSegments, cursor.TargetIndex);

            PathLookup lookup = LookupScalar(source, sourceSegments);
            if (lookup.ErrorCode.Length > 0)
            {
                errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, lookup.ErrorCode, AppendElementIndex(lookup.ErrorMessage, elementIndex)));
                return;
            }

            if (!lookup.Found)
            {
                if (mapping.DefaultValue != null)
                {
                    SetValueAtPath(target, targetSegments, mapping.DefaultValue.DeepClone(), mapping, rowIndex, elementIndex, errors);
                }
                else if (mapping.IsRequired)
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "missing", AppendElementIndex(RequiredField + mapping.SourceSegments.OriginalPath + "' is absent.", elementIndex)));
                }
                return;
            }

            JsonNode? nodeValue = lookup.Value;
            if (nodeValue == null)
            {
                if (mapping.IsRequired)
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "null-required", AppendElementIndex(RequiredField + mapping.SourceSegments.OriginalPath + "' is null.", elementIndex)));
                    return;
                }

                SetValueAtPath(target, targetSegments, null, mapping, rowIndex, elementIndex, errors);
                return;
            }

            JsonNode sourceValue = nodeValue;
            JsonNode? valueToWrite = sourceValue;
            IValueConverter? converter = mapping.Converter;

            if (converter != null)
            {
                ConversionResult conversionResult = converter.Convert(sourceValue);
                if (!conversionResult.IsSuccess)
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "conversion-failed", AppendElementIndex("Converter '" + converter.Name + "' failed for '" + mapping.SourceSegments.OriginalPath + "': " + conversionResult.Reason, elementIndex)));
                    return;
                }

                valueToWrite = conversionResult.Value;
            }

            JsonNode? clonedValue = null;
            if (valueToWrite != null)
            {
                clonedValue = valueToWrite.DeepClone();
            }

            SetValueAtPath(target, targetSegments, clonedValue, mapping, rowIndex, elementIndex, errors);
        }

        private static void SetValueAtPath(JsonObject root, DataMap.PathSegments segments, JsonNode? value, DataMap.ParsedMapping mapping, int? rowIndex, int? elementIndex, List<MapError> errors)
        {
            if (segments.Segments.Length == 0)
            {
                return;
            }

            JsonObject current = root;

            for (int i = 0; i < segments.Segments.Length - 1; i++)
            {
                DataMap.PathSegment segment = segments.Segments[i];

                if (segment.IsArray)
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, ShapeMismatchCode, AppendElementIndex("Cannot navigate into array segment '" + segment.Name + "[]' at position " + i + " when more segments follow.", elementIndex)));
                    return;
                }

                JsonNode? nextNode;
                if (!current.TryGetPropertyValue(segment.Name, out nextNode))
                {
                    JsonObject newObj = new JsonObject();
                    current[segment.Name] = newObj;
                    current = newObj;
                }
                else if (nextNode is JsonObject nextObj)
                {
                    current = nextObj;
                }
                else
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, ShapeMismatchCode, AppendElementIndex(ExpectedObjectAt + segment.Name + ButFound + DescribeKind(nextNode) + ".", elementIndex)));
                    return;
                }
            }

            DataMap.PathSegment lastSegment = segments.Segments[segments.Segments.Length - 1];
            if (lastSegment.IsArray)
            {
                errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, ShapeMismatchCode, AppendElementIndex("Expected scalar target segment at '" + lastSegment.Name + "' but found an array segment.", elementIndex)));
                return;
            }

            current[lastSegment.Name] = value;
        }

        private static DataMap.PathSegments Slice(DataMap.PathSegments segments, int startIndex)
        {
            int count = segments.Segments.Length - startIndex;
            DataMap.PathSegment[] sliced = new DataMap.PathSegment[count];
            int arrayCount = 0;

            for (int i = 0; i < count; i++)
            {
                sliced[i] = segments.Segments[startIndex + i];
                if (sliced[i].IsArray)
                {
                    arrayCount++;
                }
            }

            return new DataMap.PathSegments(segments.OriginalPath, sliced, arrayCount);
        }

        private readonly struct MappingCursor
        {
            public readonly int SourceIndex;
            public readonly int TargetIndex;
            public readonly DataMap.ParsedMapping Mapping;

            public MappingCursor(DataMap.ParsedMapping mapping, int sourceIndex, int targetIndex)
            {
                Mapping = mapping;
                SourceIndex = sourceIndex;
                TargetIndex = targetIndex;
            }
        }

        private readonly struct MapPosition
        {
            public readonly int? ElementIndex;
            public readonly int? RowIndex;

            public MapPosition(int? rowIndex, int? elementIndex)
            {
                RowIndex = rowIndex;
                ElementIndex = elementIndex;
            }
        }

        private readonly struct PathLookup
        {
            public readonly bool Found;
            public readonly string ErrorCode;
            public readonly string ErrorMessage;
            public readonly JsonNode? Value;

            private PathLookup(bool found, JsonNode? value, string errorCode, string errorMessage)
            {
                Found = found;
                Value = value;
                ErrorCode = errorCode;
                ErrorMessage = errorMessage;
            }

            public static PathLookup Absent()
            {
                return new PathLookup(false, null, "", "");
            }

            public static PathLookup Error(string code, string message)
            {
                return new PathLookup(false, null, code, message);
            }

            public static PathLookup FoundValue(JsonNode? value)
            {
                return new PathLookup(true, value, "", "");
            }
        }
    }
}
