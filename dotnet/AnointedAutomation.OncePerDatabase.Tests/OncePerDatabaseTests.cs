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
    /// <summary>Proves that IsDone is false before any run starts for the scope.</summary>
    [Fact]
    public void IsDone_BeforeAnyRun_IsFalse()
    {
        Assert.False(Engine.IsDone(NewScope(), "tenant_a"));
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
            callers[index] = Task.Run(() => Engine.RunAsync(scope, "tenant_a", work));
        }
        await Task.Delay(50);
        Assert.False(Engine.IsDone(scope, "tenant_a"));
        release.SetResult();
        await Task.WhenAll(callers);

        Assert.Equal(1, runs);
        Assert.True(Engine.IsDone(scope, "tenant_a"));
    }

    /// <summary>Proves that different database names run separately for the same scope.</summary>
    [Fact]
    public async Task RunAsync_DifferentDatabaseNames_RunSeparately()
    {
        string scope = NewScope();
        int runs = 0;

        await Engine.RunAsync(scope, "tenant_a", () => { runs++; return Task.CompletedTask; });
        await Engine.RunAsync(scope, "tenant_b", () => { runs++; return Task.CompletedTask; });

        Assert.Equal(2, runs);
        Assert.True(Engine.IsDone(scope, "tenant_a"));
        Assert.True(Engine.IsDone(scope, "tenant_b"));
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
            await Assert.ThrowsAsync<InvalidOperationException>(() => Engine.RunAsync(scope, "tenant_a", () => { runs++; throw new InvalidOperationException("boom"); }));
        }
        finally
        {
            LogMessage.LogAdded -= handler;
        }

        Assert.Equal(1, runs);
        Assert.False(Engine.IsDone(scope, "tenant_a"));
        Assert.NotNull(captured);
        Assert.Equal(MessageType.Warning, captured.messageType);
        Assert.False(string.IsNullOrEmpty(captured.ExceptionType));

        await Engine.RunAsync(scope, "tenant_a", () => { runs++; return Task.CompletedTask; });

        Assert.Equal(2, runs);
        Assert.True(Engine.IsDone(scope, "tenant_a"));
    }

    /// <summary>Proves that a completed scope runs only once for the same database and then reports done.</summary>
    [Fact]
    public async Task RunAsync_RepeatedCall_RunsOnceAndMarksDone()
    {
        string scope = NewScope();
        int runs = 0;

        await Engine.RunAsync(scope, "tenant_a", () => { runs++; return Task.CompletedTask; });
        await Engine.RunAsync(scope, "tenant_a", () => { runs++; return Task.CompletedTask; });

        Assert.Equal(1, runs);
        Assert.True(Engine.IsDone(scope, "tenant_a"));
    }

    /// <summary>Proves that blank scope or database names throw ArgumentException before any work runs.</summary>
    [Fact]
    public void Run_BlankScopeOrDatabase_Throws()
    {
        int runs = 0;

        Assert.Throws<ArgumentException>(() => Engine.Run(" ", "tenant_a", () => runs++));
        Assert.Throws<ArgumentException>(() => Engine.Run("scope", "", () => runs++));
        Assert.Equal(0, runs);
    }

    /// <summary>Proves that a null work delegate throws ArgumentNullException.</summary>
    [Fact]
    public void Run_NullWork_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Engine.Run(NewScope(), "tenant_a", null!));
    }

    /// <summary>Proves that synchronous Run marks the scope done and ignores later calls.</summary>
    [Fact]
    public void Run_SynchronousWork_SetsDoneAndRunsOnce()
    {
        string scope = NewScope();
        int runs = 0;

        Engine.Run(scope, "tenant_a", () => runs++);
        Engine.Run(scope, "tenant_a", () => runs++);

        Assert.Equal(1, runs);
        Assert.True(Engine.IsDone(scope, "tenant_a"));
    }

    private static string NewScope()
    {
        return "scope_" + Guid.NewGuid().ToString("N");
    }
}
