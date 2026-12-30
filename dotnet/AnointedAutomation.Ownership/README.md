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

## Leases

`Owner<T>.BorrowRead<TView>(project)` opens a shared read lease over a projection of the payload, and `Owner<T>.BorrowWrite()` opens an exclusive write lease on the payload. A lease is a `sealed class` (`ReadLease<TView>` or `WriteLease<T>`) implementing `IDisposable`; it costs one small allocation per lease.

Any number of shared read leases may overlap while no write lease is open, and one exclusive write lease may be open while no shared lease is open. A lease lives until `Dispose()`, not until its last use: return a lease from a `using` block and it still stays open until the block ends.

Every lease carries the cell generation. `Value` on a lease checks the handle on every read and throws `OwnershipViolationException` when the lease ended (`LeaseReleased`) or when the owner was moved or released (`StaleLease`/`Moved`/`Released`). A second `Dispose()` on a lease throws `LeaseReleased`.

While any lease is live, `Owner<T>.Move()` and `Owner<T>.Dispose()` are rejected: `OwnershipViolationException` with `Result = SharedLeaseActive` or `ExclusiveLeaseActive`, and the release action does not run. Move and release succeed once every lease has been disposed.

`ReadLease<TView>.IsActive` and `WriteLease<T>.IsActive` are true while the lease is open and the owner is still live.


## Adopting an existing object

`Owner<T>.Adopt(existing, release)` takes caller-asserted ownership of an object that already exists and sets `IsAdopted = true`. Adoption cannot see aliases that existed before the call. The caller must give up every earlier reference to the object; if another reference still uses or releases it, the contract is broken.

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
- Adoption cannot detect aliases that existed before `Adopt`.
- `ImmutableViewAttribute` and readonly references do not make a payload deeply immutable.
- The freestanding path relies on the caller for cleanup; it does not use the garbage collector.
