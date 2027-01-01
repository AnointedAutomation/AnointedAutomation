// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Ownership;

using System;
using System.Threading;

/// <summary>
/// The common base for read and write leases. It stores the leased value and ends the lease on disposal.
/// </summary>
/// <typeparam name="TValue">The leased value type.</typeparam>
public abstract class Lease<TValue> : IDisposable
{
    /// <summary>The leased value.</summary>
    private readonly TValue _value;

    /// <summary>The action that ends the lease.</summary>
    private readonly Action _disposeAction;

    /// <summary>Whether the lease has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a lease.</summary>
    /// <param name="value">The leased value.</param>
    /// <param name="disposeAction">The action that ends the lease.</param>
    protected Lease(TValue value, Action disposeAction)
    {
        _value = value;
        _disposeAction = disposeAction;
    }

    /// <summary>Gets the leased value.</summary>
    /// <exception cref="ObjectDisposedException">Thrown when the lease has been disposed.</exception>
    public TValue Value
    {
        get
        {
            if (Interlocked.CompareExchange(ref _disposed, 0, 0) == 1)
            {
                throw new ObjectDisposedException(GetType().Name);
            }

            return _value;
        }
    }

    /// <summary>Ends the lease exactly once.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the leased resources.</summary>
    /// <param name="disposing">True for explicit disposal.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        _disposeAction();
    }
}

/// <summary>
/// A shared (read) lease. Alias of <see cref="ReadLease{TValue}"/>.
/// </summary>
/// <typeparam name="TValue">The leased value type.</typeparam>
public class SharedLease<TValue> : Lease<TValue>
{
    /// <summary>Initializes a shared lease.</summary>
    /// <param name="value">The leased value.</param>
    /// <param name="disposeAction">The action that ends the lease.</param>
    internal SharedLease(TValue value, Action disposeAction)
        : base(value, disposeAction)
    {
    }
}

/// <summary>
/// A read lease returned by <see cref="Owner{T}.BorrowRead{U}(Func{T, U})"/>.
/// </summary>
/// <typeparam name="TValue">The leased value type.</typeparam>
public sealed class ReadLease<TValue> : SharedLease<TValue>
{
    /// <summary>Initializes a read lease.</summary>
    /// <param name="value">The leased value.</param>
    /// <param name="disposeAction">The action that ends the lease.</param>
    internal ReadLease(TValue value, Action disposeAction)
        : base(value, disposeAction)
    {
    }
}

/// <summary>
/// An exclusive (write) lease. Alias of <see cref="WriteLease{TValue}"/>.
/// </summary>
/// <typeparam name="TValue">The leased value type.</typeparam>
public class ExclusiveLease<TValue> : Lease<TValue>
{
    /// <summary>Initializes an exclusive lease.</summary>
    /// <param name="value">The leased value.</param>
    /// <param name="disposeAction">The action that ends the lease.</param>
    internal ExclusiveLease(TValue value, Action disposeAction)
        : base(value, disposeAction)
    {
    }
}

/// <summary>
/// A write lease returned by <see cref="Owner{T}.BorrowWrite()"/>.
/// </summary>
/// <typeparam name="TValue">The leased value type.</typeparam>
public sealed class WriteLease<TValue> : ExclusiveLease<TValue>
{
    /// <summary>Initializes a write lease.</summary>
    /// <param name="value">The leased value.</param>
    /// <param name="disposeAction">The action that ends the lease.</param>
    internal WriteLease(TValue value, Action disposeAction)
        : base(value, disposeAction)
    {
    }
}

// Jesus is King ✝️