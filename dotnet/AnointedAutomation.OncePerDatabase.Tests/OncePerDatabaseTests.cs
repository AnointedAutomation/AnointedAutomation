// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Engine = AnointedAutomation.Repository.OncePerDatabase;

namespace AnointedAutomation.OncePerDatabase.Tests;

public sealed class OncePerDatabaseTests
{
    private const string Provider = "test";

    /// <summary>Proves that IsDone is false before any run starts for the scope.</summary>
    [Fact]
    public void IsDone_BeforeAnyRun_IsFalse()
    {
        Assert.False(Engine.IsDone(Provider, NewScope(), "tenant_a"));
    }

    /// <summary>Proves that cancelling a waiter cancels only its wait and not the shared run.</summary>
    [Fact]
    public async Task RunAsync_CancelledWaiter_ThrowsAndRunStillCompletes()
    {
        string scope = NewScope();
        int runs = 0;
        TaskCompletionSource release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Func<Task> work = async () =>
        {
            Interlocked.Increment(ref runs);
            await release.Task;
        };

        Task owner = Engine.RunAsync(Provider, scope, "tenant_a", work);
        using (CancellationTokenSource source = new CancellationTokenSource())
        {
            Task waiter = Engine.RunAsync(Provider, scope, "tenant_a", work, source.Token);
            await source.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiter);
        }

        release.SetResult();
        await owner;

