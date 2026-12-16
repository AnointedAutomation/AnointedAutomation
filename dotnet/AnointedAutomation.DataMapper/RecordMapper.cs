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

            foreach (DataMap.ParsedMapping mapping in map.Mappings)
            {
                MapSingleMapping(source, target, mapping, null, errors);
            }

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

                foreach (DataMap.ParsedMapping mapping in map.Mappings)
                {
                    MapSingleMapping(source, target, mapping, i, errors);
                }

                JsonObject? resultTarget = errors.Count == 0 ? target : null;
                results.Add(new MapResult(resultTarget, errors));
            }

            return results.ToImmutableArray();
        }

        private static void MapSingleMapping(JsonObject source, JsonObject target, DataMap.ParsedMapping mapping, int? rowIndex, List<MapError> errors)
        {
            JsonNode? sourceValue = GetValueAtPath(source, mapping.SourceSegments);

            if (sourceValue == null)
            {
                if (mapping.DefaultValue != null)
                {
                    SetValueAtPath(target, mapping.TargetSegments, mapping.DefaultValue.DeepClone(), errors, rowIndex);
                }
                else if (mapping.Required)
                {
                    errors.Add(new MapError(rowIndex, mapping.SourceSegments.OriginalPath, mapping.TargetSegments.OriginalPath, "missing", "Required field '" + mapping.SourceSegments.OriginalPath + "' is absent."));
                }
                return;
            }

            if (sourceValue.GetValueKind() == System.Text.Json.JsonValueKind.Null)
            {
                if (mapping.Required)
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

        private static JsonNode? GetValueAtPath(JsonObject root, DataMap.PathSegments segments)
        {
            JsonNode? current = root;

            for (int i = 0; i < segments.Segments.Length; i++)
            {
                DataMap.PathSegment segment = segments.Segments[i];

                if (current == null)
                {
                    return null;
                }

                if (segment.IsArray)
                {
                    if (current is JsonArray array)
                    {
                        JsonArray resultArray = new JsonArray();

                        foreach (JsonNode? item in array)
                        {
                            if (item is JsonObject itemObject)
                            {
                                JsonNode? nestedValue = GetValueAtPath(itemObject, new DataMap.PathSegments("", segments.Segments, 0));
                                if (nestedValue != null)
                                {
                                    resultArray.Add(nestedValue.DeepClone());
                                }
                                else
                                {
                                    resultArray.Add(null);
                                }
                            }
                            else
                            {
                                return null;
                            }
                        }

                        if (i == segments.Segments.Length - 1)
                        {
                            return resultArray;
                        }

                        current = resultArray;
                    }
                    else
                    {
                        return null;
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
                            return null;
                        }
                    }
                    else
                    {
                        return null;
                    }
                }
            }

            return current;
        }

        private static JsonNode? GetValueAtPath(JsonObject root, DataMap.PathSegment[] segments)
        {
            JsonNode? current = root;

            for (int i = 0; i < segments.Length; i++)
            {
                DataMap.PathSegment segment = segments[i];

                if (current == null)
                {
                    return null;
                }

                if (segment.IsArray)
                {
                    if (current is JsonArray array)
                    {
                        JsonArray resultArray = new JsonArray();

                        foreach (JsonNode? item in array)
                        {
                            if (item is JsonObject itemObject)
                            {
                                JsonNode? nestedValue = GetValueAtPath(itemObject, new DataMap.PathSegments("", segments, 0));
                                if (nestedValue != null)
                                {
                                    resultArray.Add(nestedValue.DeepClone());
                                }
                                else
                                {
                                    resultArray.Add(null);
                                }
                            }
                            else
                            {
                                return null;
                            }
                        }

                        if (i == segments.Length - 1)
                        {
                            return resultArray;
                        }

                        current = resultArray;
                    }
                    else
                    {
                        return null;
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
                            return null;
                        }
                    }
                    else
                    {
                        return null;
                    }
                }
            }

            return current;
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
                    errors.Add(new MapError(rowIndex, segments.OriginalPath, segments.OriginalPath, "shape-mismatch", "Expected object at '" + segment.Name + "' but found " + nextNode.GetValueKind() + "."));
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
                    errors.Add(new MapError(rowIndex, segments.OriginalPath, segments.OriginalPath, "shape-mismatch", "Expected array for target '" + lastSegment.Name + "[]' but got " + (value?.GetValueKind().ToString() ?? "null") + "."));
                }
            }
            else
            {
                current[lastSegment.Name] = value;
            }
        }
    }
}