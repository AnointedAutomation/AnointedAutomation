// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Relational;

public enum LeaseClaimOutcome
{
    Claimed = 0,
    NoneAvailable = 1,
    AttemptBudgetExhausted = 2,
    NotDue = 3,
    WrongStatus = 4,
    StaleLease = 5,
    DuplicateReceipt = 6,
    UnknownResult = 7,
}

public readonly record struct LeaseToken(Guid LeaseId, long FencingToken, Guid WorkerId)
{
    public bool IsEmpty => LeaseId == Guid.Empty;
}

public sealed class LeaseClaimResult<TJob> where TJob : class
{
    public LeaseClaimResult(bool success, TJob? job, LeaseToken token, LeaseClaimOutcome outcome, string? reason = null)
    {
        Success = success;
        Job = job;
        Token = token;
        Outcome = outcome;
        Reason = reason;
    }

    public TJob? Job { get; }

    public LeaseClaimOutcome Outcome { get; }

    public string? Reason { get; }

    public bool Success { get; }

    public LeaseToken Token { get; }
}

public sealed class LeaseMutationResult
{
    public LeaseMutationResult(bool success, LeaseClaimOutcome outcome, string? reason = null)
    {
        Success = success;
        Outcome = outcome;
        Reason = reason;
    }

    public LeaseClaimOutcome Outcome { get; }

    public string? Reason { get; }

    public bool Success { get; }

    public static LeaseMutationResult Ok() => new LeaseMutationResult(true, LeaseClaimOutcome.Claimed);

    public static LeaseMutationResult Vetoed(string? reason = null) => new LeaseMutationResult(false, LeaseClaimOutcome.StaleLease, reason);
}

public sealed class LeasedQueueAccessors<TJob, TStatus> where TJob : class
{
    public Func<TJob, int>? GetAttempts { get; set; }

    public Action<TJob, int>? SetAttempts { get; set; }

    public Func<TJob, DateTime?>? GetDueAt { get; set; }

    public Action<TJob, DateTime?>? SetDueAt { get; set; }

    public Func<TJob, long>? GetFencingToken { get; set; }

    public Action<TJob, long>? SetFencingToken { get; set; }

    public Func<TJob, object?>? GetId { get; set; }

    public Func<TJob, Guid>? GetLeaseId { get; set; }

    public Action<TJob, Guid>? SetLeaseId { get; set; }

    public Func<TJob, DateTime?>? GetLeaseUntil { get; set; }

    public Action<TJob, DateTime?>? SetLeaseUntil { get; set; }

    public Func<TJob, string?>? GetReceiptId { get; set; }

    public Action<TJob, string?>? SetReceiptId { get; set; }

    public Func<TJob, TStatus>? GetStatus { get; set; }

    public Action<TJob, TStatus>? SetStatus { get; set; }
}

public class LeasedQueue<TJob, TStatus> where TJob : class
{
    private readonly LeasedQueueAccessors<TJob, TStatus> _accessors;
    private readonly Func<DateTime> _clock;
    private long _fencingCounter;
    private readonly object _gate = new object();
    private readonly List<TJob> _jobs;
    private readonly IEqualityComparer<TStatus> _statusComparer;
    private readonly ConcurrentDictionary<string, LeaseClaimResult<TJob>> _receipts = new ConcurrentDictionary<string, LeaseClaimResult<TJob>>(StringComparer.Ordinal);
    private readonly HashSet<string> _receiptIds = new HashSet<string>(StringComparer.Ordinal);

