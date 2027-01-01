// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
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
    private static readonly TimeSpan DefaultWaitTimeout = TimeSpan.FromSeconds(30);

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
    /// completed (or is running) for this database name. Waits at most 30 seconds for an in-flight run.
    /// </summary>
    /// <param name="provider">The database provider (for example <c>mongo</c> or <c>relational</c>).</param>
    /// <param name="scope">What the work is (a name unique to the setup step).</param>
    /// <param name="databaseName">The database the work is for.</param>
    /// <param name="work">The work; an exception removes the entry so the next call runs it again.</param>
    /// <exception cref="TimeoutException">Another caller's run does not finish within 30 seconds.</exception>
    public static void Run(string provider, string scope, string databaseName, Action work)
    {
        Run(provider, scope, databaseName, work, DefaultWaitTimeout);
    }

    /// <summary>
    /// Runs <paramref name="work"/> directly under the single-flight gate unless this provider and scope already
    /// completed (or is running) for this database name.
    /// </summary>
    /// <param name="provider">The database provider (for example <c>mongo</c> or <c>relational</c>).</param>
    /// <param name="scope">What the work is (a name unique to the setup step).</param>
    /// <param name="databaseName">The database the work is for.</param>
    /// <param name="work">The work; an exception removes the entry so the next call runs it again.</param>
    /// <param name="timeout">How long to wait for another caller's in-flight run; must be greater than zero.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeout"/> is not greater than zero.</exception>
    /// <exception cref="TimeoutException">Another caller's run does not finish within <paramref name="timeout"/>.</exception>
    public static void Run(string provider, string scope, string databaseName, Action work, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), timeout, "Timeout must be greater than zero.");
        }

        string key = Key(provider, scope, databaseName);
        Attempt? prepared = Prepare(key, out Entry entry, out bool owner);
        if (prepared == null)
        {
            return;
        }

        if (!owner)
        {
            Wait(key, entry, prepared, provider, scope, databaseName, timeout);
            return;
        }

        try
        {
            work();
        }
        catch (Exception exception)
        {
            LogMessage.Warning($"OncePerDatabase: setup '{scope}' for {provider} database '{databaseName}' failed and will run again on the next call", exception);
            Fail(key, entry, prepared, exception);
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
            LogMessage.Warning($"OncePerDatabase: setup '{scope}' for {provider} database '{databaseName}' failed and will run again on the next call", exception);
            Fail(key, entry, prepared, exception);
            throw;
        }

        Succeed(entry, prepared);
    }

    private static void Fail(string key, Entry entry, Attempt attempt, Exception exception)
    {
        lock (entry.Sync)
        {
            entry.Current = null;
        }

        Entries.TryRemove(new KeyValuePair<string, Entry>(key, entry));
        attempt.Complete(exception);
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

    private static void Wait(string key, Entry entry, Attempt attempt, string provider, string scope, string databaseName, TimeSpan timeout)
    {
        Exception? failure;
        bool timedOut = false;
        lock (entry.Sync)
        {
            long started = Stopwatch.GetTimestamp();
            while (!attempt.IsComplete)
            {
                TimeSpan remaining = timeout - Stopwatch.GetElapsedTime(started);
                if (remaining <= TimeSpan.Zero)
                {
                    timedOut = true;
                    break;
                }

                Monitor.Wait(entry.Sync, remaining);
            }

            failure = attempt.Failure;
        }

        if (timedOut)
        {
            TimeoutException timeoutException = new TimeoutException($"OncePerDatabase: timed out after {timeout} waiting for setup '{scope}' for {provider} database '{databaseName}'.");
            LogMessage.Warning(timeoutException.Message, timeoutException);
            throw timeoutException;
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
