# AnointedAutomation.NativeMemory

Jesus is King ✝️

Checked native memory regions with caller-supplied regions, `NativeRegion` and `RegionLease`, for freestanding targets. Checked contracts for the documented patterns, not proven memory safety.

## Caller-supplied regions

`NativeRegion` describes a region of native memory that the caller (a kernel or firmware) already owns. It provides checked bounds and scoped read and write leases via `RegionLease`. The types use only integer fields, `OwnershipCell`, `out`/`ref` parameters, and return `OwnershipResult`. There is no finalizer, managed allocation, exception or OS call, so the freestanding compiler accepts them.

- `NativeRegion.Create(address, length, alignment)` rejects: address 0, length 0, alignment not a power of two, address not a multiple of alignment, address + length overflow.
- `RegionLease.TryRead(ref region, offset, out byte)` and `RegionLease.TryWrite(ref region, offset, byte)` check the lease validity and bounds before dereferencing. Writing through a read lease returns `WrongMode`; offset >= length returns `OutOfBounds` with nothing dereferenced.

Both types carry the `[Linear]` attribute: copies cannot be invalidated at run time.
