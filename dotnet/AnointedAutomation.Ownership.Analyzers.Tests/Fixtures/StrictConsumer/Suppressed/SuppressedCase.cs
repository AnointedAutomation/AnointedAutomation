// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Ownership;

namespace StrictConsumer.Suppressed
{
    /// <summary>
    /// Suppressed consumer fixture: the same use-after-move path is silenced by a pragma.
    /// </summary>
    public static class SuppressedCase
    {
        /// <summary>
        /// Builds a use-after-move path and suppresses AA1001 to prove the analyzer diagnostic is suppressible.
        /// </summary>
        /// <returns>The stale value read from the moved owner.</returns>
        public static int Run()
        {
            Owner<Resource> owner = Owner<Resource>.Create(() => new Resource(1), resource => resource.Dispose());
            Owner<Resource> moved = owner.Move();
            moved.Dispose();
#pragma warning disable AA1001
            int stale = owner.Value.Number;
#pragma warning restore AA1001
            return stale;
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