        Assert.Equal(1, runs);
        Assert.True(Engine.IsDone(Provider, scope, "tenant_a"));
    }

    /// <summary>Proves that concurrent first callers share one in-flight run.</summary>
    [Fact]
    public async Task RunAsync_ConcurrentFirstCallers_RunTheWorkOnce()
    {
        string scope = NewScope();
        int runs = 0;
        TaskCompletionSource release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Func<Task> work = async () =>
        {
            Interlocked.Increment(ref runs);
            await release.Task;
        };

        Task[] callers = new Task[8];
        for (int index = 0; index < callers.Length; index++)
        {
            callers[index] = Task.Run(() => Engine.RunAsync(Provider, scope, "tenant_a", work));
        }
        await Task.Delay(50);
        Assert.False(Engine.IsDone(Provider, scope, "tenant_a"));
        release.SetResult();
        await Task.WhenAll(callers);

        Assert.Equal(1, runs);
        Assert.True(Engine.IsDone(Provider, scope, "tenant_a"));
    }

    /// <summary>Proves that different database names run separately for the same scope.</summary>
    [Fact]
    public async Task RunAsync_DifferentDatabaseNames_RunSeparately()
    {
        string scope = NewScope();
        int runs = 0;

        await Engine.RunAsync(Provider, scope, "tenant_a", () => { runs++; return Task.CompletedTask; });
        await Engine.RunAsync(Provider, scope, "tenant_b", () => { runs++; return Task.CompletedTask; });

        Assert.Equal(2, runs);
        Assert.True(Engine.IsDone(Provider, scope, "tenant_a"));
        Assert.True(Engine.IsDone(Provider, scope, "tenant_b"));
    }

    /// <summary>Proves that a failed run logs a Warning with the scope, does not mark done and runs again on the next call.</summary>
    [Fact]
    public async Task RunAsync_FailedWork_LogsWarningAndRetries()
    {
        string scope = NewScope();
        int runs = 0;
        LogMessage? captured = null;
        LogMessage.LogAddedEventHandler handler = (sender, e) =>
        {
            if (e.Log.Message != null && e.Log.Message.Contains(scope, StringComparison.Ordinal))
            {
                captured = e.Log;
            }
        };
        LogMessage.LogAdded += handler;
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => Engine.RunAsync(Provider, scope, "tenant_a", () => { runs++; throw new InvalidOperationException("boom"); }));
        }
        finally
        {
            LogMessage.LogAdded -= handler;
        }

        Assert.Equal(1, runs);
        Assert.False(Engine.IsDone(Provider, scope, "tenant_a"));
        Assert.NotNull(captured);
        Assert.Equal(MessageType.Warning, captured.messageType);
        Assert.False(string.IsNullOrEmpty(captured.ExceptionType));

        await Engine.RunAsync(Provider, scope, "tenant_a", () => { runs++; return Task.CompletedTask; });

        Assert.Equal(2, runs);
        Assert.True(Engine.IsDone(Provider, scope, "tenant_a"));
    }

    /// <summary>Proves that a completed scope runs only once for the same database and then reports done.</summary>
    [Fact]
    public async Task RunAsync_RepeatedCall_RunsOnceAndMarksDone()
    {
        string scope = NewScope();
        int runs = 0;

        await Engine.RunAsync(Provider, scope, "tenant_a", () => { runs++; return Task.CompletedTask; });
        await Engine.RunAsync(Provider, scope, "tenant_a", () => { runs++; return Task.CompletedTask; });

        Assert.Equal(1, runs);
        Assert.True(Engine.IsDone(Provider, scope, "tenant_a"));
    }

    /// <summary>Proves that two providers with the same scope and database name do not collide.</summary>
    [Fact]
    public async Task RunAsync_TwoProvidersOneDatabaseName_RunSeparately()
    {
        string scope = NewScope();
        int runs = 0;

        await Engine.RunAsync("mongo", scope, "app", () => { runs++; return Task.CompletedTask; });
        await Engine.RunAsync("relational", scope, "app", () => { runs++; return Task.CompletedTask; });

        Assert.Equal(2, runs);
        Assert.True(Engine.IsDone("mongo", scope, "app"));
        Assert.True(Engine.IsDone("relational", scope, "app"));
    }

    /// <summary>Proves that blank provider, scope or database names throw ArgumentException before any work runs.</summary>
    [Fact]
    public void Run_BlankProviderScopeOrDatabase_Throws()
    {
        int runs = 0;

        Assert.Throws<ArgumentException>(() => Engine.Run(" ", NewScope(), "tenant_a", () => runs++));
        Assert.Throws<ArgumentException>(() => Engine.Run(Provider, " ", "tenant_a", () => runs++));
        Assert.Throws<ArgumentException>(() => Engine.Run(Provider, NewScope(), "", () => runs++));
        Assert.Equal(0, runs);
    }

    /// <summary>Proves that a zero or negative wait timeout throws ArgumentOutOfRangeException before any work runs.</summary>
    [Fact]
    public void Run_NonPositiveTimeout_Throws()
    {
        int runs = 0;

        Assert.Throws<ArgumentOutOfRangeException>(() => Engine.Run(Provider, NewScope(), "tenant_a", () => runs++, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => Engine.Run(Provider, NewScope(), "tenant_a", () => runs++, TimeSpan.FromMilliseconds(-1)));
        Assert.Equal(0, runs);
    }

    /// <summary>Proves that a null work delegate throws ArgumentNullException.</summary>
    [Fact]
    public void Run_NullWork_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Engine.Run(Provider, NewScope(), "tenant_a", null!));
    }

    /// <summary>Proves that synchronous Run marks the scope done and ignores later calls.</summary>
    [Fact]
    public void Run_SynchronousWork_SetsDoneAndRunsOnce()
    {
        string scope = NewScope();
        int runs = 0;

        Engine.Run(Provider, scope, "tenant_a", () => runs++);
        Engine.Run(Provider, scope, "tenant_a", () => runs++);

        Assert.Equal(1, runs);
        Assert.True(Engine.IsDone(Provider, scope, "tenant_a"));
    }

    /// <summary>Proves that a sync Run waiter throws TimeoutException and logs a Warning when the in-flight run does not finish in time.</summary>
    [Fact]
    public async Task Run_WaitTimesOut_LogsWarningAndThrows()
    {
        string scope = NewScope();
        TaskCompletionSource release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Func<Task> ownerWork = async () =>
        {
            await release.Task;
        };

        Task owner = Engine.RunAsync(Provider, scope, "tenant_a", ownerWork);
        LogMessage? captured = null;
        LogMessage.LogAddedEventHandler handler = (sender, e) =>
        {
            if (e.Log.Message != null && e.Log.Message.Contains(scope, StringComparison.Ordinal))
            {
                captured = e.Log;
            }
        };
        LogMessage.LogAdded += handler;
        try
        {
            Assert.Throws<TimeoutException>(() => Engine.Run(Provider, scope, "tenant_a", () => { }, TimeSpan.FromMilliseconds(50)));
        }
        finally
        {
            LogMessage.LogAdded -= handler;
            release.SetResult();
            await owner;
        }

        Assert.NotNull(captured);
        Assert.Equal(MessageType.Warning, captured.messageType);
        Assert.False(string.IsNullOrEmpty(captured.ExceptionType));
    }

    private static string NewScope()
    {
        return "scope_" + Guid.NewGuid().ToString("N");
    }
}
