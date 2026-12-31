// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using MongoDB.Driver;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// Runs lazy setup work (index creation, one-time collection creation) once per (scope, database name) for the
    /// life of the process. Use it where the database is only known at use time, for example a helper that routes to a
    /// different database per tenant: a constructor has no database yet, so the work runs on first use and every
    /// database gets it exactly once. Concurrent first callers share one run; a failed run is removed so the next call retries.
    /// </summary>
    public static class MongoOncePerDatabase
    {
        private static readonly ConcurrentDictionary<string, RunState> Runs = new(StringComparer.Ordinal);

        /// <summary>True when the scope already completed successfully for the database name.</summary>
        /// <param name="scope">The scope.</param>
        /// <param name="databaseName">The database name.</param>
        /// <returns>Whether the work is marked done.</returns>
        public static bool IsDone(string scope, string databaseName)
        {
            RunState? state;
            return Runs.TryGetValue(Key(scope, databaseName), out state) && state.Completion.Task.IsCompletedSuccessfully;
        }

        /// <summary>Runs <paramref name="work"/> unless this scope already completed (or is running) for this database name.</summary>
        /// <param name="scope">What the work is (a name unique to the setup step).</param>
        /// <param name="databaseName">The database the work is for.</param>
        /// <param name="work">The work; an exception removes the entry so the next call runs it again.</param>
        public static void Run(string scope, string databaseName, Action work)
        {
            ArgumentNullException.ThrowIfNull(work);
            RunAsync(scope, databaseName, () =>
            {
                work();
                return Task.CompletedTask;
            }).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Runs <paramref name="work"/> unless this scope already completed for this database name. Callers that arrive
        /// while the first run is in flight wait for that same run, so the work executes once.
        /// </summary>
        /// <param name="scope">What the work is (a name unique to the setup step).</param>
        /// <param name="databaseName">The database the work is for.</param>
        /// <param name="work">The work; an exception removes the entry so the next call runs it again.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public static async Task RunAsync(string scope, string databaseName, Func<Task> work)
        {
            ArgumentNullException.ThrowIfNull(work);
            string key = Key(scope, databaseName);
            RunState state = Runs.GetOrAdd(key, _ => new RunState());
            if (Interlocked.CompareExchange(ref state.Started, 1, 0) == 0)
            {
                try
                {
                    await work().ConfigureAwait(false);
                    state.Completion.TrySetResult(null);
                    return;
                }
                catch (Exception ex)
                {
                    state.Completion.TrySetException(ex);
                    Runs.TryRemove(new KeyValuePair<string, RunState>(key, state));
                    LogMessage.Warning($"MongoOncePerDatabase: setup '{scope}' for database '{databaseName}' failed and will run again on the next call", ex);
                    throw;
                }
            }

            await state.Completion.Task.ConfigureAwait(false);
        }

        /// <summary>Same as <see cref="RunAsync(string, string, Func{Task})"/>, keyed by the name of <paramref name="database"/>.</summary>
        /// <param name="scope">What the work is (a name unique to the setup step).</param>
        /// <param name="database">The database the work is for.</param>
        /// <param name="work">The work; an exception removes the entry so the next call runs it again.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public static Task RunAsync(string scope, IMongoDatabase database, Func<Task> work)
        {
            ArgumentNullException.ThrowIfNull(database);
            return RunAsync(scope, database.DatabaseNamespace.DatabaseName, work);
        }

        /// <summary>
        /// Same as <see cref="RunAsync(string, string, Func{Task})"/>, keyed by <see cref="IMongoHelper.DbName"/> read now. A routing helper
        /// (for example a <see cref="DelegatingMongoHelper"/>) resolves its database name per call, so the key is read at call time.
        /// </summary>
        /// <param name="scope">What the work is (a name unique to the setup step).</param>
        /// <param name="mongo">The helper whose database the work is for; required.</param>
        /// <param name="work">The work; an exception removes the entry so the next call runs it again.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        /// <exception cref="InvalidOperationException">The helper has no database name.</exception>
        public static Task RunAsync(string scope, IMongoHelper mongo, Func<Task> work)
        {
            ArgumentNullException.ThrowIfNull(mongo);
            string? name = mongo.DbName;
            if (string.IsNullOrEmpty(name))
            {
                throw new InvalidOperationException($"MongoOncePerDatabase: the helper has no database name for scope {scope}.");
            }
            return RunAsync(scope, name, work);
        }

        private static string Key(string scope, string databaseName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(scope);
            ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);
            return scope + "|" + databaseName;
        }

        private sealed class RunState
        {
            public readonly TaskCompletionSource<object?> Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public int Started;
        }
    }
}
