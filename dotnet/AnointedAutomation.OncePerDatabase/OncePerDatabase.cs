// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository;

/// <summary>
/// Runs lazy database setup work once per (provider, scope, database name) for the life of the process. Concurrent
/// first callers share one run; a failed run is removed and logged, so the next call retries.
/// </summary>
public static class OncePerDatabase
{
    private static readonly ConcurrentDictionary<string, Entry> Entries = new ConcurrentDictionary<string, Entry>(StringComparer.Ordinal);

    /// <summary>True when the provider, scope and database name already completed successfully.</summary>
    /// <param name="provider">The database provider (for example <c>mongo</c> or <c>relational</c>).</param>
    /// <param name="scope">The scope.</param>
    /// <param name="databaseName">The database name.</param>
    /// <returns>Whether the work is marked done.</returns>
    public static bool IsDone(string provider, string scope, string databaseName)
    {
        Entry? entry;
        if (!Entries.TryGetValue(Key(provider, scope, databaseName), out entry))
        {
            return false;
        }

        lock (entry.Sync)
        {
            return entry.Done;
        }
    }

    /// <summary>
    /// Runs <paramref name="work"/> directly under the single-flight gate unless this provider and scope already
    /// completed (or is running) for this database name.
    /// </summary>
    /// <param name="provider">The database provider (for example <c>mongo</c> or <c>relational</c>).</param>
    /// <param name="scope">What the work is (a name unique to the setup step).</param>
    /// <param name="databaseName">The database the work is for.</param>
    /// <param name="work">The work; an exception removes the entry so the next call runs it again.</param>
    public static void Run(string provider, string scope, string databaseName, Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        string key = Key(provider, scope, databaseName);
        Attempt? prepared = Prepare(key, out Entry entry, out bool owner);
        if (prepared == null)
        {
            return;
        }

        if (!owner)
        {
            Wait(entry, prepared);
            return;
        }

        try
        {
            work();
        }
        catch (Exception exception)
        {
            Fail(key, entry, prepared, provider, scope, databaseName, exception);
            throw;
        }

        Succeed(entry, prepared);
    }

    /// <summary>
    /// Runs <paramref name="work"/> unless this provider and scope already completed for this database name. Callers
    /// that arrive while the first run is in flight wait for that same run, so the work executes once.
    /// </summary>
    /// <param name="provider">The database provider (for example <c>mongo</c> or <c>relational</c>).</param>
    /// <param name="scope">What the work is (a name unique to the setup step).</param>
    /// <param name="databaseName">The database the work is for.</param>
    /// <param name="work">The work; an exception removes the entry so the next call runs it again.</param>
    /// <param name="cancellationToken">Cancels only this caller's wait for the in-flight run; the run itself is not canceled.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public static async Task RunAsync(string provider, string scope, string databaseName, Func<Task> work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);
        string key = Key(provider, scope, databaseName);
        Attempt? prepared = Prepare(key, out Entry entry, out bool owner);
        if (prepared == null)
        {
            return;
        }

        if (!owner)
        {
            await prepared.Completion.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        try
        {
            await work().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Fail(key, entry, prepared, provider, scope, databaseName, exception);
            throw;
        }

        Succeed(entry, prepared);
    }

    private static void Fail(string key, Entry entry, Attempt attempt, string provider, string scope, string databaseName, Exception exception)
    {
        lock (entry.Sync)
        {
            entry.Current = null;
        }

        Entries.TryRemove(new KeyValuePair<string, Entry>(key, entry));
        attempt.Complete(exception);
        LogMessage.Warning($"OncePerDatabase: setup '{scope}' for {provider} database '{databaseName}' failed and will run again on the next call", exception);
    }

    private static string Key(string provider, string scope, string databaseName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);
        return provider + "|" + scope + "|" + databaseName;
    }

    private static Attempt? Prepare(string key, out Entry entry, out bool owner)
    {
        Entry currentEntry = Entries.GetOrAdd(key, _ => new Entry());
        lock (currentEntry.Sync)
        {
            entry = currentEntry;
            if (currentEntry.Done)
            {
                owner = false;
                return null;
            }

            if (currentEntry.Current == null)
            {
                Attempt started = new Attempt(currentEntry.Sync);
                currentEntry.Current = started;
                owner = true;
                return started;
            }

            owner = false;
            return currentEntry.Current;
        }
    }

    private static void Succeed(Entry entry, Attempt attempt)
    {
        lock (entry.Sync)
        {
            entry.Done = true;
            entry.Current = null;
        }

        attempt.Complete(null);
    }

    private static void Wait(Entry entry, Attempt attempt)
    {
        Exception? failure;
        lock (entry.Sync)
        {
            while (!attempt.IsComplete)
            {
                Monitor.Wait(entry.Sync);
            }

            failure = attempt.Failure;
        }

        if (failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private sealed class Attempt
    {
        private readonly object gate;

        public Attempt(object gate)
        {
            this.gate = gate;
            Completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        public TaskCompletionSource Completion { get; }

        public Exception? Failure { get; private set; }

        public bool IsComplete { get; private set; }

        public void Complete(Exception? failure)
        {
            lock (gate)
            {
                Failure = failure;
                IsComplete = true;
                Monitor.PulseAll(gate);
            }

            if (failure == null)
            {
                Completion.TrySetResult();
            }
            else
            {
                Completion.TrySetException(failure);
            }
        }
    }

    private sealed class Entry
    {
        public readonly object Sync = new object();
        public bool Done;
        public Attempt? Current;
    }
}
