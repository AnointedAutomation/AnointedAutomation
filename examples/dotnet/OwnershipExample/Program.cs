// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Ownership;

namespace OwnershipExample
{
    internal static class Program
    {
        private static int Main()
        {
            int releases = 0;
            Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("demo", 42), value => releases++);
            Console.WriteLine("Created owner. IsLive=" + owner.IsLive);

            using (ReadLease<PayloadView> first = owner.BorrowRead(value => new PayloadView(value.Name)))
            {
                using (ReadLease<PayloadView> second = owner.BorrowRead(value => new PayloadView(value.Name)))
                {
                    Console.WriteLine("Two read leases: " + first.Value.Name + ", " + second.Value.Name);
                }
            }

            using (ReadLease<int> count = owner.BorrowRead(value => value.Count))
            {
                Console.WriteLine("Read projection count=" + count.Value);
            }

            using (WriteLease<Payload> write = owner.BorrowWrite())
            {
                Console.WriteLine("Write lease holds " + write.Value.Name);
            }

            Owner<Payload> moved = owner.Move();
            Console.WriteLine("Moved owner. Old IsLive=" + owner.IsLive + ", new IsLive=" + moved.IsLive);

            moved.Dispose();
            Console.WriteLine("Released owner. Releases=" + releases);

            return 0;
        }
    }

    [ImmutableView]
    public sealed class PayloadView
    {
        public PayloadView(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    public sealed class Payload
    {
        public Payload(string name, int count)
        {
            Count = count;
            Name = name;
        }

        public int Count { get; }

        public string Name { get; }
    }
}
