# AnointedAutomation.Ownership

Jesus is King ✝️

Explicit ownership contracts for .NET: the ownership attributes, the allocation-free `OwnershipCell` state machine (freestanding compatible) and the hosted `Owner<T>` with exclusive creation, adoption, move and exactly-once release. The package gives you checked contracts for the documented patterns. It does not claim Rust-equivalent or proven memory safety.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Ownership.svg)](https://www.nuget.org/packages/AnointedAutomation.Ownership) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Ownership.svg)](https://www.nuget.org/packages/AnointedAutomation.Ownership)

## Installation

```bash
dotnet add package AnointedAutomation.Ownership
```

- Target framework: `net10.0`
- Dependencies: none

## Owners

`Owner<T>` holds one reference payload (`T : class`) and one release action. `Owner<T>.Create(factory, release)` creates the payload exclusively: the factory returns a new object and the owner takes it. A factory that throws leaves no owner behind; a factory that returns null throws `ArgumentException` naming `factory`.

`Owner<T>.IsLive` is true while the payload can be used. `Owner<T>.Value` returns the payload only while the owner is live.

`Owner<T>` guards every call into its `OwnershipCell` with one private lock. Invalid calls throw `OwnershipViolationException`, which carries `Result` (an `OwnershipResult`).

## Move

`Owner<T>.Move()` moves ownership to a new owner and returns the single live successor. The source becomes moved and its generation increases by one. Copies of an `Owner<T>` reference share one cell, so `Move()` invalidates every copy at once: `Value`, `Move()` and `Dispose()` on any copy throw `OwnershipViolationException` with `Result = OwnershipResult.Moved`. Only the returned successor is live and can release the payload.

## Release

`Dispose()` releases the payload exactly once. The release action runs outside the lock, after the cell reports success. A second `Dispose()` throws `OwnershipViolationException` with `Result = OwnershipResult.Released`. `Dispose()` on a moved owner throws `Moved`, and the successor still runs the release action once.

## Adopting an existing object

`Owner<T>.Adopt(existing, release)` takes caller-asserted ownership of an object that already exists and sets `IsAdopted = true`. Adoption cannot see aliases that existed before the call. The caller must give up every earlier reference to the object; if another reference still uses or releases it, the contract is broken.

## Leases

`Owner<T>.BorrowRead(project)` opens a shared read lease and `Owner<T>.BorrowWrite()` opens one exclusive write lease. Any number of read leases may overlap while no write lease is open. One write lease may be open while no read lease is open. Move and release are refused with the cell result while any lease is live: `SharedLeaseActive` or `ExclusiveLeaseActive`. A lease is a small class, so each lease allocates once. A lease lives until `Dispose()`, not until its last use.

`ReadLease<TView>` and `WriteLease<T>` return `Value` only while the lease is open and the owner is live. `Value` after the lease ended throws `OwnershipViolationException(LeaseReleased)`. `Value` after the owner was moved or released throws `StaleLease`. A second `Dispose()` throws `LeaseReleased`. Every `Value` read checks the lease generation against the owner's `OwnershipCell`.

## Read projections

`BorrowRead<TView>(Func<T, TView> project)` runs the projection once, under the shared lease, and stores the view in `ReadLease<TView>`. The projection shape is checked before the lease is taken. `TView` must be one of:

- an unmanaged value type (`RuntimeHelpers.IsReferenceOrContainsReferences<TView>()` is false), such as an `int` or a struct with no reference fields;
- `string`;
- a class or struct marked with `[ImmutableView]`.

Any other `TView` throws `OwnershipViolationException` with `Result = OwnershipResult.WrongMode` and a message that names the type. No lease is taken, so a later `BorrowWrite()` succeeds. The result is cached per closed generic in `ProjectionShape<TView>`.

`[ImmutableView]` is a promise by the author that the view does not expose mutation. It is not a deep freeze. Aliases created before the projection, and reference fields inside a view, are not frozen. If the payload is mutated through another reference while a read lease is open, the view can observe the change.

## Example

The compiled example lives in [`examples/dotnet/OwnershipExample`](https://github.com/AnointedAutomation/AnointedAutomation/tree/master/examples/dotnet/OwnershipExample) and is part of `dotnet/AnointedAutomation.sln`. Its `Program.cs` creates an owner, takes two overlapping read leases, a write lease, moves the owner and releases it:

```csharp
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
```

Run it with `dotnet run --project examples/dotnet/OwnershipExample/OwnershipExample.csproj`. It exits with code 0 and prints each step.

## Attributes

All ownership attributes live in this package, once, so analyzers bind to stable names. Every attribute is `sealed` and has `Inherited = false`.

| Attribute | Targets | Meaning |
|---|---|---|
| `LinearAttribute` | class, struct | A value that must be used once and moved or released. |
| `TransfersOwnershipAttribute` | parameter | The parameter takes ownership from the caller. |
| `ReturnsOwnershipAttribute` | method, return | The caller receives ownership of the returned value. |
| `OwnedFieldAttribute` | field | The containing type owns and releases the field value. |
| `ImmutableViewAttribute` | class, struct | An explicit immutable view of an owned value. |
| `ThreadShareableAttribute` | class, struct | Safe to share between threads without an external lock. |
| `ConcurrentInvocationAttribute` | method | The method runs its delegate arguments concurrently. |

Pure reads use the BCL `System.Diagnostics.Contracts.PureAttribute`.

## Freestanding cell

`OwnershipCell` lives in `Freestanding/` and ships in the package as `freestanding/` source files, so a freestanding compiler can consume them. It holds integer fields only, throws no exceptions, allocates nothing and uses no generics. Every call returns `OwnershipResult`. It is single-threaded; the hosted `Owner<T>` supplies the lock.

State is `Live`, `Moved` or `Released`. `Move` and `Release` are allowed only while the cell is live with no open lease. Shared leases may overlap; one exclusive lease may be open while no shared lease is open. Lease handles carry the cell generation: a move or release increases the generation, so an old handle returns `StaleLease`.

## Unsupported cases

- Struct copies of `OwnershipCell` cannot be invalidated at run time. The type carries `[Linear]`; the `AA1015` analyzer check is planned in a split issue. The hosted `Owner<T>` is a class, which is why its copies share one cell.
- Preexisting aliases: `Adopt` cannot see references that existed before the call, and a read projection cannot freeze aliases or reference fields that already exist. The caller must give up earlier references for the documented ownership patterns.
- Reflection: reflection, serializers and unsafe memory accesses can read or write the payload without a lease. The package does not block or detect them.
- Unsafe code: `unsafe` pointers and unmanaged memory can bypass every check. The checked contracts cover safe, documented .NET code only.
- Shallow immutability: `[ImmutableView]` marks a view as authored to be immutable. It does not deep-freeze the view or its reference fields, and it is not a proof of memory safety.
- The freestanding path relies on the caller for cleanup; it does not use the garbage collector.
