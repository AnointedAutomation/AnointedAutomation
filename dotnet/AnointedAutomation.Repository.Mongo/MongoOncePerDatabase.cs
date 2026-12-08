// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using MongoDB.Driver;
using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// Runs lazy setup work (index creation, one-time collection creation) once per (scope, database name) for the
    /// life of the process. Use it where the database is only known at use time, for example a helper that routes to a
    /// different database per tenant: a constructor has no database yet, so the work runs on first use and every
    /// database gets it exactly once. The mark is set only after the work succeeds, so a failed run is retried.
    /// </summary>
    public static class MongoOncePerDatabase
    {
        private static readonly ConcurrentDictionary<string, bool> Done = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);

        private static string Key(string scope, string databaseName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(scope);
            ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);
            return scope + "|" + databaseName;
        }

        /// <summary>Runs <paramref name="work"/> unless this scope already completed for this database name.</summary>
        /// <param name="scope">What the work is (a name unique to the setup step).</param>
        /// <param name="databaseName">The database the work is for.</param>
        /// <param name="work">The work; an exception leaves the mark unset.</param>
        public static void Run(string scope, string databaseName, Action work)
        {
            ArgumentNullException.ThrowIfNull(work);
            string key = Key(scope, databaseName);
            if (Done.ContainsKey(key))
            {
                return;
            }
            work();
            Done.TryAdd(key, true);
        }

        /// <summary>Runs <paramref name="work"/> unless this scope already completed for this database name.</summary>
        /// <param name="scope">What the work is (a name unique to the setup step).</param>
        /// <param name="databaseName">The database the work is for.</param>
        /// <param name="work">The work; an exception leaves the mark unset.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public static async Task RunAsync(string scope, string databaseName, Func<Task> work)
        {
            ArgumentNullException.ThrowIfNull(work);
            string key = Key(scope, databaseName);
            if (Done.ContainsKey(key))
            {
                return;
            }
            await work().ConfigureAwait(false);
            Done.TryAdd(key, true);
        }

        /// <summary>Same as <see cref="RunAsync(string, string, Func{Task})"/>, keyed by the name of <paramref name="database"/>.</summary>
        /// <param name="scope">What the work is (a name unique to the setup step).</param>
        /// <param name="database">The database the work is for.</param>
        /// <param name="work">The work; an exception leaves the mark unset.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public static Task RunAsync(string scope, IMongoDatabase database, Func<Task> work)
        {
            ArgumentNullException.ThrowIfNull(database);
            return RunAsync(scope, database.DatabaseNamespace.DatabaseName, work);
        }

        /// <summary>True when the scope already completed for the database name.</summary>
        /// <param name="scope">The scope.</param>
        /// <param name="databaseName">The database name.</param>
        /// <returns>Whether the work is marked done.</returns>
        public static bool IsDone(string scope, string databaseName) => Done.ContainsKey(Key(scope, databaseName));
    }
}
