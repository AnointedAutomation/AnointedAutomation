// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Repository;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// Runs lazy relational setup work once per (scope, database name) for the life of the process, mirroring
/// <c>MongoOncePerDatabase</c>. Concurrent first callers share one run; a failed run is logged and removed so the next call retries.
/// </summary>
public static class RelationalOncePerDatabase
{
    private const string Provider = "relational";

    /// <summary>True when the scope already completed successfully for the database name.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="databaseName">The database name.</param>
    /// <returns>Whether the work is marked done.</returns>
    public static bool IsDone(string scope, string databaseName)
    {
        return OncePerDatabase.IsDone(Provider, scope, databaseName);
    }

    /// <summary>Runs <paramref name="work"/> unless this scope already completed (or is running) for this database name.</summary>
    /// <param name="scope">What the work is (a name unique to the setup step).</param>
    /// <param name="databaseName">The database the work is for.</param>
    /// <param name="work">The work; an exception removes the entry so the next call runs it again.</param>
    public static void Run(string scope, string databaseName, Action work)
    {
        OncePerDatabase.Run(Provider, scope, databaseName, work);
    }

    /// <summary>
    /// Runs <paramref name="work"/> unless this scope already completed for this database name. Callers that arrive
    /// while the first run is in flight wait for that same run, so the work executes once.
    /// </summary>
    /// <param name="scope">What the work is (a name unique to the setup step).</param>
    /// <param name="databaseName">The database the work is for.</param>
    /// <param name="work">The work; an exception removes the entry so the next call runs it again.</param>
    /// <param name="cancellationToken">Cancels only this caller's wait for the in-flight run.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public static Task RunAsync(string scope, string databaseName, Func<Task> work, CancellationToken cancellationToken = default)
    {
        return OncePerDatabase.RunAsync(Provider, scope, databaseName, work, cancellationToken);
    }
}
