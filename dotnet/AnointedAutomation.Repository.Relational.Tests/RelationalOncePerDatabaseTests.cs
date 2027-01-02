// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Relational.Tests;

public sealed class RelationalOncePerDatabaseTests
{
    /// <summary>Proves that a failed relational setup is not marked done and retries on the next call.</summary>
    [Fact]
    public async Task RunAsync_FailedWork_RetriesOnNextCall()
    {
        string scope = "relational_" + Guid.NewGuid().ToString("N");
        int runs = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() => RelationalOncePerDatabase.RunAsync(scope, "catalog_a", () => { runs++; throw new InvalidOperationException("boom"); }));
        await RelationalOncePerDatabase.RunAsync(scope, "catalog_a", () => { runs++; return Task.CompletedTask; });

        Assert.Equal(2, runs);
        Assert.True(RelationalOncePerDatabase.IsDone(scope, "catalog_a"));
    }

    /// <summary>Proves that the relational facade runs one setup per (scope, database) and shares completion state.</summary>
    [Fact]
    public async Task RunAsync_RepeatedCall_RunsOnceAndMarksDone()
    {
        string scope = "relational_" + Guid.NewGuid().ToString("N");
        int runs = 0;

        await RelationalOncePerDatabase.RunAsync(scope, "catalog_a", () => { runs++; return Task.CompletedTask; });
        await RelationalOncePerDatabase.RunAsync(scope, "catalog_a", () => { runs++; return Task.CompletedTask; });

        Assert.Equal(1, runs);
        Assert.True(RelationalOncePerDatabase.IsDone(scope, "catalog_a"));
    }

    /// <summary>Proves that synchronous relational Run executes once and records completion.</summary>
    [Fact]
    public void Run_SynchronousWork_RunsOnce()
    {
        string scope = "relational_" + Guid.NewGuid().ToString("N");
        int runs = 0;

        RelationalOncePerDatabase.Run(scope, "catalog_a", () => runs++);
        RelationalOncePerDatabase.Run(scope, "catalog_a", () => runs++);

        Assert.Equal(1, runs);
        Assert.True(RelationalOncePerDatabase.IsDone(scope, "catalog_a"));
    }
}
