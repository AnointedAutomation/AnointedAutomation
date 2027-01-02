// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// A versioned, editable recipe definition: its identity, inputs with column mappings, parameters with
    /// bounds, and named outputs with columns. The file path is operational data and is intentionally not part of
    /// the recipe hash; input content and parameter values are covered by the plan fingerprint instead.
    /// </summary>
    public sealed class RecipeSpec
    {
        private const string ColumnsPropertyName = "columns";
        private const string MinimumVersion = "1.0.0";
        private const string OutputLabel = "The output '";

        /// <summary>
        /// Creates a recipe specification and validates it.
        /// </summary>
        /// <param name="id">The stable recipe id.</param>
        /// <param name="version">The recipe version; at least 1.0.0.</param>
        /// <param name="name">The display name.</param>
        /// <param name="description">The operator-facing description.</param>
        /// <param name="inputs">The inputs; at least one.</param>
        /// <param name="parameters">The parameters with defaults and bounds; may be empty.</param>
        /// <param name="outputs">The named outputs with columns; at least one.</param>
        /// <exception cref="ArgumentNullException">A list or entry is null.</exception>
        /// <exception cref="ArgumentException">An id or name is blank, a version is invalid, an input or output id repeats, a parameter is malformed, or an output has no columns.</exception>
        public RecipeSpec(
            string id,
            string version,
            string name,
            string description,
            IReadOnlyList<RecipeInput> inputs,
            IReadOnlyList<RecipeParameter> parameters,
            IReadOnlyList<RecipeOutput> outputs)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("The recipe id must not be empty.", nameof(id));
            }

            if (!IsValidVersion(version))
            {
                throw new ArgumentException("The recipe version must be at least " + MinimumVersion + " and use dot-separated numbers, but it is '" + version + "'.", nameof(version));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("The recipe name must not be empty.", nameof(name));
            }

            if (description == null)
            {
                throw new ArgumentNullException(nameof(description));
            }

            if (inputs == null)
            {
                throw new ArgumentNullException(nameof(inputs));
            }

            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters));
            }

            if (outputs == null)
            {
                throw new ArgumentNullException(nameof(outputs));
            }

            if (inputs.Count == 0)
            {
                throw new ArgumentException("A recipe needs at least one input.", nameof(inputs));
            }

            if (outputs.Count == 0)
            {
                throw new ArgumentException("A recipe needs at least one output.", nameof(outputs));
            }

            List<RecipeInput> inputCopy = CopyInputs(inputs);
            List<RecipeParameter> parameterCopy = CopyParameters(parameters);
            List<RecipeOutput> outputCopy = CopyOutputs(outputs);

            EnsureUniqueIds(inputCopy, parameterCopy, outputCopy);

            Id = id;
            Version = version;
            Name = name;
            Description = description;
            Inputs = inputCopy.AsReadOnly();
            Parameters = parameterCopy.AsReadOnly();
            Outputs = outputCopy.AsReadOnly();
        }

        /// <summary>Gets the operator-facing description.</summary>
        public string Description { get; }

        /// <summary>Gets the stable recipe id.</summary>
        public string Id { get; }

        /// <summary>Gets the inputs with their column mappings.</summary>
        public IReadOnlyList<RecipeInput> Inputs { get; }

        /// <summary>Gets the display name.</summary>
        public string Name { get; }

        /// <summary>Gets the named outputs with their columns.</summary>
        public IReadOnlyList<RecipeOutput> Outputs { get; }

        /// <summary>Gets the parameters with defaults and bounds.</summary>
        public IReadOnlyList<RecipeParameter> Parameters { get; }

        /// <summary>Gets the recipe version.</summary>
        public string Version { get; }

        /// <summary>
        /// Returns a stable hash over the identity, inputs, column mappings, parameters and outputs. Paths and
        /// input contents are excluded from this hash; the plan fingerprint covers contents and parameters.
        /// </summary>
        /// <returns>The uppercase SHA-256 hash.</returns>
        public string ComputeHash()
        {
            using MemoryStream stream = new MemoryStream();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = false }))
            {
                writer.WriteStartObject();
                writer.WriteString("id", Id);
                writer.WriteString("version", Version);
                writer.WriteString("name", Name);
                writer.WriteString("description", Description);
                writer.WritePropertyName("inputs");
                writer.WriteStartArray();
                for (int index = 0; index < Inputs.Count; index++)
                {
                    RecipeInput input = Inputs[index];
                    writer.WriteStartObject();
                    writer.WriteString("id", input.Id);
                    writer.WriteString("kind", input.Kind);
                    writer.WritePropertyName(ColumnsPropertyName);
                    writer.WriteStartObject();
                    string[] columns = input.Columns.Keys.ToArray();
                    Array.Sort(columns, StringComparer.Ordinal);
                    for (int columnIndex = 0; columnIndex < columns.Length; columnIndex++)
                    {
                        writer.WriteString(columns[columnIndex], input.Columns[columns[columnIndex]]);
                    }

                    writer.WriteEndObject();
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WritePropertyName("parameters");
                writer.WriteStartArray();
                for (int index = 0; index < Parameters.Count; index++)
                {
                    RecipeParameter parameter = Parameters[index];
                    writer.WriteStartObject();
                    writer.WriteString("id", parameter.Id);
                    writer.WriteString("type", parameter.Type);
                    if (parameter.Default != null)
                    {
                        writer.WriteString("default", parameter.Default);
                    }

                    if (parameter.Min != null)
                    {
                        writer.WriteString("min", parameter.Min);
                    }

                    if (parameter.Max != null)
                    {
                        writer.WriteString("max", parameter.Max);
                    }

                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WritePropertyName("outputs");
                writer.WriteStartArray();
                for (int index = 0; index < Outputs.Count; index++)
                {
                    RecipeOutput output = Outputs[index];
                    writer.WriteStartObject();
                    writer.WriteString("id", output.Id);
                    writer.WriteString("kind", output.Kind);
                    writer.WritePropertyName(ColumnsPropertyName);
                    writer.WriteStartArray();
                    for (int columnIndex = 0; columnIndex < output.Columns.Count; columnIndex++)
                    {
                        writer.WriteStringValue(output.Columns[columnIndex]);
                    }

                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            return Convert.ToHexString(SHA256.HashData(stream.ToArray()));
        }

        /// <summary>
        /// Loads a recipe from a JSON file.
        /// </summary>
        /// <param name="path">The recipe file path.</param>
        /// <returns>The validated specification.</returns>
        /// <exception cref="ArgumentException">The file cannot be read or the specification is invalid.</exception>
        public static RecipeSpec LoadFromFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The recipe path must not be empty.", nameof(path));
            }

            try
            {
                return Parse(File.ReadAllText(path));
            }
            catch (IOException exception)
            {
                LogMessage.Warning("ETL.Recipes.RecipeSpec.LoadFromFile: could not read the recipe file.", exception, ("path", path), ("exceptionType", exception.GetType().Name));
                throw new ArgumentException("The recipe file '" + path + "' cannot be read: " + exception.Message, nameof(path), exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Warning("ETL.Recipes.RecipeSpec.LoadFromFile: could not read the recipe file.", exception, ("path", path), ("exceptionType", exception.GetType().Name));
                throw new ArgumentException("The recipe file '" + path + "' cannot be read: " + exception.Message, nameof(path), exception);
            }
        }

        /// <summary>
        /// Parses a recipe from its editable JSON text.
        /// </summary>
        /// <param name="json">The recipe JSON.</param>
        /// <returns>The validated specification.</returns>
        /// <exception cref="ArgumentException">The JSON is malformed or the specification is invalid.</exception>
        public static RecipeSpec Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("The recipe JSON must not be empty.", nameof(json));
            }

            JsonNode? parsed;
            try
            {
                parsed = JsonNode.Parse(json);
            }
            catch (JsonException exception)
            {
                LogMessage.Warning("ETL.Recipes.RecipeSpec.Parse: the recipe JSON is malformed.", exception, ("exceptionType", exception.GetType().Name));
                throw new ArgumentException("The recipe JSON is malformed: " + exception.Message, nameof(json), exception);
            }

            if (parsed == null || parsed.GetValueKind() != JsonValueKind.Object)
            {
                throw new ArgumentException("The recipe JSON must be an object.", nameof(json));
            }

            JsonObject root = parsed.AsObject();
            return new RecipeSpec(
                RequireString(root, "id", nameof(json)),
                RequireString(root, "version", nameof(json)),
                RequireString(root, "name", nameof(json)),
                RequireString(root, "description", nameof(json)),
                ReadInputs(root, nameof(json)),
                ReadParameters(root, nameof(json)),
                ReadOutputs(root, nameof(json)));
        }

        /// <summary>
        /// Renders the specification as JSON with a fixed property order. Paths are included so an operator can
        /// edit a complete file; the hash excludes them.
        /// </summary>
        /// <returns>The JSON text.</returns>
        public string ToJson()
        {
            using MemoryStream stream = new MemoryStream();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();
                writer.WriteString("id", Id);
                writer.WriteString("version", Version);
                writer.WriteString("name", Name);
                writer.WriteString("description", Description);
                writer.WritePropertyName("inputs");
                writer.WriteStartArray();
                for (int index = 0; index < Inputs.Count; index++)
                {
                    WriteInput(writer, Inputs[index]);
                }

                writer.WriteEndArray();
                writer.WritePropertyName("parameters");
                writer.WriteStartArray();
                for (int index = 0; index < Parameters.Count; index++)
                {
                    WriteParameter(writer, Parameters[index]);
                }

                writer.WriteEndArray();
                writer.WritePropertyName("outputs");
                writer.WriteStartArray();
                for (int index = 0; index < Outputs.Count; index++)
                {
                    WriteOutput(writer, Outputs[index]);
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private static List<RecipeInput> CopyInputs(IReadOnlyList<RecipeInput> inputs)
        {
            List<RecipeInput> copy = new List<RecipeInput>(inputs.Count);
            for (int index = 0; index < inputs.Count; index++)
            {
                RecipeInput input = inputs[index];
                if (input == null)
                {
                    throw new ArgumentException("The input at index " + index + " is null.", nameof(inputs));
                }

                copy.Add(input);
            }

            return copy;
        }

        private static List<RecipeOutput> CopyOutputs(IReadOnlyList<RecipeOutput> outputs)
        {
            List<RecipeOutput> copy = new List<RecipeOutput>(outputs.Count);
            for (int index = 0; index < outputs.Count; index++)
            {
                RecipeOutput output = outputs[index];
                if (output == null)
                {
                    throw new ArgumentException("The output at index " + index + " is null.", nameof(outputs));
                }

                copy.Add(output);
            }

            return copy;
        }

        private static List<RecipeParameter> CopyParameters(IReadOnlyList<RecipeParameter> parameters)
        {
            List<RecipeParameter> copy = new List<RecipeParameter>(parameters.Count);
            for (int index = 0; index < parameters.Count; index++)
            {
                RecipeParameter parameter = parameters[index];
                if (parameter == null)
                {
                    throw new ArgumentException("The parameter at index " + index + " is null.", nameof(parameters));
                }

                copy.Add(parameter);
            }

            return copy;
        }

        private static void EnsureUniqueIds(
            List<RecipeInput> inputs,
            List<RecipeParameter> parameters,
            List<RecipeOutput> outputs)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < inputs.Count; index++)
            {
                if (!ids.Add(inputs[index].Id))
                {
                    throw new ArgumentException("The id '" + inputs[index].Id + "' is used more than once by inputs, parameters or outputs.", nameof(inputs));
                }
            }

            for (int index = 0; index < parameters.Count; index++)
            {
                if (!ids.Add(parameters[index].Id))
                {
                    throw new ArgumentException("The id '" + parameters[index].Id + "' is used more than once by inputs, parameters or outputs.", nameof(parameters));
                }
            }

            for (int index = 0; index < outputs.Count; index++)
            {
                if (!ids.Add(outputs[index].Id))
                {
                    throw new ArgumentException("The id '" + outputs[index].Id + "' is used more than once by inputs, parameters or outputs.", nameof(outputs));
                }
            }
        }

        private static bool IsParameterType(string type)
        {
            return string.Equals(type, "decimal", StringComparison.Ordinal)
                || string.Equals(type, "int", StringComparison.Ordinal)
                || string.Equals(type, "bool", StringComparison.Ordinal)
                || string.Equals(type, "string", StringComparison.Ordinal);
        }

        private static bool IsValidVersion(string version)
        {
            if (string.IsNullOrWhiteSpace(version))
            {
                return false;
            }

            string[] parts = version.Split('.');
            if (parts.Length < 2)
            {
                return false;
            }

            if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int major) || major < 1)
            {
                return false;
            }

            if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minor) || minor < 0)
            {
                return false;
            }

            for (int index = 2; index < parts.Length; index++)
            {
                if (!int.TryParse(parts[index], NumberStyles.None, CultureInfo.InvariantCulture, out int part) || part < 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static Dictionary<string, string> ReadColumns(JsonObject input, string parameterName)
        {
            Dictionary<string, string> columns = new Dictionary<string, string>(StringComparer.Ordinal);
            JsonNode? node = input[ColumnsPropertyName];
            if (node == null)
            {
                return columns;
            }

            if (node.GetValueKind() != JsonValueKind.Object)
            {
                JsonNode? idNode = input["id"];
                string idText = idNode == null ? "unknown" : idNode.GetValue<string>();
                throw new ArgumentException("The input '" + idText + "' columns must be an object.", parameterName);
            }

            foreach (KeyValuePair<string, JsonNode?> entry in node.AsObject())
            {
                string canonical = entry.Key;
                if (string.IsNullOrWhiteSpace(canonical))
                {
                    throw new ArgumentException("A column mapping key must not be empty.", parameterName);
                }

                string header = entry.Value!.GetValue<string>();
                if (string.IsNullOrWhiteSpace(header))
                {
                    throw new ArgumentException("The column mapping for '" + canonical + "' must not be empty.", parameterName);
                }

                columns[canonical] = header;
            }

            return columns;
        }

        private static List<RecipeInput> ReadInputs(JsonObject root, string parameterName)
        {
            List<RecipeInput> inputs = new List<RecipeInput>();
            JsonNode? node = root["inputs"];
            if (node == null || node.GetValueKind() != JsonValueKind.Array)
            {
                throw new ArgumentException("The recipe JSON needs an 'inputs' array.", parameterName);
            }

            foreach (JsonNode? item in node.AsArray())
            {
                JsonObject input = ReadObject(item, "input entry", parameterName);
                string id = RequireString(input, "id", parameterName);
                string kind = RequireString(input, "kind", parameterName);
                if (!string.Equals(kind, "csv", StringComparison.Ordinal) && !string.Equals(kind, "json", StringComparison.Ordinal))
                {
                    throw new ArgumentException("The input '" + id + "' kind must be 'csv' or 'json', but it is '" + kind + "'.", parameterName);
                }

                string path = RequireString(input, "path", parameterName);
                Dictionary<string, string> columns = ReadColumns(input, parameterName);
                inputs.Add(new RecipeInput(id, kind, path, columns));
            }

            return inputs;
        }

        private static JsonObject ReadObject(JsonNode? item, string description, string parameterName)
        {
            if (item == null || item.GetValueKind() != JsonValueKind.Object)
            {
                throw new ArgumentException("The " + description + " must be an object.", parameterName);
            }

            return item.AsObject();
        }

        private static string? ReadOptionalString(JsonObject obj, string propertyName)
        {
            JsonNode? node = obj[propertyName];
            if (node == null)
            {
                return null;
            }

            if (node.GetValueKind() != JsonValueKind.String)
            {
                throw new ArgumentException("The '" + propertyName + "' property must be a string.", propertyName);
            }

            return node.GetValue<string>();
        }

        private static List<string> ReadOutputColumns(JsonObject output, string id, string parameterName)
        {
            JsonNode? columnsNode = output[ColumnsPropertyName];
            if (columnsNode == null || columnsNode.GetValueKind() != JsonValueKind.Array)
            {
                throw new ArgumentException(OutputLabel + id + "' needs a '" + ColumnsPropertyName + "' array.", parameterName);
            }

            List<string> columns = new List<string>();
            foreach (JsonNode? column in columnsNode.AsArray())
            {
                if (column == null)
                {
                    throw new ArgumentException(OutputLabel + id + "' has a null column.", parameterName);
                }

                string name = column.GetValue<string>() ?? throw new ArgumentException(OutputLabel + id + "' has a blank column.", parameterName);
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new ArgumentException(OutputLabel + id + "' has a blank column.", parameterName);
                }

                columns.Add(name);
            }

            return columns;
        }

        private static List<RecipeOutput> ReadOutputs(JsonObject root, string parameterName)
        {
            List<RecipeOutput> outputs = new List<RecipeOutput>();
            JsonNode? node = root["outputs"];
            if (node == null || node.GetValueKind() != JsonValueKind.Array)
            {
                throw new ArgumentException("The recipe JSON needs an 'outputs' array.", parameterName);
            }

            foreach (JsonNode? item in node.AsArray())
            {
                JsonObject output = ReadObject(item, "output entry", parameterName);
                string id = RequireString(output, "id", parameterName);
                string kind = RequireString(output, "kind", parameterName);
                if (!string.Equals(kind, "csv", StringComparison.Ordinal) && !string.Equals(kind, "json", StringComparison.Ordinal))
                {
                    throw new ArgumentException(OutputLabel + id + "' kind must be 'csv' or 'json', but it is '" + kind + "'.", parameterName);
                }

                List<string> columns = ReadOutputColumns(output, id, parameterName);
                outputs.Add(new RecipeOutput(id, kind, columns));
            }

            return outputs;
        }

        private static List<RecipeParameter> ReadParameters(JsonObject root, string parameterName)
        {
            List<RecipeParameter> parameters = new List<RecipeParameter>();
            JsonNode? node = root["parameters"];
            if (node == null)
            {
                return parameters;
            }

            if (node.GetValueKind() != JsonValueKind.Array)
            {
                throw new ArgumentException("The recipe JSON 'parameters' must be an array.", parameterName);
            }

            foreach (JsonNode? item in node.AsArray())
            {
                JsonObject parameter = ReadObject(item, "parameter entry", parameterName);
                string id = RequireString(parameter, "id", parameterName);
                string type = RequireString(parameter, "type", parameterName);
                if (!IsParameterType(type))
                {
                    throw new ArgumentException("The parameter '" + id + "' type must be decimal, int, bool or string, but it is '" + type + "'.", parameterName);
                }

                parameters.Add(new RecipeParameter(
                    id,
                    type,
                    ReadOptionalString(parameter, "default"),
                    ReadOptionalString(parameter, "min"),
                    ReadOptionalString(parameter, "max")));
            }

            return parameters;
        }



        private static string RequireString(JsonObject root, string propertyName, string parameterName)
        {
            JsonNode? node = root[propertyName];
            if (node == null)
            {
                throw new ArgumentException("The recipe JSON is missing '" + propertyName + "'.", parameterName);
            }

            if (node.GetValueKind() != JsonValueKind.String)
            {
                throw new ArgumentException("The recipe JSON '" + propertyName + "' must be a string.", parameterName);
            }

            string value = node.GetValue<string>();
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("The recipe JSON '" + propertyName + "' must not be empty.", parameterName);
            }

            return value;
        }

        private static void WriteInput(Utf8JsonWriter writer, RecipeInput input)
        {
            writer.WriteStartObject();
            writer.WriteString("id", input.Id);
            writer.WriteString("kind", input.Kind);
            writer.WriteString("path", input.Path);
            writer.WritePropertyName(ColumnsPropertyName);
            writer.WriteStartObject();
            foreach (KeyValuePair<string, string> column in input.Columns.OrderBy(entry => entry.Key, StringComparer.Ordinal))
            {
                writer.WriteString(column.Key, column.Value);
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        private static void WriteOutput(Utf8JsonWriter writer, RecipeOutput output)
        {
            writer.WriteStartObject();
            writer.WriteString("id", output.Id);
            writer.WriteString("kind", output.Kind);
            writer.WritePropertyName(ColumnsPropertyName);
            writer.WriteStartArray();
            for (int index = 0; index < output.Columns.Count; index++)
            {
                writer.WriteStringValue(output.Columns[index]);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        private static void WriteParameter(Utf8JsonWriter writer, RecipeParameter parameter)
        {
            writer.WriteStartObject();
            writer.WriteString("id", parameter.Id);
            writer.WriteString("type", parameter.Type);
            if (parameter.Default != null)
            {
                writer.WriteString("default", parameter.Default);
            }

            if (parameter.Min != null)
            {
                writer.WriteString("min", parameter.Min);
            }

            if (parameter.Max != null)
            {
                writer.WriteString("max", parameter.Max);
            }

            writer.WriteEndObject();
        }
    }

    /// <summary>
    /// One named input of a recipe, its kind, its operational path and the canonical-name to file-header mapping.
    /// </summary>
    public sealed class RecipeInput
    {
        /// <summary>
        /// Creates an input.
        /// </summary>
        /// <param name="id">The stable input id.</param>
        /// <param name="kind">The kind: csv or json.</param>
        /// <param name="path">The operational file path.</param>
        /// <param name="columns">The canonical-name to file-header mapping; empty means the same names.</param>
        /// <exception cref="ArgumentException">An id, kind, path or column header is invalid.</exception>
        public RecipeInput(string id, string kind, string path, IReadOnlyDictionary<string, string> columns)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("The input id must not be empty.", nameof(id));
            }

            if (!string.Equals(kind, "csv", StringComparison.Ordinal) && !string.Equals(kind, "json", StringComparison.Ordinal))
            {
                throw new ArgumentException("The input kind must be 'csv' or 'json', but it is '" + kind + "'.", nameof(kind));
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The input path must not be empty.", nameof(path));
            }

            if (columns == null)
            {
                throw new ArgumentNullException(nameof(columns));
            }

            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> entry in columns)
            {
                if (string.IsNullOrWhiteSpace(entry.Key))
                {
                    throw new ArgumentException("A canonical column name must not be empty.", nameof(columns));
                }

                if (string.IsNullOrWhiteSpace(entry.Value))
                {
                    throw new ArgumentException("The file header for '" + entry.Key + "' must not be empty.", nameof(columns));
                }

                copy[entry.Key] = entry.Value;
            }

            Id = id;
            Kind = kind;
            Path = path;
            Columns = new ReadOnlyDictionary<string, string>(copy);
        }

        /// <summary>Gets the canonical-name to file-header mapping.</summary>
        public IReadOnlyDictionary<string, string> Columns { get; }

        /// <summary>Gets the stable input id.</summary>
        public string Id { get; }

        /// <summary>Gets the input kind: csv or json.</summary>
        public string Kind { get; }

        /// <summary>Gets the operational file path.</summary>
        public string Path { get; }
    }

    /// <summary>
    /// One typed parameter with an optional default and inclusive bounds. Values are held as invariant strings so
    /// the spec is portable and the fingerprint is culture-independent.
    /// </summary>
    public sealed class RecipeParameter
    {
        private const string ParameterLabel = "The parameter '";

        /// <summary>
        /// Creates a parameter.
        /// </summary>
        /// <param name="id">The stable parameter id.</param>
        /// <param name="type">The type: decimal, int, bool or string.</param>
        /// <param name="defaultValue">The optional default; a missing default must be supplied by the caller.</param>
        /// <param name="min">The optional inclusive minimum as a string in the parameter type.</param>
        /// <param name="max">The optional inclusive maximum as a string in the parameter type.</param>
        /// <exception cref="ArgumentException">The id, type, bound or default is malformed.</exception>
        public RecipeParameter(string id, string type, string? defaultValue, string? min, string? max)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("The parameter id must not be empty.", nameof(id));
            }

            if (!string.Equals(type, "decimal", StringComparison.Ordinal) && !string.Equals(type, "int", StringComparison.Ordinal) && !string.Equals(type, "bool", StringComparison.Ordinal) && !string.Equals(type, "string", StringComparison.Ordinal))
            {
                throw new ArgumentException("The parameter type must be decimal, int, bool or string, but it is '" + type + "'.", nameof(type));
            }

            if (min != null && max != null)
            {
                ValidateBoundsOrder(id, type, min, max);
            }

            if (defaultValue != null)
            {
                ValidateValue(id, type, defaultValue, min, max);
            }

            Id = id;
            Type = type;
            Default = defaultValue;
            Min = min;
            Max = max;
        }

        /// <summary>Gets the optional default value, or null when the caller must supply it.</summary>
        public string? Default { get; }

        /// <summary>Gets the stable parameter id.</summary>
        public string Id { get; }

        /// <summary>Gets the optional inclusive maximum, or null.</summary>
        public string? Max { get; }

        /// <summary>Gets the optional inclusive minimum, or null.</summary>
        public string? Min { get; }

        /// <summary>Gets the parameter type.</summary>
        public string Type { get; }

        /// <summary>
        /// Validates one value in its declared type against the bounds.
        /// </summary>
        /// <param name="id">The parameter id, used in messages.</param>
        /// <param name="type">The parameter type.</param>
        /// <param name="value">The value to validate.</param>
        /// <param name="min">The optional inclusive minimum.</param>
        /// <param name="max">The optional inclusive maximum.</param>
        /// <exception cref="ArgumentException">The value or a bound is malformed or out of range.</exception>
        public static void ValidateValue(string id, string type, string value, string? min, string? max)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(ParameterLabel + id + "' value must not be empty.", id);
            }

            switch (type)
            {
                case "decimal":
                    CheckBound(id, ParseDecimalValue(id, value), min, max);
                    return;
                case "int":
                    CheckBound(id, ParseIntValue(id, value), min, max);
                    return;
                case "bool":
                    CheckBound(id, ParseBoolValue(id, value), min, max);
                    return;
                default:
                    if (min != null || max != null)
                    {
                        throw new ArgumentException("The string parameter '" + id + "' cannot have numeric bounds.", id);
                    }

                    return;
            }
        }

        private static string BoundsMessage(string id, string value, string? min, string? max)
        {
            string minimum = min == null ? "no minimum" : min;
            string maximum = max == null ? "no maximum" : max;
            return ParameterLabel + id + "' value " + value + " is outside the inclusive bounds [" + minimum + ", " + maximum + "].";
        }

        private static void CheckBoolBound(string id, bool value, string? bound, bool isMinimum)
        {
            if (bound == null)
            {
                return;
            }

            if (!bool.TryParse(bound, out bool parsed))
            {
                throw new ArgumentException("The " + (isMinimum ? "minimum" : "maximum") + " for parameter '" + id + "' is not a bool: '" + bound + "'.", id);
            }

            bool violates;
            if (isMinimum)
            {
                violates = parsed && !value;
            }
            else
            {
                violates = !parsed && value;
            }

            if (violates)
            {
                throw new ArgumentException(BoundsMessage(id, value.ToString(CultureInfo.InvariantCulture), isMinimum ? bound : null, isMinimum ? null : bound), id);
            }
        }

        private static void CheckBound(string id, decimal value, string? min, string? max)
        {
            decimal minimum = ParseLowerBound(id, min);
            decimal maximum = ParseUpperBound(id, max);
            if (value < minimum || value > maximum)
            {
                throw new ArgumentException(BoundsMessage(id, value.ToString(CultureInfo.InvariantCulture), min, max), id);
            }
        }

        private static void CheckBound(string id, int value, string? min, string? max)
        {
            if (min != null && !int.TryParse(min, NumberStyles.Integer, CultureInfo.InvariantCulture, out int _))
            {
                throw new ArgumentException("The minimum for parameter '" + id + "' is not an int: '" + min + "'.", id);
            }

            if (max != null && !int.TryParse(max, NumberStyles.Integer, CultureInfo.InvariantCulture, out int _))
            {
                throw new ArgumentException("The maximum for parameter '" + id + "' is not an int: '" + max + "'.", id);
            }

            if (value < MinimumOrDefaultInt(min) || value > MaximumOrDefaultInt(max))
            {
                throw new ArgumentException(BoundsMessage(id, value.ToString(CultureInfo.InvariantCulture), min, max), id);
            }
        }

        private static void CheckBound(string id, bool value, string? min, string? max)
        {
            CheckBoolBound(id, value, min, true);
            CheckBoolBound(id, value, max, false);
        }

        private static int MaximumOrDefaultInt(string? max)
        {
            return max != null && int.TryParse(max, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : int.MaxValue;
        }

        private static int MinimumOrDefaultInt(string? min)
        {
            return min != null && int.TryParse(min, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : int.MinValue;
        }

        private static bool ParseBoolBound(string id, string value, string bound)
        {
            if (!bool.TryParse(value, out bool parsed))
            {
                throw new ArgumentException("The " + bound + " for parameter '" + id + "' is not a bool: '" + value + "'.", id);
            }

            return parsed;
        }

        private static bool ParseBoolValue(string id, string value)
        {
            if (!bool.TryParse(value, out bool parsed))
            {
                throw new ArgumentException(ParameterLabel + id + "' value '" + value + "' is not a bool.", id);
            }

            return parsed;
        }

        private static decimal ParseDecimalValue(string id, string value)
        {
            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
            {
                throw new ArgumentException(ParameterLabel + id + "' value '" + value + "' is not a decimal.", id);
            }

            return parsed;
        }

        private static int ParseIntBound(string id, string value, string bound)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                throw new ArgumentException("The " + bound + " for parameter '" + id + "' is not an int: '" + value + "'.", id);
            }

            return parsed;
        }

        private static int ParseIntValue(string id, string value)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                throw new ArgumentException(ParameterLabel + id + "' value '" + value + "' is not an int.", id);
            }

            return parsed;
        }

        private static decimal ParseLowerBound(string id, string? min)
        {
            if (min == null)
            {
                return decimal.MinValue;
            }

            if (!decimal.TryParse(min, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
            {
                throw new ArgumentException("The minimum for parameter '" + id + "' is not a decimal: '" + min + "'.", id);
            }

            return parsed;
        }

        private static decimal ParseUpperBound(string id, string? max)
        {
            if (max == null)
            {
                return decimal.MaxValue;
            }

            if (!decimal.TryParse(max, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
            {
                throw new ArgumentException("The maximum for parameter '" + id + "' is not a decimal: '" + max + "'.", id);
            }

            return parsed;
        }

        private static void ValidateBoundsOrder(string id, string type, string min, string max)
        {
            if (string.Equals(type, "decimal", StringComparison.Ordinal))
            {
                decimal decimalMinimum = ParseLowerBound(id, min);
                decimal decimalMaximum = ParseUpperBound(id, max);
                if (decimalMinimum > decimalMaximum)
                {
                    throw new ArgumentException("The minimum cannot be greater than the maximum for parameter '" + id + "'.", nameof(min));
                }

                return;
            }

            if (string.Equals(type, "int", StringComparison.Ordinal))
            {
                int intMinimum = ParseIntBound(id, min, "minimum");
                int intMaximum = ParseIntBound(id, max, "maximum");
                if (intMinimum > intMaximum)
                {
                    throw new ArgumentException("The minimum cannot be greater than the maximum for parameter '" + id + "'.", nameof(min));
                }

                return;
            }

            if (string.Equals(type, "string", StringComparison.Ordinal))
            {
                throw new ArgumentException("The string parameter '" + id + "' cannot have numeric bounds.", nameof(min));
            }

            bool boolMinimum = ParseBoolBound(id, min, "minimum");
            bool boolMaximum = ParseBoolBound(id, max, "maximum");
            if (boolMinimum && !boolMaximum)
            {
                throw new ArgumentException("The minimum cannot be greater than the maximum for parameter '" + id + "'.", nameof(min));
            }
        }
    }

    /// <summary>
    /// One named output of a recipe, its kind and the columns of its rows.
    /// </summary>
    public sealed class RecipeOutput
    {
        /// <summary>
        /// Creates an output.
        /// </summary>
        /// <param name="id">The stable output id.</param>
        /// <param name="kind">The kind: csv or json.</param>
        /// <param name="columns">The output columns, in order; at least one and unique.</param>
        /// <exception cref="ArgumentException">An id, kind or column is invalid, or columns repeat.</exception>
        public RecipeOutput(string id, string kind, IReadOnlyList<string> columns)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("The output id must not be empty.", nameof(id));
            }

            if (!string.Equals(kind, "csv", StringComparison.Ordinal) && !string.Equals(kind, "json", StringComparison.Ordinal))
            {
                throw new ArgumentException("The output kind must be 'csv' or 'json', but it is '" + kind + "'.", nameof(kind));
            }

            if (columns == null)
            {
                throw new ArgumentNullException(nameof(columns));
            }

            List<string> copy = new List<string>(columns.Count);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < columns.Count; index++)
            {
                string column = columns[index];
                if (string.IsNullOrWhiteSpace(column))
                {
                    throw new ArgumentException("The output '" + id + "' has a blank column.", nameof(columns));
                }

                if (!seen.Add(column))
                {
                    throw new ArgumentException("The output '" + id + "' repeats the column '" + column + "'.", nameof(columns));
                }

                copy.Add(column);
            }

            if (copy.Count == 0)
            {
                throw new ArgumentException("The output '" + id + "' needs at least one column.", nameof(columns));
            }

            Id = id;
            Kind = kind;
            Columns = copy.AsReadOnly();
        }

        /// <summary>Gets the columns in order.</summary>
        public IReadOnlyList<string> Columns { get; }

        /// <summary>Gets the stable output id.</summary>
        public string Id { get; }

        /// <summary>Gets the output kind: csv or json.</summary>
        public string Kind { get; }
    }
}
