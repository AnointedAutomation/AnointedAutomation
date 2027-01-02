// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Ownership;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// Test-only read lease fixture type the analyzer recognizes by metadata name.
    /// </summary>
    public sealed class ReadLease<T> : IDisposable where T : class
    {
        private readonly Owner<T> _owner;

        public ReadLease(Owner<T> owner)
        {
            _owner = owner;
        }

        public void Dispose()
        {
        }

        public T Get()
        {
            return _owner.Value;
        }
    }

    /// <summary>
    /// Test-only write lease fixture type the analyzer recognizes by metadata name.
    /// </summary>
    public sealed class WriteLease<T> : IDisposable where T : class
    {
        private readonly Owner<T> _owner;

        public WriteLease(Owner<T> owner)
        {
            _owner = owner;
        }

        public void Dispose()
        {
        }

        public T Get()
        {
            return _owner.Value;
        }
    }

    /// <summary>
    /// Test-only lease API the analyzer recognizes on the owned host.
    /// </summary>
    public static class OwnerLeaseExtensions
    {
        public static ReadLease<T> BorrowRead<T>(this Owner<T> owner) where T : class
        {
            return new ReadLease<T>(owner);
        }

        public static WriteLease<T> BorrowWrite<T>(this Owner<T> owner) where T : class
        {
            return new WriteLease<T>(owner);
        }
    }
}