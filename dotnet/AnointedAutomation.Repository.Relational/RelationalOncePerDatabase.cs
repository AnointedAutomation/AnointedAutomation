// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// Runs lazy setup work once per (scope, database name) for the life of the process, mirroring
/// <c>MongoOncePerDatabase</c>. Concurrent first callers share one run; a failed run is removed so the next call retries.
/// </summary>
public static class RelationalOncePerDatabase
{
    private static readonly ConcurrentDictionary<string, Lazy<Task>> Runs = new ConcurrentDictionary<string, Lazy<Task>>(StringComparer.Ordinal);

    /// <summary>True when the scope already completed successfully for the database name.</summary>
    public static bool IsDone(string scope, string databaseName)
    {
        Lazy<Task>? run;
        return Runs.TryGetValue(Key(scope, databaseName), out run) && run.IsValueCreated && run.Value.IsCompletedSuccessfully;
    }

    /// <summary>Runs <paramref name="work"/> unless this scope already completed (or is running) for this database name.</summary>
    public static void Run(string scope, string databaseName, Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        RunAsync(scope, databaseName, () =>
        {
            work();
            return Task.CompletedTask;
        }).GetAwaiter().GetResult();
    }

    /// <summary>Runs <paramref name="work"/> unless this scope already completed for this database name.</summary>
    public static async Task RunAsync(string scope, string databaseName, Func<Task> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        string key = Key(scope, databaseName);
        Lazy<Task> run = Runs.GetOrAdd(key, _ => new Lazy<Task>(work, LazyThreadSafetyMode.ExecutionAndPublication));
        try
        {
            await run.Value.ConfigureAwait(false);
        }
        catch
        {
            Runs.TryRemove(new KeyValuePair<string, Lazy<Task>>(key, run));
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
