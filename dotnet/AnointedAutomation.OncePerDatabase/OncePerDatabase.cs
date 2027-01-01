// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository;

/// <summary>
/// Runs lazy database setup work once per (scope, database name) for the life of the process. Concurrent first
/// callers share one run; a failed run is removed and logged, so the next call retries.
/// </summary>
public static class OncePerDatabase
{
    private static readonly ConcurrentDictionary<string, Lazy<Task>> Runs = new ConcurrentDictionary<string, Lazy<Task>>(StringComparer.Ordinal);

    /// <summary>True when the scope already completed successfully for the database name.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="databaseName">The database name.</param>
    /// <returns>Whether the work is marked done.</returns>
    public static bool IsDone(string scope, string databaseName)
    {
        Lazy<Task>? run;
        return Runs.TryGetValue(Key(scope, databaseName), out run) && run.IsValueCreated && run.Value.IsCompletedSuccessfully;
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
        Lazy<Task> run = Runs.GetOrAdd(key, _ => new Lazy<Task>(work, LazyThreadSafetyMode.ExecutionAndPublication));
        try
        {
            await run.Value.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Runs.TryRemove(new KeyValuePair<string, Lazy<Task>>(key, run));
            LogMessage.Warning($"OncePerDatabase: setup '{scope}' for database '{databaseName}' failed and will run again on the next call", exception);
            throw;
        }
    }

    private static string Key(string scope, string databaseName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);
        return scope + "|" + databaseName;
    }
}
