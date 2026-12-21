// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using MongoDB.Driver;

namespace AnointedAutomation.Repository.Mongo
{
    internal static class MongoBulkWriter
    {
        internal static async Task<BulkWriteSummary> WriteAsync<T>(IMongoCollection<T> collection, string collectionName,
            IEnumerable<WriteModel<T>> models, bool ordered, Action<LogMessage> log)
        {
            BulkWriteOptions options = new BulkWriteOptions { IsOrdered = ordered };
            BulkWriteProgress<T> progress = new BulkWriteProgress<T>();
            List<WriteModel<T>> batch = new List<WriteModel<T>>(MongoHelper.MaxBulkWriteBatch);
            int offset = 0;
            int notAttempted = 0;
            bool stopped = false;
            foreach (WriteModel<T> model in models)
            {
                if (stopped)
                {
                    // Ordered and a batch failed: the rest are never sent, only counted.
                    notAttempted++;
                    continue;
                }
                if (model == null)
                {
                    throw new ArgumentException("models must not contain null", nameof(models));
                }
                batch.Add(model);
                if (batch.Count == MongoHelper.MaxBulkWriteBatch)
                {
                    await SendBatchAsync(collection, collectionName, batch, options, offset, progress, log);
                    offset += batch.Count;
                    batch = new List<WriteModel<T>>(MongoHelper.MaxBulkWriteBatch);
                    stopped = ordered && progress.Failures.Count > 0;
                }
            }
            if (!stopped && batch.Count > 0)
            {
                await SendBatchAsync(collection, collectionName, batch, options, offset, progress, log);
            }
            if (progress.Failures.Count > 0)
            {
                throw new BulkWriteFailedException(collectionName, progress.Summary, progress.Failures, progress.Unprocessed.Count + notAttempted);
            }
            return progress.Summary;
        }

        /// <summary>Sends one batch. A bulk write error is logged and recorded (with its index in the whole list) and the
        /// applied part of the batch is still counted, so later batches can run.</summary>
        private static async Task SendBatchAsync<T>(IMongoCollection<T> collection, string collectionName,
            List<WriteModel<T>> batch, BulkWriteOptions options, int offset, BulkWriteProgress<T> progress, Action<LogMessage> log)
        {
            try
            {
                progress.Summary = progress.Summary.Add(await collection.BulkWriteAsync(batch, options));
            }
            catch (MongoBulkWriteException<T> e)
            {
                log(LogMessage.Warning($"BulkWriteAsync: {e.WriteErrors.Count} of {batch.Count} models failed in collection '{collectionName}' (batch starting at {offset})", e));
                foreach (BulkWriteError error in e.WriteErrors)
                {
                    progress.Failures.Add(new BulkWriteFailure(offset + error.Index, error.Code, error.Message));
                }
                if (e.WriteConcernError != null)
                {
                    progress.Failures.Add(new BulkWriteFailure(-1, e.WriteConcernError.Code, "write concern: " + e.WriteConcernError.Message));
                }
                // Ordered: the driver stops at the failing model; the rest of this batch is reported back as unprocessed.
                progress.Unprocessed.AddRange(e.UnprocessedRequests);
                progress.Summary = progress.Summary.Add(e.Result);
            }
        }

        private sealed class BulkWriteProgress<T>
        {
            public List<BulkWriteFailure> Failures { get; } = new List<BulkWriteFailure>();

            public BulkWriteSummary Summary { get; set; } = BulkWriteSummary.Empty;

            public List<WriteModel<T>> Unprocessed { get; } = new List<WriteModel<T>>();
        }
    }
}
