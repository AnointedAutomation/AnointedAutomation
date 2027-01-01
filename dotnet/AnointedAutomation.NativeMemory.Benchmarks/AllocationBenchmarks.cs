// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory.Benchmarks;

using System;
using System.Buffers;
using BenchmarkDotNet.Attributes;

/// <summary>
/// Allocates, touches and releases 1 KB, 100 KB and 1 MB with a new array, the shared pool and a native buffer.
/// </summary>
[MemoryDiagnoser]
public class AllocationBenchmarks
{
	/// <summary>Gets or sets the number of bytes to allocate.</summary>
	[Params(1024, 102400, 1048576)]
	public int Bytes { get; set; }

	/// <summary>Rents a pool buffer, touches it and returns it.</summary>
	/// <returns>The sum of two elements, so the work cannot be removed.</returns>
	[Benchmark]
	public int ArrayPool()
	{
		byte[] buffer = ArrayPool<byte>.Shared.Rent(Bytes);
		try
		{
			buffer[0] = 1;
			buffer[Bytes - 1] = 2;
			return buffer[0] + buffer[Bytes - 1];
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(buffer);
		}
	}

	/// <summary>Allocates an unzeroed native buffer, touches it and disposes it.</summary>
	/// <returns>The sum of two elements, so the work cannot be removed.</returns>
	[Benchmark]
	public int NativeBuffer()
	{
		using NativeBuffer<byte> buffer = NativeBuffer<byte>.Allocate(SystemNativeAllocator.Instance, Bytes, 64);
		buffer.Write(0, 1);
		buffer.Write(Bytes - 1, 2);
		return buffer.Read(0) + buffer.Read(Bytes - 1);
	}

	/// <summary>Allocates a new zeroed array, touches it and lets it become garbage.</summary>
	/// <returns>The sum of two elements, so the work cannot be removed.</returns>
	[Benchmark(Baseline = true)]
	public int NewArray()
	{
		byte[] buffer = new byte[Bytes];
		buffer[0] = 1;
		buffer[^1] = 2;
		return buffer[0] + buffer[^1];
	}

}
