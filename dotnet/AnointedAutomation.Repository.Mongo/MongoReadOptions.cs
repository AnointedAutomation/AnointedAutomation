// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DriverWriteConcern = MongoDB.Driver.WriteConcern;

namespace AnointedAutomation.Repository.Mongo
{

    /// <summary>
    /// Immutable read settings for a <see cref="MongoHelper"/>. Separate from durability: a read preference picks which
    /// member serves reads and says nothing about how safely writes are stored.
    /// </summary>
    public sealed class MongoReadOptions
    {
        /// <summary>Creates read options.</summary>
        /// <param name="readPreference">The read preference applied to every collection handle.</param>
        /// <exception cref="ArgumentNullException"><paramref name="readPreference"/> is null.</exception>
        public MongoReadOptions(ReadPreference readPreference)
        {
            if (readPreference == null)
            {
                throw new ArgumentNullException(nameof(readPreference));
            }
            ReadPreference = readPreference;
        }

        /// <summary>The read preference.</summary>
        public ReadPreference ReadPreference { get; }
    }
}