    protected LeasedQueue(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
    {
        if (accessors == null)
        {
            _accessors = new LeasedQueueAccessors<TJob, TStatus>();
        }
        else
        {
            _accessors = accessors;
        }

        if (seed == null)
        {
            _jobs = new List<TJob>();
        }
        else
        {
            _jobs = new List<TJob>(seed);
        }

        if (clock == null)
        {
            _clock = () => DateTime.UtcNow;
        }
        else
        {
            _clock = clock;
        }

        if (statusComparer == null)
        {
            _statusComparer = EqualityComparer<TStatus>.Default;
        }
        else
        {
            _statusComparer = statusComparer;
        }
    }

    protected virtual Expression<Func<TJob, int>> AttemptsField => throw new InvalidOperationException("AttemptsField is not implemented.");

    protected virtual Expression<Func<TJob, DateTime?>> DueAtField => throw new InvalidOperationException("DueAtField is not implemented.");

    protected virtual Expression<Func<TJob, long>> FencingTokenField => throw new InvalidOperationException("FencingTokenField is not implemented.");

    protected virtual Expression<Func<TJob, Guid>> LeaseIdField => throw new InvalidOperationException("LeaseIdField is not implemented.");

    protected virtual Expression<Func<TJob, DateTime?>> LeaseField => throw new InvalidOperationException("LeaseField is not implemented.");

    protected virtual Expression<Func<TJob, string?>> ReceiptIdField => throw new InvalidOperationException("ReceiptIdField is not implemented.");

    protected virtual Expression<Func<TJob, TStatus>> StatusField => throw new InvalidOperationException("StatusField is not implemented.");

    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _jobs.Count;
            }
        }
    }

    public DateTime Now => _clock();

    public void Add(TJob job)
    {
        lock (_gate)
        {
            _jobs.Add(job);
        }
    }

    public void AddRange(IEnumerable<TJob> jobs)
    {
        lock (_gate)
        {
            _jobs.AddRange(jobs);
        }
    }

    public LeaseClaimResult<TJob> Claim(TStatus queuedStatus, TStatus runningStatus, Guid workerId, TimeSpan leaseDuration, int maxAttempts, DateTime? now = null, Func<TJob, TJob, int>? order = null, string? receiptId = null)
    {
        DateTime reference;
        if (now.HasValue)
        {
            reference = now.Value;
        }
        else
        {
            reference = Now;
        }

        lock (_gate)
        {
            if (!string.IsNullOrWhiteSpace(receiptId) && _receipts.TryGetValue(receiptId, out LeaseClaimResult<TJob>? prior))
            {
                return new LeaseClaimResult<TJob>(prior.Success, prior.Job, prior.Token, LeaseClaimOutcome.DuplicateReceipt, "receipt already processed");
            }

            List<TJob> candidates = CollectCandidates(queuedStatus, runningStatus, maxAttempts, reference);
            if (candidates.Count == 0)
            {
                LeaseClaimResult<TJob> none = new LeaseClaimResult<TJob>(false, null, default, LeaseClaimOutcome.NoneAvailable);
                if (!string.IsNullOrWhiteSpace(receiptId))
                {
                    _receipts[receiptId] = none;
                }
                return none;
            }

            OrderCandidates(candidates, order);
            TJob chosen = candidates[0];
            long fencing = ++_fencingCounter;
            Guid leaseId = Guid.NewGuid();
            SetStatusValue(chosen, runningStatus);
            SetLeaseIdValue(chosen, leaseId);
            SetFencingValue(chosen, fencing);
            SetLeaseUntilValue(chosen, reference.Add(leaseDuration));
            SetAttemptsValue(chosen, GetAttemptsValue(chosen) + 1);
            if (!string.IsNullOrWhiteSpace(receiptId))
            {
                SetReceiptValue(chosen, receiptId);
            }

            LeaseToken token = new LeaseToken(leaseId, fencing, workerId);
            LeaseClaimResult<TJob> result = new LeaseClaimResult<TJob>(true, chosen, token, LeaseClaimOutcome.Claimed);
            if (!string.IsNullOrWhiteSpace(receiptId))
            {
                _receipts[receiptId] = result;
                _receiptIds.Add(receiptId);
            }
            return result;
        }
    }

    public Task<LeaseClaimResult<TJob>> ClaimAsync(TStatus queuedStatus, TStatus runningStatus, Guid workerId, TimeSpan leaseDuration, int maxAttempts, DateTime? now = null, Func<TJob, TJob, int>? order = null, string? receiptId = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Claim(queuedStatus, runningStatus, workerId, leaseDuration, maxAttempts, now, order, receiptId));
    }

    public IReadOnlyList<LeaseClaimResult<TJob>> ClaimBatch(int max, TStatus queuedStatus, TStatus runningStatus, Guid workerId, TimeSpan leaseDuration, int maxAttempts, DateTime? now = null, Func<TJob, TJob, int>? order = null)
    {
        if (max <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(max));
        }

        List<LeaseClaimResult<TJob>> results = new List<LeaseClaimResult<TJob>>();
        for (int i = 0; i < max; i++)
        {
            LeaseClaimResult<TJob> r = Claim(queuedStatus, runningStatus, workerId, leaseDuration, maxAttempts, now, order);
            if (!r.Success)
            {
                break;
            }
            results.Add(r);
        }
        return results;
    }

    public Task<IReadOnlyList<LeaseClaimResult<TJob>>> ClaimBatchAsync(int max, TStatus queuedStatus, TStatus runningStatus, Guid workerId, TimeSpan leaseDuration, int maxAttempts, DateTime? now = null, Func<TJob, TJob, int>? order = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(ClaimBatch(max, queuedStatus, runningStatus, workerId, leaseDuration, maxAttempts, now, order));
    }

    public LeaseMutationResult CompareAndSetStatus(TJob job, TStatus expected, TStatus next)
    {
        lock (_gate)
        {
            if (!StatusEquals(GetStatusValue(job), expected))
            {
                return new LeaseMutationResult(false, LeaseClaimOutcome.WrongStatus, "status did not match");
            }
            SetStatusValue(job, next);
            return LeaseMutationResult.Ok();
        }
    }

    public TimeSpan ComputeBackoff(TimeSpan baseDelay, int attempt, int maxAttempts = 10, double factor = 2.0)
    {
        int effective = attempt;
        if (effective < 1)
        {
            effective = 1;
        }
        if (effective > maxAttempts)
        {
            effective = maxAttempts;
        }

        double ms = baseDelay.TotalMilliseconds * Math.Pow(factor, effective - 1);
        double cap = TimeSpan.FromDays(1).TotalMilliseconds;
        if (ms > cap)
        {
            ms = cap;
        }
        return TimeSpan.FromMilliseconds(ms);
    }

    public LeaseMutationResult Complete(LeaseToken token, TStatus completedStatus, DateTime? now = null, string? receiptId = null)
    {
        lock (_gate)
        {
            TJob? job = FindByToken(token);
            if (job == null)
            {
                return LeaseMutationResult.Vetoed("stale or unknown lease token");
            }
            SetStatusValue(job, completedStatus);
            SetLeaseUntilValue(job, null);
            SetLeaseIdValue(job, Guid.Empty);
            SetFencingValue(job, 0);
            if (!string.IsNullOrWhiteSpace(receiptId))
            {
                SetReceiptValue(job, receiptId);
                _receiptIds.Add(receiptId);
            }
            return LeaseMutationResult.Ok();
        }
    }

    public Task<LeaseMutationResult> CompleteAsync(LeaseToken token, TStatus completedStatus, DateTime? now = null, string? receiptId = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Complete(token, completedStatus, now, receiptId));
    }

    public bool HasReceipt(string receiptId) => _receiptIds.Contains(receiptId);

    public bool IsDeadLettered(TJob job, int maxAttempts)
    {
        return GetAttemptsValue(job) >= maxAttempts;
    }

    public static bool IsLeaseExpired(DateTime? leaseUntil, DateTime now)
    {
        return leaseUntil == null || leaseUntil.Value <= now;
    }

    public bool IsStaleToken(LeaseToken token, TJob job)
    {
        return GetLeaseIdValue(job) != token.LeaseId || GetFencingValue(job) != token.FencingToken;
    }

    public LeaseMutationResult Release(LeaseToken token, TStatus releasedStatus, DateTime? now = null, TimeSpan? backoff = null, int? attemptOverride = null)
    {
        DateTime reference;
        if (now.HasValue)
        {
            reference = now.Value;
        }
        else
        {
            reference = Now;
        }

        lock (_gate)
        {
            TJob? job = FindByToken(token);
            if (job == null)
            {
                return LeaseMutationResult.Vetoed("stale or unknown lease token");
            }
            SetStatusValue(job, releasedStatus);
            SetLeaseUntilValue(job, null);
            SetLeaseIdValue(job, Guid.Empty);
            SetFencingValue(job, 0);
            if (backoff.HasValue)
            {
                SetDueAtValue(job, reference.Add(backoff.Value));
            }
            if (attemptOverride.HasValue)
            {
                SetAttemptsValue(job, attemptOverride.Value);
            }
            return LeaseMutationResult.Ok();
        }
    }

    public Task<LeaseMutationResult> ReleaseAsync(LeaseToken token, TStatus releasedStatus, DateTime? now = null, TimeSpan? backoff = null, int? attemptOverride = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Release(token, releasedStatus, now, backoff, attemptOverride));
    }

    public long ReclaimExpired(TStatus runningStatus, TStatus backToStatus, TStatus? deadLetterStatus = default, bool deadLetterStatusSet = false, int maxAttempts = int.MaxValue, DateTime? now = null)
    {
        DateTime reference;
        if (now.HasValue)
        {
            reference = now.Value;
        }
        else
        {
            reference = Now;
        }

        long count = 0;
        lock (_gate)
        {
            foreach (TJob job in _jobs)
            {
                if (!StatusEquals(GetStatusValue(job), runningStatus))
                {
                    continue;
                }
                if (!IsLeaseExpired(GetLeaseUntilValue(job), reference))
                {
                    continue;
                }

                int attempts = GetAttemptsValue(job);
                if (deadLetterStatusSet && attempts >= maxAttempts)
                {
                    SetStatusValue(job, deadLetterStatus!);
                }
                else
                {
                    SetStatusValue(job, backToStatus);
                }
                SetLeaseUntilValue(job, null);
                SetLeaseIdValue(job, Guid.Empty);
                SetFencingValue(job, 0);
                count++;
            }
        }
        return count;
    }

    public Task<long> ReclaimExpiredAsync(TStatus runningStatus, TStatus backToStatus, TStatus? deadLetterStatus = default, bool deadLetterStatusSet = false, int maxAttempts = int.MaxValue, DateTime? now = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(ReclaimExpired(runningStatus, backToStatus, deadLetterStatus, deadLetterStatusSet, maxAttempts, now));
    }

    public LeaseMutationResult Renew(LeaseToken token, TimeSpan extension, DateTime? now = null)
    {
        DateTime reference;
        if (now.HasValue)
        {
            reference = now.Value;
        }
        else
        {
            reference = Now;
        }

        lock (_gate)
        {
            TJob? job = FindByToken(token);
            if (job == null)
            {
                return LeaseMutationResult.Vetoed("stale or unknown lease token");
            }
            DateTime? leaseUntil = GetLeaseUntilValue(job);
            if (leaseUntil.HasValue && leaseUntil.Value < reference)
            {
                return LeaseMutationResult.Vetoed("lease already expired");
            }
            SetLeaseUntilValue(job, reference.Add(extension));
            return LeaseMutationResult.Ok();
        }
    }

    public Task<LeaseMutationResult> RenewAsync(LeaseToken token, TimeSpan extension, DateTime? now = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Renew(token, extension, now));
    }

    public IReadOnlyList<TJob> Snapshot()
    {
        lock (_gate)
        {
            return new List<TJob>(_jobs);
        }
    }

    public bool TryInsertReceipt(string receiptId)
    {
        if (string.IsNullOrWhiteSpace(receiptId))
        {
            throw new ArgumentException("receipt id must not be blank", nameof(receiptId));
        }

        lock (_gate)
        {
            if (_receiptIds.Contains(receiptId))
            {
                return false;
            }
            _receiptIds.Add(receiptId);
            return true;
        }
    }

    private List<TJob> CollectCandidates(TStatus queuedStatus, TStatus runningStatus, int maxAttempts, DateTime reference)
    {
        List<TJob> candidates = new List<TJob>();
        foreach (TJob job in _jobs)
        {
            TStatus status = GetStatusValue(job);
            bool claimableStatus = StatusEquals(status, queuedStatus) || (StatusEquals(status, runningStatus) && IsLeaseExpired(GetLeaseUntilValue(job), reference));
            if (!claimableStatus)
            {
                continue;
            }
            int attempts = GetAttemptsValue(job);
            if (attempts >= maxAttempts)
            {
                continue;
            }
            DateTime? dueAt = GetDueAtValue(job);
            if (dueAt.HasValue && dueAt.Value > reference)
            {
                continue;
            }
            candidates.Add(job);
        }
        return candidates;
    }

    private TJob? FindByToken(LeaseToken token)
    {
        foreach (TJob job in _jobs)
        {
            if (GetLeaseIdValue(job) == token.LeaseId && GetFencingValue(job) == token.FencingToken)
            {
                return job;
            }
        }
        return null;
    }

    private Func<TJob, int> GetAttemptsAccessor()
    {
        if (_accessors.GetAttempts != null)
        {
            return _accessors.GetAttempts;
        }
        return ReflectGet<int>("Attempts");
    }

    private int GetAttemptsValue(TJob job) => GetAttemptsAccessor()(job);

    private Func<TJob, DateTime?> GetDueAtAccessor()
    {
        if (_accessors.GetDueAt != null)
        {
            return _accessors.GetDueAt;
        }
        return ReflectGet<DateTime?>("DueAt", "Due");
    }

    private DateTime? GetDueAtValue(TJob job) => GetDueAtAccessor()(job);

    private Func<TJob, long> GetFencingAccessor()
    {
        if (_accessors.GetFencingToken != null)
        {
            return _accessors.GetFencingToken;
        }
        return ReflectGet<long>("FencingToken", "Version", "RowVersion");
    }

    private long GetFencingValue(TJob job) => GetFencingAccessor()(job);

    private Func<TJob, object?> GetIdAccessor()
    {
        if (_accessors.GetId != null)
        {
            return job => _accessors.GetId(job);
        }
        return ReflectGet<object?>("Id");
    }

    private object? GetIdValue(TJob job) => GetIdAccessor()(job);

    private Func<TJob, Guid> GetLeaseIdAccessor()
    {
        if (_accessors.GetLeaseId != null)
        {
            return _accessors.GetLeaseId;
        }
        return ReflectGet<Guid>("LeaseId", "LeaseToken");
    }

    private Guid GetLeaseIdValue(TJob job) => GetLeaseIdAccessor()(job);

    private Func<TJob, DateTime?> GetLeaseUntilAccessor()
    {
        if (_accessors.GetLeaseUntil != null)
        {
            return _accessors.GetLeaseUntil;
        }
        return ReflectGet<DateTime?>("LeaseUntil", "LeaseExpiry", "LeaseExpiresAt");
    }

    private DateTime? GetLeaseUntilValue(TJob job) => GetLeaseUntilAccessor()(job);

    private Func<TJob, TStatus> GetStatusAccessor()
    {
        if (_accessors.GetStatus != null)
        {
            return _accessors.GetStatus;
        }
        return ReflectGet<TStatus>("Status");
    }

    private TStatus GetStatusValue(TJob job) => GetStatusAccessor()(job);

    private void OrderCandidates(List<TJob> candidates, Func<TJob, TJob, int>? order)
    {
        if (order != null)
        {
            candidates.Sort((a, b) => order(a, b));
        }
        else
        {
            candidates.Sort((a, b) =>
            {
                DateTime? da = GetDueAtValue(a);
                DateTime? db = GetDueAtValue(b);
                int c = Comparer<DateTime?>.Default.Compare(da, db);
                if (c != 0)
                {
                    return c;
                }
                return Comparer<object?>.Default.Compare(GetIdValue(a), GetIdValue(b));
            });
        }
    }

    private static Func<TJob, T> ReflectGet<T>(params string[] names)
    {
        foreach (string name in names)
        {
            PropertyInfo? prop = typeof(TJob).GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop != null)
            {
                return job => (T)prop.GetValue(job)!;
            }
        }
        return _ => default!;
    }

    private static Action<TJob, T> ReflectSet<T>(params string[] names)
    {
        foreach (string name in names)
        {
            PropertyInfo? prop = typeof(TJob).GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop != null && prop.CanWrite)
            {
                return (job, value) => prop.SetValue(job, value);
            }
        }
        return (_, _) => { };
    }

    private void SetAttemptsValue(TJob job, int value)
    {
        Action<TJob, int> setter;
        if (_accessors.SetAttempts != null)
        {
            setter = _accessors.SetAttempts;
        }
        else
        {
            setter = ReflectSet<int>("Attempts");
        }
        setter(job, value);
    }

    private void SetDueAtValue(TJob job, DateTime? value)
    {
        Action<TJob, DateTime?> setter;
        if (_accessors.SetDueAt != null)
        {
            setter = _accessors.SetDueAt;
        }
        else
        {
            setter = ReflectSet<DateTime?>("DueAt", "Due");
        }
        setter(job, value);
    }

    private void SetFencingValue(TJob job, long value)
    {
        Action<TJob, long> setter;
        if (_accessors.SetFencingToken != null)
        {
            setter = _accessors.SetFencingToken;
        }
        else
        {
            setter = ReflectSet<long>("FencingToken", "Version", "RowVersion");
        }
        setter(job, value);
    }

    private void SetLeaseIdValue(TJob job, Guid value)
    {
        Action<TJob, Guid> setter;
        if (_accessors.SetLeaseId != null)
        {
            setter = _accessors.SetLeaseId;
        }
        else
        {
            setter = ReflectSet<Guid>("LeaseId", "LeaseToken");
        }
        setter(job, value);
    }

    private void SetLeaseUntilValue(TJob job, DateTime? value)
    {
        Action<TJob, DateTime?> setter;
        if (_accessors.SetLeaseUntil != null)
        {
            setter = _accessors.SetLeaseUntil;
        }
        else
        {
            setter = ReflectSet<DateTime?>("LeaseUntil", "LeaseExpiry", "LeaseExpiresAt");
        }
        setter(job, value);
    }

    private void SetReceiptValue(TJob job, string? value)
    {
        Action<TJob, string?> setter;
        if (_accessors.SetReceiptId != null)
        {
            setter = _accessors.SetReceiptId;
        }
        else
        {
            setter = ReflectSet<string?>("ReceiptId", "Receipt", "OperationId");
        }
        setter(job, value);
    }

    private void SetStatusValue(TJob job, TStatus value)
    {
        Action<TJob, TStatus> setter;
        if (_accessors.SetStatus != null)
        {
            setter = _accessors.SetStatus;
        }
        else
        {
            setter = ReflectSet<TStatus>("Status");
        }
        setter(job, value);
    }

    private bool StatusEquals(TStatus a, TStatus b) => _statusComparer.Equals(a, b);
}
