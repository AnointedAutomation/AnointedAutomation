// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.Relational;

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public abstract class LeasedQueueBase<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public LeasedQueueBase(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public sealed class RelationalLeasedQueue<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public RelationalLeasedQueue(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public sealed class RelationalLeasedQueueBase<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public RelationalLeasedQueueBase(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public sealed class LeaseQueue<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public LeaseQueue(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public sealed class LeaseQueueBase<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public LeaseQueueBase(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public sealed class DurableLeaseQueue<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public DurableLeaseQueue(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public sealed class DurableLeaseQueueBase<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public DurableLeaseQueueBase(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public sealed class AtomicLeaseQueue<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public AtomicLeaseQueue(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public sealed class AtomicLeaseQueueBase<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public AtomicLeaseQueueBase(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public sealed class InMemoryLeasedQueue<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public InMemoryLeasedQueue(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}

/// <summary>Alias for <see cref="LeasedQueue{TJob,TStatus}"/>.</summary>
public sealed class InMemoryLeasedQueueBase<TJob, TStatus> : LeasedQueue<TJob, TStatus> where TJob : class
{
    public InMemoryLeasedQueueBase(LeasedQueueAccessors<TJob, TStatus>? accessors = null, IEnumerable<TJob>? seed = null, Func<DateTime>? clock = null, IEqualityComparer<TStatus>? statusComparer = null)
        : base(accessors, seed, clock, statusComparer) { }
}
