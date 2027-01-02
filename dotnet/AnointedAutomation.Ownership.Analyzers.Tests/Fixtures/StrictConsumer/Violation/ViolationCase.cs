// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Ownership;

namespace StrictConsumer.Violation
{
    /// <summary>
    /// Violation consumer fixture: uses an owner after it has been moved and disposes an owner with a live lease.
    /// </summary>
    public static class ViolationCase
    {
        /// <summary>
        /// Builds a use-after-move path and a release-during-lease path that the ownership analyzer must report.
        /// </summary>
        /// <returns>The stale value read from the moved owner plus the leased value.</returns>
        public static int Run()
        {
            Owner<Resource> owner = Owner<Resource>.Create(() => new Resource(1), resource => resource.Dispose());
            Owner<Resource> moved = owner.Move();
            moved.Dispose();
            int stale = owner.Value.Number;

            Owner<Resource> leased = Owner<Resource>.Create(() => new Resource(2), resource => resource.Dispose());
            ReadLease<Resource> lease = leased.BorrowRead();
            Resource leasedResource = lease.Get();
            leased.Dispose();

            return stale + leasedResource.Number;
        }

        private sealed class Resource : IDisposable
        {
            public Resource(int number)
            {
                Number = number;
            }

            public int Number { get; }

            public void Dispose()
            {
            }
        }
    }
}
