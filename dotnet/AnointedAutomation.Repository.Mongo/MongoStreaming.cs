// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// Server-cursor streaming used by <see cref="IMongoHelper.StreamAsync{T}"/> and <see cref="IMongoHelper.StreamProjectedAsync{T, TProjection}"/>:
    /// documents are yielded one at a time, <c>batchSize</c> per round trip, never collected into one list.
    /// </summary>
    public static class MongoStreaming
    {
        /// <summary>Streams the documents of <paramref name="collection"/> matching the filter.</summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collection">The collection to read.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="batchSize">The cursor batch size (1 or more; less throws).</param>
        /// <param name="cancellationToken">Cancels the stream.</param>
        /// <returns>The matching documents, lazily.</returns>
        public static async IAsyncEnumerable<T> StreamAsync<T>(IMongoCollection<T> collection, FilterDefinition<T> filter, SortDefinition<T>? sort, int batchSize, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(collection);
            ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);
            FindOptions<T, T> options = new FindOptions<T, T> { BatchSize = batchSize, Sort = sort };
            using IAsyncCursor<T> cursor = await collection.FindAsync(filter, options, cancellationToken);
            while (await cursor.MoveNextAsync(cancellationToken))
            {
                foreach (T document in cursor.Current)
                {
                    yield return document;
                }
            }
        }

        /// <summary>Streams the documents of <paramref name="collection"/> matching the filter, projected.</summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <typeparam name="TProjection">The projected shape.</typeparam>
        /// <param name="collection">The collection to read.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="projection">The projection definition.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="batchSize">The cursor batch size (1 or more; less throws).</param>
        /// <param name="cancellationToken">Cancels the stream.</param>
        /// <returns>The projected documents, lazily.</returns>
        public static async IAsyncEnumerable<TProjection> StreamProjectedAsync<T, TProjection>(IMongoCollection<T> collection, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int batchSize, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(collection);
            ArgumentNullException.ThrowIfNull(projection);
            ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);
            FindOptions<T, TProjection> options = new FindOptions<T, TProjection> { BatchSize = batchSize, Sort = sort, Projection = projection };
            using IAsyncCursor<TProjection> cursor = await collection.FindAsync(filter, options, cancellationToken);
            while (await cursor.MoveNextAsync(cancellationToken))
            {
                foreach (TProjection document in cursor.Current)
                {
                    yield return document;
                }
            }
        }
    }
}
