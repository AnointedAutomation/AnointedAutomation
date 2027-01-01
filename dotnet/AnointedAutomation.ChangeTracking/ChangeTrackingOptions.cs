// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.ChangeTracking
{
    /// <summary>
    /// Options for change tracking: the serializer options, the collection key map and the clock.
    /// </summary>
    public sealed class ChangeTrackingOptions
    {
        /// <summary>
        /// Creates the options.
        /// </summary>
        /// <param name="serializerOptions">The JSON serializer options used for snapshots. The tracker copies them and sets <c>MaxDepth</c> to 64 and <c>ReferenceHandler</c> to null on the copy.</param>
        /// <param name="collectionKeys">Maps a JSON Pointer pattern of a collection (array indexes written as <c>*</c>) to its key property name. Pass an empty dictionary for none.</param>
        /// <param name="timeProvider">The clock used to stamp each change set.</param>
        /// <exception cref="ArgumentNullException"><paramref name="serializerOptions"/>, <paramref name="collectionKeys"/> or <paramref name="timeProvider"/> is null.</exception>
        public ChangeTrackingOptions(
            JsonSerializerOptions serializerOptions,
            IReadOnlyDictionary<string, string> collectionKeys,
            TimeProvider timeProvider)
        {
            if (serializerOptions == null)
            {
                throw new ArgumentNullException(nameof(serializerOptions));
            }

            if (collectionKeys == null)
            {
                throw new ArgumentNullException(nameof(collectionKeys));
            }

            if (timeProvider == null)
            {
                throw new ArgumentNullException(nameof(timeProvider));
            }

            SerializerOptions = serializerOptions;
            CollectionKeys = new Dictionary<string, string>(collectionKeys, StringComparer.Ordinal);
            TimeProvider = timeProvider;
        }

        /// <summary>Gets the map from JSON Pointer patterns to collection key property names.</summary>
        public IReadOnlyDictionary<string, string> CollectionKeys { get; }

        /// <summary>Gets the JSON serializer options used for snapshots.</summary>
        public JsonSerializerOptions SerializerOptions { get; }

        /// <summary>Gets the clock used to stamp each change set.</summary>
        public TimeProvider TimeProvider { get; }
    }
}
