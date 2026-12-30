# AnointedAutomation.NativeMemory

Jesus is King ✝️

Checked native memory buffers for .NET: `NativeBuffer<T>` allocates aligned native memory through a caller-supplied `INativeAllocator`, gives bounds-checked element access, lends a `Span<T>` through a lease, and releases the memory exactly once through a `SafeHandle` with a finalizer fallback.

This package gives checked contracts for the documented patterns. It does not claim Rust-equivalent or proven memory safety.

## Allocating

`NativeBuffer<T>.Allocate(INativeAllocator allocator, int length, int alignment)` is the only way to create a buffer. There is no overload that picks an allocator for you.

```csharp
using AnointedAutomation.NativeMemory;

using NativeBuffer<int> buffer = NativeBuffer<int>.Allocate(SystemNativeAllocator.Instance, length: 1024, alignment: 64);
```

Before any allocation the factory rejects:

- `length < 1` with `ArgumentOutOfRangeException`;
- an `alignment` that is not a power of two with `ArgumentOutOfRangeException`;
- `length * sizeof(T)` above `int.MaxValue` with `ArgumentOutOfRangeException` that names the product.

When the allocator returns `IntPtr.Zero`, the factory throws `NativeAllocationException` (an `OutOfMemoryException`) with the byte count and the alignment. Nothing is allocated when validation fails.

`SystemNativeAllocator.Instance` uses `NativeMemory.AlignedAlloc` and `NativeMemory.AlignedFree`. The memory is **not zeroed**: read a position before you write it, or write every element you use.

`INativeAllocator` has two members, `Allocate(nuint byteCount, nuint alignment)` and `Free(IntPtr address)`, so a test or another runtime can supply its own allocator.

## Access

```csharp
buffer.Write(0, 42);
int value = buffer.Read(0);
int count = buffer.Length;
```

`Read` and `Write` check the index against `[0, Length)` before any pointer arithmetic, and both throw `ObjectDisposedException` after the buffer is disposed.

## Fast access with a span

`Read` checks every index. For a tight loop, borrow the whole buffer once:

```csharp
using SpanLease<int> lease = buffer.BorrowSpan();
Span<int> span = lease.Span;
for (int i = 0; i < span.Length; i++)
{
    span[i]++;
}
```

The lease keeps the memory alive. Disposing the buffer while a lease is open does not free the memory; the last lease to end frees it exactly once. `Span` after the lease ends throws `ObjectDisposedException`, and so does `BorrowSpan` on a disposed buffer. `NativeBuffer<T>` has no member that returns a bare `Span<T>`, because a span alone does not keep the buffer alive.

## Release and the finalizer fallback

- `Dispose` releases the allocation. A second `Dispose` does nothing.
- The finalizer of the `SafeHandle` frees the memory when the caller never disposes.
- No public member exposes a pointer or an `IntPtr` other than `INativeAllocator`.

## With Owner<T>

Ownership of a buffer is `Owner<NativeBuffer<T>>` created with `Owner<NativeBuffer<T>>.Create(() => NativeBuffer<T>.Allocate(allocator, length, alignment), buffer => buffer.Dispose())`. A read lease projects to `NativeBufferView<T>` through `owner.BorrowRead(buffer => buffer.View)`; a write lease exposes the buffer through `owner.BorrowWrite().Value.Write(...)`. Move and release follow the ownership contract; disposal while a lease is open is refused.

## Example

See `examples/dotnet/NativeMemoryExample` for a net10.0 console program that allocates 16 ints, writes through a write lease, sums through two read leases, moves the owner to a helper and releases it, with no `unsafe` keyword.

## Unsupported cases

- A view kept past release does not keep memory alive; reading it throws `ObjectDisposedException`.
- Native memory is not zeroed.
- The freestanding ownership path relies on the caller for cleanup.
- No claim of Rust-equivalent or proven memory safety; only checked contracts for the documented patterns.

## When to use it

Use a native buffer when a pinned or pooled managed allocation is not available for a long-lived block, or when an unmanaged API needs aligned memory. For ordinary short-lived work `ArrayPool<T>` is usually the better choice: it is faster to rent, it needs no cleanup and the runtime knows how to grow it.

Results from `dotnet/AnointedAutomation.NativeMemory.Benchmarks` (BenchmarkDotNet v0.14.0) on Ubuntu 24.04.5 LTS, Intel Xeon Gold 6230R CPU 2.10GHz, .NET SDK 10.0.405 / .NET 10.0.16 (X64 RyuJIT AVX-512F+CD+BW+DQ+VL):

| Method | Bytes | Mean | Error | StdDev | Allocated |
|---|---:|---:|---:|---:|---:|
| ArrayPool | 1,024 | 24.38 ns | 2.751 ns | 8.024 ns | - |
| NativeBuffer | 1,024 | 290.41 ns | 5.677 ns | 6.972 ns | 72 B |
| NewArray | 1,024 | 173.98 ns | 14.735 ns | 42.982 ns | 1,048 B |
| ArrayPool | 102,400 | 17.37 ns | 0.364 ns | 0.373 ns | - |
| NativeBuffer | 102,400 | 372.62 ns | 6.546 ns | 5.466 ns | 72 B |
| NewArray | 102,400 | 14,594.58 ns | 261.554 ns | 436.999 ns | 102,446 B |
| ArrayPool | 1,048,576 | 17.66 ns | 0.390 ns | 0.493 ns | - |
| NativeBuffer | 1,048,576 | 498.58 ns | 41.775 ns | 119.861 ns | 72 B |
| NewArray | 1,048,576 | 123,953.92 ns | 11,015.634 ns | 32,306.951 ns | 1,048,809 B |

`ArrayPool` rent is fastest and allocates nothing; `new byte[]` zeroes managed memory and allocates per call; `NativeBuffer` allocates aligned native memory (not zeroed) with a fixed 72 B handle overhead.

Run the benchmarks by hand:

```bash
dotnet run --project dotnet/AnointedAutomation.NativeMemory.Benchmarks -c Release -- --filter "*"
```

## What is not caught

- A span copied out of its lease and used after the lease ended.
- A copied `SpanLease<T>` disposed twice, which releases the handle twice.
- A read of a position that was never written: the memory is not zeroed.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
