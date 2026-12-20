// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace AnointedAutomation.DataMapper
{
    /// <summary>
    /// Represents an error that occurred during mapping.
    /// </summary>
    public sealed class MapError
    {
        private readonly int? _row;
        private readonly string _code;
        private readonly string _message;
        private readonly string _sourcePath;
        private readonly string _targetPath;

        /// <summary>
        /// Initializes a new instance of the <see cref="MapError"/> class.
        /// </summary>
        /// <param name="row">The 0-based row index for batch operations, or null for single record mapping.</param>
        /// <param name="sourcePath">The source path that caused the error.</param>
        /// <param name="targetPath">The target path that was being written.</param>
        /// <param name="code">The error code: missing, null-required, conversion-failed, or shape-mismatch.</param>
        /// <param name="message">A human-readable error message.</param>
        /// <exception cref="ArgumentNullException"><paramref name="sourcePath"/>, <paramref name="targetPath"/>, <paramref name="code"/>, or <paramref name="message"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="code"/> is not one of the valid error codes.</exception>
        public MapError(int? row, string sourcePath, string targetPath, string code, string message)
        {
            if (sourcePath == null)
            {
                throw new ArgumentNullException(nameof(sourcePath));
            }

            if (targetPath == null)
            {
                throw new ArgumentNullException(nameof(targetPath));
            }

            if (code == null)
            {
                throw new ArgumentNullException(nameof(code));
            }

            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            string[] validCodes = { "missing", "null-required", "conversion-failed", "shape-mismatch" };
            bool valid = false;
            for (int i = 0; i < validCodes.Length; i++)
            {
                if (string.Equals(code, validCodes[i], StringComparison.Ordinal))
                {
                    valid = true;
                    break;
                }
            }

            if (!valid)
            {
                throw new ArgumentException("Invalid error code: '" + code + "'. Must be one of: missing, null-required, conversion-failed, shape-mismatch.", nameof(code));
            }

            _row = row;
            _sourcePath = sourcePath;
            _targetPath = targetPath;
            _code = code;
            _message = message;
        }

        /// <summary>
        /// Gets the error code: missing, null-required, conversion-failed, or shape-mismatch.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Code
        {
            get { return _code; }
        }

        /// <summary>
        /// Gets a human-readable error message.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Message
        {
            get { return _message; }
        }

        /// <summary>
        /// Gets the 0-based row index for batch operations, or null for single record mapping.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int? Row
        {
            get { return _row; }
        }

        /// <summary>
        /// Gets the source path that caused the error.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string SourcePath
        {
            get { return _sourcePath; }
        }

        /// <summary>
        /// Gets the target path that was being written.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string TargetPath
        {
            get { return _targetPath; }
        }
    }
}