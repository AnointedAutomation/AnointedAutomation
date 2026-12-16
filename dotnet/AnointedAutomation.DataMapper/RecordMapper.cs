// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json.Nodes;

namespace AnointedAutomation.DataMapper
{
    /// <summary>
    /// Static class for mapping JSON records using a DataMap.
    /// </summary>
    public static class RecordMapper
    {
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

        private static void MapAllMappings(JsonObject source, JsonObject target, ImmutableArray<DataMap.ParsedMapping> mappings, int? rowIndex, List<MapError> errors)
        {
            List<DataMap.ParsedMapping> simpleMappings = new List<DataMap.ParsedMapping>();
            List<DataMap.ParsedMapping> collectionMappings = new List<DataMap.ParsedMapping>();

            foreach (DataMap.ParsedMapping mapping in mappings)
            {
                if (mapping.SourceSegments.ArraySegmentCount == 0)
                {
                    simpleMappings.Add(mapping);
                }
                else
                {
                    collectionMappings.Add(mapping);
                }
            }

            foreach (DataMap.ParsedMapping mapping in simpleMappings)
            {
                MapSimpleMapping(source, target, mapping, rowIndex, errors);
            }

            if (collectionMappings.Count > 0)
            {
                MapCollectionMappings(source, target, collectionMappings, rowIndex, errors);
            }
        }

        private static void MapSimpleMapping(JsonObject source, JsonObject target, DataMap.ParsedMapping mapping, int? rowIndex, List<MapError> errors)
        {
            (JsonNode? sourceValue, string? errorCode, string? errorMessage) = GetValueAtPathWithError(source, mapping.SourceSegments);

            if (errorCode != null)
            {
                errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, errorCode, errorMessage!));
                return;
            }

