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
    /// An immutable write durability policy: a write concern mode plus an optional journal flag.
    /// </summary>
    public sealed class MongoDurabilityPolicy
    {
        /// <summary>No override at all: today's behavior.</summary>
        public static readonly MongoDurabilityPolicy Default = new MongoDurabilityPolicy(MongoWriteConcernMode.Default, null);

        /// <summary>The stricter policy meant for money collections: majority acknowledged and journaled.</summary>
        public static readonly MongoDurabilityPolicy MoneyWrites = new MongoDurabilityPolicy(MongoWriteConcernMode.Majority, true);

        /// <summary>Creates a policy.</summary>
        /// <param name="writeConcern">The write concern mode.</param>
        /// <param name="journal">True or false to set <c>j</c>; null keeps the server default.</param>
        /// <exception cref="ArgumentOutOfRangeException">The mode is not a defined value.</exception>
        public MongoDurabilityPolicy(MongoWriteConcernMode writeConcern, bool? journal)
        {
            if (!Enum.IsDefined(typeof(MongoWriteConcernMode), writeConcern))
            {
                throw new ArgumentOutOfRangeException(nameof(writeConcern), writeConcern, "Unknown write concern mode.");
            }
            WriteConcern = writeConcern;
            Journal = journal;
        }

        /// <summary>True when this policy changes nothing.</summary>
        public bool IsDefault => WriteConcern == MongoWriteConcernMode.Default && !Journal.HasValue;

        /// <summary>The journal flag; null keeps the server default.</summary>
        public bool? Journal { get; }

        /// <summary>The write concern mode.</summary>
        public MongoWriteConcernMode WriteConcern { get; }

        /// <summary>Applies the policy on top of <paramref name="current"/>, keeping what the policy leaves unset (such as wtimeout).</summary>
        /// <param name="current">The write concern the collection has now.</param>
        /// <returns>The resulting write concern.</returns>
        internal DriverWriteConcern ApplyTo(DriverWriteConcern current)
        {
            if (current == null)
            {
                throw new ArgumentNullException(nameof(current));
            }
            DriverWriteConcern result = current;
            if (WriteConcern == MongoWriteConcernMode.W1)
            {
                result = result.With(w: new DriverWriteConcern.WCount(1));
            }
            else if (WriteConcern == MongoWriteConcernMode.Majority)
            {
                result = result.With(w: DriverWriteConcern.WMode.Majority);
            }
            if (Journal.HasValue)
            {
                result = result.With(journal: Journal);
            }
            return result;
        }
    }
}
