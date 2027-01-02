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
    /// Immutable durability settings for a <see cref="MongoHelper"/>: a write concern, a journal flag, a transaction
    /// mode, and per-collection policy overrides (for example <see cref="MongoDurabilityPolicy.MoneyWrites"/> on money
    /// collections). <see cref="Default"/> changes nothing.
    /// </summary>
    public sealed class MongoDurabilityOptions
    {
        /// <summary>No overrides: the helper behaves exactly as it does without options.</summary>
        public static readonly MongoDurabilityOptions Default =
            new MongoDurabilityOptions(MongoWriteConcernMode.Default, null, MongoTransactionMode.Off);

        private readonly Dictionary<string, MongoDurabilityPolicy> _collections;

        /// <summary>Creates options.</summary>
        /// <param name="writeConcern">The write concern for every collection without an override.</param>
        /// <param name="journal">The journal flag; null keeps the server default.</param>
        /// <param name="transactions">The transaction mode.</param>
        /// <exception cref="ArgumentOutOfRangeException">A mode is not a defined value.</exception>
        public MongoDurabilityOptions(MongoWriteConcernMode writeConcern, bool? journal, MongoTransactionMode transactions)
            : this(new MongoDurabilityPolicy(writeConcern, journal), ValidTransactions(transactions),
                new Dictionary<string, MongoDurabilityPolicy>(StringComparer.Ordinal))
        {
        }

        private MongoDurabilityOptions(MongoDurabilityPolicy global, MongoTransactionMode transactions, Dictionary<string, MongoDurabilityPolicy> collections)
        {
            Global = global;
            Transactions = transactions;
            _collections = collections;
        }

        /// <summary>The per-collection overrides, keyed by exact (ordinal) collection name.</summary>
        public IReadOnlyDictionary<string, MongoDurabilityPolicy> CollectionPolicies =>
            new ReadOnlyDictionary<string, MongoDurabilityPolicy>(_collections);

        /// <summary>The policy for collections without an override.</summary>
        public MongoDurabilityPolicy Global { get; }

        /// <summary>True when nothing is overridden anywhere.</summary>
        public bool IsDefault => Global.IsDefault && Transactions == MongoTransactionMode.Off && _collections.Count == 0;

        /// <summary>The journal flag for collections without an override.</summary>
        public bool? Journal => Global.Journal;

        /// <summary>The transaction mode.</summary>
        public MongoTransactionMode Transactions { get; }

        /// <summary>The write concern for collections without an override.</summary>
        public MongoWriteConcernMode WriteConcern => Global.WriteConcern;

        /// <summary>True when the topology must be checked before use (transactions on, or majority anywhere).</summary>
        internal bool NeedsTopology => Transactions != MongoTransactionMode.Off || UsesMajority;

        /// <summary>
        /// The strictest policy configured anywhere (global or any collection override): Majority over W1 over Default,
        /// and journal true when any policy sets it (false only when one sets false and none sets true). A transaction
        /// commits with one write concern for every collection it touches, so it must honor the strictest one.
        /// </summary>
        internal MongoDurabilityPolicy StrictestPolicy
        {
            get
            {
                MongoWriteConcernMode mode = Global.WriteConcern;
                bool? journal = Global.Journal;
                foreach (MongoDurabilityPolicy policy in _collections.Values)
                {
                    if ((int)policy.WriteConcern > (int)mode)
                    {
                        mode = policy.WriteConcern;
                    }
                    if (policy.Journal == true || (policy.Journal == false && !journal.HasValue))
                    {
                        journal = policy.Journal;
                    }
                }
                return new MongoDurabilityPolicy(mode, journal);
            }
        }

        /// <summary>True when any policy asks for majority acknowledgement.</summary>
        internal bool UsesMajority
        {
            get
            {
                if (Global.WriteConcern == MongoWriteConcernMode.Majority)
                {
                    return true;
                }
                foreach (MongoDurabilityPolicy policy in _collections.Values)
                {
                    if (policy.WriteConcern == MongoWriteConcernMode.Majority)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>Returns new options where the named collections use <paramref name="policy"/> instead of the global one.</summary>
        /// <param name="collectionNames">Exact collection names (ordinal match).</param>
        /// <param name="policy">The policy, for example <see cref="MongoDurabilityPolicy.MoneyWrites"/>.</param>
        /// <returns>A new options instance; this one is unchanged.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">A name is null or blank.</exception>
        public MongoDurabilityOptions ForCollections(IEnumerable<string> collectionNames, MongoDurabilityPolicy policy)
        {
            if (collectionNames == null)
            {
                throw new ArgumentNullException(nameof(collectionNames));
            }
            if (policy == null)
            {
                throw new ArgumentNullException(nameof(policy));
            }
            Dictionary<string, MongoDurabilityPolicy> copy = new Dictionary<string, MongoDurabilityPolicy>(_collections, StringComparer.Ordinal);
            foreach (string name in collectionNames)
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new ArgumentException("Collection names must not be null or blank.", nameof(collectionNames));
                }
                copy[name] = policy;
            }
            return new MongoDurabilityOptions(Global, Transactions, copy);
        }

        /// <summary>The policy that applies to <paramref name="collectionName"/>.</summary>
        /// <param name="collectionName">The collection name.</param>
        /// <returns>The override when one is set, else <see cref="Global"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="collectionName"/> is null.</exception>
        public MongoDurabilityPolicy PolicyFor(string collectionName)
        {
            if (collectionName == null)
            {
                throw new ArgumentNullException(nameof(collectionName));
            }
            if (_collections.TryGetValue(collectionName, out MongoDurabilityPolicy? policy))
            {
                return policy;
            }
            return Global;
        }

        private static MongoTransactionMode ValidTransactions(MongoTransactionMode transactions)
        {
            if (!Enum.IsDefined(typeof(MongoTransactionMode), transactions))
            {
                throw new ArgumentOutOfRangeException(nameof(transactions), transactions, "Unknown transaction mode.");
            }
            return transactions;
        }
    }
}
