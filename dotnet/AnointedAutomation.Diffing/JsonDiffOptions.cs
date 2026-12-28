// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Diffing
{
    /// <summary>
    /// Options for a JSON diff, mapping JSON Pointer patterns to array key properties.
    /// </summary>
    public sealed class JsonDiffOptions
    {
        /// <summary>
        /// Creates the options.
        /// </summary>
        /// <param name="arrayKeysByPointer">Maps a JSON Pointer pattern (array indexes written as <c>*</c>) to the key
        /// property used to compare arrays at that pointer.</param>
        /// <exception cref="ArgumentNullException"><paramref name="arrayKeysByPointer"/> is null.</exception>
        public JsonDiffOptions(IReadOnlyDictionary<string, string> arrayKeysByPointer)
        {
            ArrayKeysByPointer = arrayKeysByPointer ?? throw new ArgumentNullException(nameof(arrayKeysByPointer));
        }

        /// <summary>Maps a JSON Pointer pattern to the array key property used at that pointer.</summary>
        public IReadOnlyDictionary<string, string> ArrayKeysByPointer { get; }
    }
}
