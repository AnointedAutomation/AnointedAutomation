// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json.Nodes;

namespace AnointedAutomation.DataMapper
{
    /// <summary>
    /// Immutable field mapping from a source path to a target path, with optional required flag, default value, and converter.
    /// </summary>
    public sealed class FieldMapping
    {
        private readonly bool _required;
        private readonly IValueConverter? _converter;
        private readonly JsonNode? _defaultValue;
        private readonly string _sourcePath;
        private readonly string _targetPath;

        /// <summary>Creates a field mapping.</summary>
        /// <param name="sourcePath">The dotted path the value is read from.</param>
        /// <param name="targetPath">The dotted path the value is written to.</param>
        /// <param name="isRequired">Whether an absent source value is an error.</param>
        /// <param name="defaultValue">The value written when the source is absent, or null for none.</param>
        /// <param name="converter">The converter applied to the value, or null to copy it unchanged.</param>
        [System.Text.Json.Serialization.JsonConstructor]
        public FieldMapping(string sourcePath, string targetPath, bool isRequired, JsonNode? defaultValue, IValueConverter? converter)
        {
            _sourcePath = sourcePath;
            _targetPath = targetPath;
            _required = isRequired;
            _defaultValue = defaultValue;
            _converter = converter;
        }

        /// <summary>
        /// Gets the converter to apply to the source value, or null if no converter was declared.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IValueConverter? Converter
        {
            get { return _converter; }
        }

        /// <summary>
        /// Gets the default value to use when the source value is absent, or null if no default was declared.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public JsonNode? DefaultValue
        {
            get { return _defaultValue; }
        }

        /// <summary>
        /// Gets a value indicating whether the field is required.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool IsRequired
        {
            get { return _required; }
        }

        /// <summary>
        /// Gets the source JSON path.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string SourcePath
        {
            get { return _sourcePath; }
        }

        /// <summary>
        /// Gets the target JSON path.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string TargetPath
        {
            get { return _targetPath; }
        }

        /// <summary>
        /// Creates a new field mapping from the given source path to the given target path.
        /// </summary>
        /// <param name="sourcePath">The source JSON path (dot segments, [] after a segment maps each array element).</param>
        /// <param name="targetPath">The target JSON path (dot segments, [] after a segment maps each array element).</param>
        /// <returns>A new <see cref="FieldMapping"/> instance.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="sourcePath"/> or <paramref name="targetPath"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="sourcePath"/> or <paramref name="targetPath"/> is empty or whitespace.</exception>
        public static FieldMapping Create(string sourcePath, string targetPath)
        {
            if (sourcePath == null)
            {
                throw new ArgumentNullException(nameof(sourcePath));
            }

            if (targetPath == null)
            {
                throw new ArgumentNullException(nameof(targetPath));
            }

            if (string.IsNullOrWhiteSpace(sourcePath))
            {
                throw new ArgumentException("The source path must not be empty or whitespace.", nameof(sourcePath));
            }

            if (string.IsNullOrWhiteSpace(targetPath))
            {
                throw new ArgumentException("The target path must not be empty or whitespace.", nameof(targetPath));
            }

            return new FieldMapping(sourcePath, targetPath, false, null, null);
        }

        /// <summary>
        /// Returns a new <see cref="FieldMapping"/> with the required flag set to true.
        /// </summary>
        /// <returns>A new <see cref="FieldMapping"/> instance with <see cref="IsRequired"/> set to true.</returns>
        public FieldMapping Required()
        {
            return new FieldMapping(_sourcePath, _targetPath, true, _defaultValue, _converter);
        }

        /// <summary>
        /// Returns a new <see cref="FieldMapping"/> with the specified value converter.
        /// </summary>
        /// <param name="converter">The converter to apply to the source value.</param>
        /// <returns>A new <see cref="FieldMapping"/> instance with the converter set.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="converter"/> is null.</exception>
        public FieldMapping WithConverter(IValueConverter converter)
        {
            if (converter == null)
            {
                throw new ArgumentNullException(nameof(converter));
            }

            return new FieldMapping(_sourcePath, _targetPath, _required, _defaultValue, converter);
        }

        /// <summary>
        /// Returns a new <see cref="FieldMapping"/> with the specified default value.
        /// </summary>
        /// <param name="value">The default value to use when the source value is absent.</param>
        /// <returns>A new <see cref="FieldMapping"/> instance with the default value set.</returns>
        public FieldMapping WithDefault(JsonNode? value)
        {
            return new FieldMapping(_sourcePath, _targetPath, _required, value, _converter);
        }
    }
}