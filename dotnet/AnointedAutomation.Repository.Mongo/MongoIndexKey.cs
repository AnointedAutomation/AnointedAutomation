// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// One field of an index and its direction.
    /// </summary>
    public sealed class MongoIndexKey
    {
        /// <summary>
        /// Initializes an index key.
        /// </summary>
        /// <param name="field">The BSON field name to index.</param>
        /// <param name="descending">True to index descending; false for ascending.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="field"/> is null or whitespace.</exception>
        public MongoIndexKey(string field, bool descending = false)
        {
            if (string.IsNullOrWhiteSpace(field))
            {
                throw new ArgumentException("Index field name is required.", nameof(field));
            }
            Field = field;
            Descending = descending;
        }

        /// <summary>
        /// Gets whether the field is indexed descending (true) or ascending (false).
        /// </summary>
        public bool Descending { get; }

        /// <summary>
        /// Gets the BSON field name to index.
        /// </summary>
        public string Field { get; }
    }
}
