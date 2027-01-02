// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Ownership;

namespace StrictConsumer.Valid
{
    /// <summary>
    /// Clean consumer fixture: moves an owner and then uses the successor only.
    /// </summary>
    public static class ValidCase
    {
        /// <summary>
        /// Builds a moved-then-used-successor path that the ownership analyzer must accept.
        /// </summary>
        /// <returns>The value observed through the successor owner.</returns>
        public static int Run()
        {
            Owner<Resource> owner = Owner<Resource>.Create(() => new Resource(1), resource => resource.Dispose());
            Owner<Resource> moved = owner.Move();
            int value = moved.Value.Number;
            moved.Dispose();
            return value;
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
