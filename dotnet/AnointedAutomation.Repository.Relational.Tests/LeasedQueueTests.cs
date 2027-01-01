// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using Xunit;

namespace AnointedAutomation.Repository.Relational.Tests;

public class LeasedQueueTests
{
    public class Job
    {
        public int Attempts { get; set; }

        public DateTime? DueAt { get; set; }

        public Guid LeaseId { get; set; }

        public long FencingToken { get; set; }

        public DateTime? LeaseUntil { get; set; }

        public string? ReceiptId { get; set; }

        public int Priority { get; set; }

        public JobStatus Status { get; set; }
    }

    public enum JobStatus
    {
        Queued = 0,
        Running = 1,
        Done = 2,
        Released = 3,
        DeadLettered = 4,
    }

    [Fact]
    public void Claim_TakesQueuedJobAndLeasesIt()
    {
        DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>(seed: new[] { new Job { Priority = 1, Status = JobStatus.Queued } }, clock: () => now);
        LeaseClaimResult<Job> r = q.Claim(JobStatus.Queued, JobStatus.Running, Guid.NewGuid(), TimeSpan.FromMinutes(5), 3, now: now);
        Assert.True(r.Success);
        Assert.NotNull(r.Job);
        Assert.Equal(JobStatus.Running, r.Job.Status);
        Assert.Equal(1, r.Job.Attempts);
        Assert.Equal(now.AddMinutes(5), r.Job.LeaseUntil);
        Assert.False(r.Token.IsEmpty);
    }

    [Fact]
    public void Claim_SkipsLiveLeaseButTakesExpired()
    {
        DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>(seed: new[]
        {
            new Job { Priority = 1, Status = JobStatus.Running, LeaseUntil = now.AddMinutes(1) },
            new Job { Priority = 2, Status = JobStatus.Running, LeaseUntil = now.AddMinutes(-1) },
        }, clock: () => now);
        LeaseClaimResult<Job> r = q.Claim(JobStatus.Queued, JobStatus.Running, Guid.NewGuid(), TimeSpan.FromMinutes(5), 3, now: now);
        Assert.True(r.Success);
        Assert.Equal(2, r.Job!.Priority);
    }

    [Fact]
    public void Claim_RespectsAttemptBudget()
    {
        DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>(seed: new[] { new Job { Status = JobStatus.Queued, Attempts = 3 } }, clock: () => now);
        LeaseClaimResult<Job> r = q.Claim(JobStatus.Queued, JobStatus.Running, Guid.NewGuid(), TimeSpan.FromMinutes(5), 3, now: now);
        Assert.False(r.Success);
        Assert.Equal(LeaseClaimOutcome.NoneAvailable, r.Outcome);
    }

    [Fact]
    public void Claim_RespectsDueAt()
    {
        DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>(seed: new[] { new Job { Status = JobStatus.Queued, DueAt = now.AddMinutes(10) } }, clock: () => now);
        LeaseClaimResult<Job> r = q.Claim(JobStatus.Queued, JobStatus.Running, Guid.NewGuid(), TimeSpan.FromMinutes(5), 3, now: now);
        Assert.False(r.Success);
    }

    [Fact]
    public void Renew_StaleTokenVetoed()
    {
        DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>(seed: new[] { new Job { Status = JobStatus.Queued } }, clock: () => now);
        LeaseClaimResult<Job> r = q.Claim(JobStatus.Queued, JobStatus.Running, Guid.NewGuid(), TimeSpan.FromMinutes(5), 3, now: now);
        LeaseToken stale = new LeaseToken(r.Token.LeaseId, r.Token.FencingToken + 1, r.Token.WorkerId);
        LeaseMutationResult m = q.Renew(stale, TimeSpan.FromMinutes(5), now);
        Assert.False(m.Success);
    }

    [Fact]
    public void Complete_StaleTokenVetoed()
    {
        DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>(seed: new[] { new Job { Status = JobStatus.Queued } }, clock: () => now);
        LeaseClaimResult<Job> r = q.Claim(JobStatus.Queued, JobStatus.Running, Guid.NewGuid(), TimeSpan.FromMinutes(5), 3, now: now);
        LeaseToken stale = new LeaseToken(Guid.NewGuid(), 999, r.Token.WorkerId);
        LeaseMutationResult m = q.Complete(stale, JobStatus.Done, now);
        Assert.False(m.Success);
        Assert.Equal(JobStatus.Running, r.Job!.Status);
    }

    [Fact]
    public void Complete_ValidTokenClearsLease()
    {
        DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>(seed: new[] { new Job { Status = JobStatus.Queued } }, clock: () => now);
        LeaseClaimResult<Job> r = q.Claim(JobStatus.Queued, JobStatus.Running, Guid.NewGuid(), TimeSpan.FromMinutes(5), 3, now: now);
        LeaseMutationResult m = q.Complete(r.Token, JobStatus.Done, now);
        Assert.True(m.Success);
        Assert.Equal(JobStatus.Done, r.Job!.Status);
        Assert.Null(r.Job.LeaseUntil);
    }

    [Fact]
    public void ReclaimExpired_ReturnsLapsedJobs()
    {
        DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>(seed: new[]
        {
            new Job { Status = JobStatus.Running, LeaseUntil = now.AddMinutes(-1) },
            new Job { Status = JobStatus.Running, LeaseUntil = now.AddMinutes(1) },
        }, clock: () => now);
        long n = q.ReclaimExpired(JobStatus.Running, JobStatus.Queued, now: now);
        Assert.Equal(1, n);
    }

    [Fact]
    public void Receipt_TryInsertOnce()
    {
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>();
        Assert.True(q.TryInsertReceipt("r1"));
        Assert.False(q.TryInsertReceipt("r1"));
        Assert.True(q.HasReceipt("r1"));
    }

    [Fact]
    public void Backoff_Grows()
    {
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>();
        TimeSpan a = q.ComputeBackoff(TimeSpan.FromSeconds(1), 1);
        TimeSpan b = q.ComputeBackoff(TimeSpan.FromSeconds(1), 3);
        Assert.True(b > a);
    }

    [Fact]
    public void ClaimBatch_StopsWhenEmpty()
    {
        DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>(seed: new[]
        {
            new Job { Priority = 1, Status = JobStatus.Queued },
            new Job { Priority = 2, Status = JobStatus.Queued },
        }, clock: () => now);
        var res = q.ClaimBatch(5, JobStatus.Queued, JobStatus.Running, Guid.NewGuid(), TimeSpan.FromMinutes(5), 3, now: now);
        Assert.Equal(2, res.Count);
    }

    [Fact]
    public void StaleToken_Detected()
    {
        DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        InMemoryLeasedQueue<Job, JobStatus> q = new InMemoryLeasedQueue<Job, JobStatus>(seed: new[] { new Job { Status = JobStatus.Queued } }, clock: () => now);
        LeaseClaimResult<Job> r = q.Claim(JobStatus.Queued, JobStatus.Running, Guid.NewGuid(), TimeSpan.FromMinutes(5), 3, now: now);
        Assert.False(q.IsStaleToken(r.Token, r.Job!));
        Job other = new Job { Status = JobStatus.Running, LeaseId = Guid.NewGuid(), FencingToken = 999 };
        Assert.True(q.IsStaleToken(r.Token, other));
    }
}