            if (sourceValue == null)
            {
                if (mapping.DefaultValue != null)
                {
                    SetValueAtPath(target, mapping.TargetSegments, mapping.DefaultValue.DeepClone(), errors, rowIndex);
                }
                else if (mapping.IsRequired)
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "missing", "Required field '" + mapping.SourceSegments.OriginalPath + "' is absent."));
                }
                return;
            }

            if (sourceValue.GetValueKind() == System.Text.Json.JsonValueKind.Null)
            {
                if (mapping.IsRequired)
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "null-required", "Required field '" + mapping.SourceSegments.OriginalPath + "' is null."));
                    return;
                }

                SetValueAtPath(target, mapping.TargetSegments, null, errors, rowIndex);
                return;
            }

            JsonNode? valueToWrite = sourceValue;

            if (mapping.Converter != null)
            {
                ConversionResult conversionResult = mapping.Converter.Convert(sourceValue);
                if (!conversionResult.Success)
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "conversion-failed", "Converter '" + mapping.Converter.Name + "' failed for '" + mapping.SourceSegments.OriginalPath + "': " + conversionResult.Reason));
                    return;
                }

                valueToWrite = conversionResult.Value;
            }

            JsonNode clonedValue = valueToWrite != null ? valueToWrite.DeepClone() : null;
            SetValueAtPath(target, mapping.TargetSegments, clonedValue, errors, rowIndex);
        }

        private static void MapCollectionMappings(JsonObject source, JsonObject target, List<DataMap.ParsedMapping> mappings, int? rowIndex, List<MapError> errors)
        {
            Dictionary<string, List<DataMap.ParsedMapping>> groups = new Dictionary<string, List<DataMap.ParsedMapping>>();

            foreach (DataMap.ParsedMapping mapping in mappings)
            {
                string key = mapping.SourceSegments.OriginalPath + "|" + mapping.TargetSegments.OriginalPath;
                if (!groups.ContainsKey(key))
                {
                    groups[key] = new List<DataMap.ParsedMapping>();
                }
                groups[key].Add(mapping);
            }

            foreach (KeyValuePair<string, List<DataMap.ParsedMapping>> group in groups)
            {
                DataMap.ParsedMapping firstMapping = group.Value[0];
                MapCollectionGroup(source, target, firstMapping.SourceSegments, firstMapping.TargetSegments, group.Value, rowIndex, errors);
            }
        }

        private static void MapCollectionGroup(JsonObject source, JsonObject target, DataMap.PathSegments sourceSegments, DataMap.PathSegments targetSegments, List<DataMap.ParsedMapping> mappings, int? rowIndex, List<MapError> errors)
        {
            int arraySegmentIndex = FindArraySegmentIndex(sourceSegments);
            if (arraySegmentIndex < 0)
            {
                return;
            }

            (JsonNode? arrayNode, string? errorCode, string? errorMessage) = GetValueAtPathWithError(source, sourceSegments, arraySegmentIndex);
            if (errorCode != null)
            {
                errors.Add(new MapError(rowIndex, sourceSegments.OriginalPath, targetSegments.OriginalPath, errorCode, errorMessage!));
                return;
            }

            if (arrayNode == null)
            {
                foreach (DataMap.ParsedMapping mapping in mappings)
                {
                    if (mapping.DefaultValue != null)
                    {
                        JsonArray targetArray = new JsonArray();
                        targetArray.Add(mapping.DefaultValue.DeepClone());
                        SetValueAtPath(target, mapping.TargetSegments, targetArray, errors, rowIndex);
                    }
                    else if (mapping.IsRequired)
                    {
                        errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "missing", "Required field '" + mapping.SourceSegments.OriginalPath + "' is absent."));
                    }
                }
                return;
            }

            if (arrayNode is not JsonArray sourceArray)
            {
                errors.Add(new MapError(rowIndex, sourceSegments.OriginalPath, targetSegments.OriginalPath, "shape-mismatch", "Expected array at '" + sourceSegments.Segments[arraySegmentIndex].Name + "[]' but found " + arrayNode.GetValueKind() + "."));
                return;
            }

            JsonArray? targetArray = null;
            int targetArraySegmentIndex = FindArraySegmentIndex(targetSegments);
            string targetArrayName = targetSegments.Segments[targetArraySegmentIndex].Name;

            for (int elementIndex = 0; elementIndex < sourceArray.Count; elementIndex++)
            {
                JsonNode? sourceElement = sourceArray[elementIndex];
                if (sourceElement is not JsonObject sourceElementObject)
                {
                    foreach (DataMap.ParsedMapping mapping in mappings)
                    {
                        errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "shape-mismatch", "Expected object in array '" + sourceSegments.Segments[arraySegmentIndex].Name + "[]' at index " + elementIndex + " but found " + (sourceElement?.GetValueKind().ToString() ?? "null") + "."));
                    }
                    continue;
                }

                if (targetArray == null)
                {
                    targetArray = new JsonArray();
                }

                JsonObject targetElement = new JsonObject();
                bool elementHasErrors = false;

                foreach (DataMap.ParsedMapping mapping in mappings)
                {
                    DataMap.PathSegments remainingSourceSegments = GetRemainingSegments(mapping.SourceSegments, arraySegmentIndex);
                    DataMap.PathSegments remainingTargetSegments = GetRemainingSegments(mapping.TargetSegments, targetArraySegmentIndex);

                    (JsonNode? elementValue, string? elemErrorCode, string? elemErrorMessage) = GetValueAtPathWithError(sourceElementObject, remainingSourceSegments);

                    if (elemErrorCode != null)
                    {
                        errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, elemErrorCode, elemErrorMessage!));
                        elementHasErrors = true;
                        continue;
                    }

                    if (elementValue == null)
                    {
                        if (mapping.DefaultValue != null)
                        {
                            targetElement[remainingTargetSegments.Segments[0].Name] = mapping.DefaultValue.DeepClone();
                        }
                        else if (mapping.IsRequired)
                        {
                            errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "missing", "Required field '" + mapping.SourceSegments.OriginalPath + "' is absent at array index " + elementIndex + "."));
                            elementHasErrors = true;
                        }
                        continue;
                    }

                    if (elementValue.GetValueKind() == System.Text.Json.JsonValueKind.Null)
                    {
                        if (mapping.IsRequired)
                        {
                            errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "null-required", "Required field '" + mapping.SourceSegments.OriginalPath + "' is null at array index " + elementIndex + "."));
                            elementHasErrors = true;
                            continue;
                        }
                        targetElement[remainingTargetSegments.Segments[0].Name] = null;
                        continue;
                    }

                    JsonNode? valueToWrite = elementValue;

                    if (mapping.Converter != null)
                    {
                        ConversionResult conversionResult = mapping.Converter.Convert(elementValue);
                        if (!conversionResult.Success)
                        {
                            errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "conversion-failed", "Converter '" + mapping.Converter.Name + "' failed for '" + mapping.SourceSegments.OriginalPath + "' at array index " + elementIndex + ": " + conversionResult.Reason));
                            elementHasErrors = true;
                            continue;
                        }
                        valueToWrite = conversionResult.Value;
                    }

                    targetElement[remainingTargetSegments.Segments[0].Name] = valueToWrite != null ? valueToWrite.DeepClone() : null;
                }

                if (!elementHasErrors)
                {
                    targetArray.Add(targetElement);
                }
            }

            if (targetArray != null && targetArray.Count > 0)
            {
                JsonObject targetParent = EnsureTargetParent(target, targetSegments, targetArraySegmentIndex, errors, rowIndex);
                if (targetParent != null)
                {
                    targetParent[targetArrayName] = targetArray;
                }
            }
        }

        private static int FindArraySegmentIndex(DataMap.PathSegments segments)
        {
            for (int i = 0; i < segments.Segments.Length; i++)
            {
                if (segments.Segments[i].IsArray)
                {
                    return i;
                }
            }
            return -1;
        }

        private static DataMap.PathSegments GetRemainingSegments(DataMap.PathSegments segments, int arraySegmentIndex)
        {
            DataMap.PathSegment[] remaining = new DataMap.PathSegment[segments.Segments.Length - arraySegmentIndex - 1];
            for (int i = arraySegmentIndex + 1; i < segments.Segments.Length; i++)
            {
                remaining[i - arraySegmentIndex - 1] = segments.Segments[i];
            }
            return new DataMap.PathSegments(segments.OriginalPath, remaining, 0);
        }

        private static (JsonNode? value, string? errorCode, string? errorMessage) GetValueAtPathWithError(JsonObject root, DataMap.PathSegments segments, int stopBeforeIndex = -1)
        {
            JsonNode? current = root;
            int maxIndex = stopBeforeIndex >= 0 ? stopBeforeIndex : segments.Segments.Length;

            for (int i = 0; i < maxIndex; i++)
            {
                DataMap.PathSegment segment = segments.Segments[i];

                if (current == null)
                {
                    return (null, "missing", "Path '" + segments.OriginalPath + "' is absent at segment '" + segment.Name + "'.");
                }

                if (segment.IsArray)
                {
                    if (current is JsonArray array)
                    {
                        return (array, null, null);
                    }
                    else
                    {
                        return (null, "shape-mismatch", "Expected array at '" + segment.Name + "[]' but found " + current.GetValueKind() + ".");
                    }
                }
                else
                {
                    if (current is JsonObject obj)
                    {
                        if (obj.TryGetPropertyValue(segment.Name, out JsonNode? value))
                        {
                            current = value;
                        }
                        else
                        {
                            return (null, null, null);
                        }
                    }
                    else
                    {
                        return (null, "shape-mismatch", "Expected object at '" + segment.Name + "' but found " + current.GetValueKind() + ".");
                    }
                }
            }

            return (current, null, null);
        }

        private static void SetValueAtPath(JsonObject root, DataMap.PathSegments segments, JsonNode? value, List<MapError> errors, int? rowIndex)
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
                    errors.Add(new MapError(rowIndex, segments.OriginalPath, segments.OriginalPath, "shape-mismatch", "Cannot navigate into array segment '" + segment.Name + "[]' at position " + i + " when more segments follow."));
                    return;
                }

                if (!current.TryGetPropertyValue(segment.Name, out JsonNode? nextNode))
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
                    string kind = nextNode?.GetValueKind().ToString() ?? "null";
                    errors.Add(new MapError(rowIndex, segments.OriginalPath, segments.OriginalPath, "shape-mismatch", "Expected object at '" + segment.Name + "' but found " + kind + "."));
                    return;
                }
            }

            DataMap.PathSegment lastSegment = segments.Segments[segments.Segments.Length - 1];

            if (lastSegment.IsArray)
            {
                if (value is JsonArray arrayValue)
                {
                    current[lastSegment.Name] = arrayValue;
                }
                else
                {
                    string kind = value?.GetValueKind().ToString() ?? "null";
                    errors.Add(new MapError(rowIndex, segments.OriginalPath, segments.OriginalPath, "shape-mismatch", "Expected array for target '" + lastSegment.Name + "[]' but got " + kind + "."));
                }
            }
            else
            {
                current[lastSegment.Name] = value;
            }
        }

        private static JsonObject? EnsureTargetParent(JsonObject root, DataMap.PathSegments segments, int arraySegmentIndex, List<MapError> errors, int? rowIndex)
        {
            if (arraySegmentIndex == 0)
            {
                return root;
            }

            JsonObject current = root;

            for (int i = 0; i < arraySegmentIndex; i++)
            {
                DataMap.PathSegment segment = segments.Segments[i];

                if (!current.TryGetPropertyValue(segment.Name, out JsonNode? nextNode))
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
                    string kind = nextNode?.GetValueKind().ToString() ?? "null";
                    errors.Add(new MapError(rowIndex, segments.OriginalPath, segments.OriginalPath, "shape-mismatch", "Expected object at '" + segment.Name + "' but found " + kind + "."));
                    return null;
                }
            }

            return current;
        }
    }
}