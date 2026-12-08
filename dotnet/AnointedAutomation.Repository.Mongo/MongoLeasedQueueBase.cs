// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// The primitives of a leased work queue kept in one collection: an atomic find-and-modify claim of a job that is
    /// queued or running with an expired lease (stamping status and lease), a batch claim, clearing the lease when a job
    /// finishes, and a reclaim of in-flight jobs whose lease lapsed. Each queue keeps its own status vocabulary,
    /// ordering, extra fields and filters by composing these pieces. Every call goes through <see cref="IMongoHelper"/>,
    /// so it runs through whatever gateway or durability policy that helper applies.
    /// </summary>
    /// <typeparam name="TJob">The job document type.</typeparam>
    /// <typeparam name="TStatus">The status type (an enum or a string).</typeparam>
    public abstract class MongoLeasedQueueBase<TJob, TStatus> where TJob : class
    {
        /// <summary>Creates the queue over a collection.</summary>
        /// <param name="mongo">The helper every call goes through.</param>
        /// <param name="collectionName">The collection holding the jobs.</param>
        protected MongoLeasedQueueBase(IMongoHelper mongo, string collectionName)
        {
            ArgumentNullException.ThrowIfNull(mongo);
            ArgumentException.ThrowIfNullOrWhiteSpace(collectionName);
            Mongo = mongo;
            CollectionName = collectionName;
        }

        /// <summary>The helper every call goes through.</summary>
        protected IMongoHelper Mongo { get; }

        /// <summary>The collection holding the jobs.</summary>
        protected string CollectionName { get; }

        /// <summary>The status field.</summary>
        protected abstract Expression<Func<TJob, TStatus>> StatusField { get; }

        /// <summary>The lease expiry field; null or in the past means the lease is free.</summary>
        protected abstract Expression<Func<TJob, DateTime?>> LeaseField { get; }

        /// <summary>The attempt counter field.</summary>
        protected abstract Expression<Func<TJob, int>> AttemptsField { get; }

        /// <summary>A filter matching a lease that is unset or expired at <paramref name="now"/>.</summary>
        /// <param name="now">The reference time.</param>
        /// <returns>The filter.</returns>
        protected FilterDefinition<TJob> LeaseLapsed(DateTime now)
        {
            FilterDefinitionBuilder<TJob> f = Builders<TJob>.Filter;
            return f.Or(f.Lt(LeaseField, (DateTime?)now), f.Eq(LeaseField, (DateTime?)null));
        }

        /// <summary>A filter matching a queued job, or a running one whose lease lapsed.</summary>
        /// <param name="queued">The queued status.</param>
        /// <param name="running">The running status.</param>
        /// <param name="now">The reference time.</param>
        /// <returns>The filter.</returns>
        protected FilterDefinition<TJob> QueuedOrLeaseExpired(TStatus queued, TStatus running, DateTime now)
        {
            FilterDefinitionBuilder<TJob> f = Builders<TJob>.Filter;
            return f.Or(
                f.Eq(StatusField, queued),
                f.And(f.Eq(StatusField, running), LeaseLapsed(now)));
        }

        /// <summary>The update stamping the running status and the lease expiry.</summary>
        /// <param name="running">The running status.</param>
        /// <param name="leaseUntil">When the lease expires.</param>
        /// <returns>The update.</returns>
        protected UpdateDefinition<TJob> Lease(TStatus running, DateTime leaseUntil)
        {
            return Builders<TJob>.Update.Set(StatusField, running).Set(LeaseField, (DateTime?)leaseUntil);
        }

        /// <summary>The update adding one attempt.</summary>
        /// <returns>The update.</returns>
        protected UpdateDefinition<TJob> IncAttempt()
        {
            return Builders<TJob>.Update.Inc(AttemptsField, 1);
        }

        /// <summary>The update clearing the lease, for a job that finished.</summary>
        /// <returns>The update.</returns>
        protected UpdateDefinition<TJob> ClearLease()
        {
            return Builders<TJob>.Update.Unset(new ExpressionFieldDefinition<TJob>(LeaseField));
        }

        /// <summary>Atomically claims the first job matching <paramref name="claimable"/> in <paramref name="order"/>.</summary>
        /// <param name="claimable">What may be claimed.</param>
        /// <param name="claim">The update applied to the claimed job (see <see cref="Lease"/>).</param>
        /// <param name="order">Which job goes first.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The job after the claim, or null when none was claimable.</returns>
        protected async Task<TJob?> ClaimOneAsync(FilterDefinition<TJob> claimable, UpdateDefinition<TJob> claim, SortDefinition<TJob> order, CancellationToken cancellationToken)
        {
            FindOneAndUpdateOptions<TJob, TJob> options = new FindOneAndUpdateOptions<TJob, TJob>
            {
                Sort = order,
                ReturnDocument = ReturnDocument.After
            };
            return await Mongo.FindOneAndUpdateAsync(CollectionName, claimable, claim, options, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Claims up to <paramref name="max"/> jobs, one atomic claim each.</summary>
        /// <param name="max">The most jobs to claim.</param>
        /// <param name="claimable">What may be claimed.</param>
        /// <param name="claim">The update applied to each claimed job.</param>
        /// <param name="order">Which job goes first.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The claimed jobs.</returns>
        protected async Task<IReadOnlyList<TJob>> ClaimBatchAsync(int max, FilterDefinition<TJob> claimable, UpdateDefinition<TJob> claim, SortDefinition<TJob> order, CancellationToken cancellationToken)
        {
            List<TJob> claimed = new List<TJob>();
            for (int i = 0; i < max; i++)
            {
                TJob? job = await ClaimOneAsync(claimable, claim, order, cancellationToken).ConfigureAwait(false);
                if (job == null)
                {
                    break;
                }
                claimed.Add(job);
            }
            return claimed;
        }

        /// <summary>Puts in-flight jobs whose lease lapsed back to <paramref name="backTo"/> and clears their lease.</summary>
        /// <param name="inFlight">The status of a job being worked.</param>
        /// <param name="backTo">The status to return it to.</param>
        /// <param name="now">The reference time.</param>
        /// <param name="extra">An additional update applied to each reclaimed job.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>How many jobs were reclaimed.</returns>
        protected async Task<long> ReclaimExpiredAsync(TStatus inFlight, TStatus backTo, DateTime now, UpdateDefinition<TJob> extra, CancellationToken cancellationToken)
        {
            FilterDefinitionBuilder<TJob> f = Builders<TJob>.Filter;
            FilterDefinition<TJob> lapsed = f.And(f.Eq(StatusField, inFlight), LeaseLapsed(now));
            UpdateDefinition<TJob> update = Builders<TJob>.Update.Combine(Builders<TJob>.Update.Set(StatusField, backTo), ClearLease(), extra);
            UpdateResult result = await Mongo.UpdateManyAsync(CollectionName, lapsed, update, cancellationToken).ConfigureAwait(false);
            return result.ModifiedCount;
        }
    }
}
