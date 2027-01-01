// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory.Benchmarks;

using System;
using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;

/// <summary>
/// Sums an int buffer with a managed array, with <see cref="NativeBuffer{T}.Read"/> and with a leased span.
/// </summary>
[MemoryDiagnoser]
public class SequentialAccessBenchmarks
{
	/// <summary>The managed array that holds the same values as the native buffer.</summary>
	private int[] _array = null!;

	/// <summary>The native buffer under test.</summary>
	private NativeBuffer<int> _buffer = null!;

	/// <summary>Gets or sets the number of int elements to sum.</summary>
	[Params(1000, 100000, 4000000)]
	public int Elements { get; set; }

	/// <summary>Sums the managed array.</summary>
	/// <returns>The sum, so the work cannot be removed.</returns>
	[Benchmark(Baseline = true)]
	public long Array()
	{
		long sum = 0;
		for (int i = 0; i < _array.Length; i++)
		{
			sum += _array[i];
		}

		return sum;
	}

	/// <summary>Sums the native buffer through a leased span, which checks nothing per element.</summary>
	/// <returns>The sum, so the work cannot be removed.</returns>
	[Benchmark]
	public long BorrowedSpan()
	{
		using SpanLease<int> lease = _buffer.BorrowSpan();
		Span<int> span = lease.Span;
		long sum = 0;
		for (int i = 0; i < span.Length; i++)
		{
			sum += span[i];
		}

		return sum;
	}

	/// <summary>Releases the native buffer after the run.</summary>
	[GlobalCleanup]
	public void Cleanup()
	{
		_buffer.Dispose();
	}
	/// <summary>Sums the native buffer through <see cref="NativeBuffer{T}.Read"/>, which checks every index.</summary>
	/// <returns>The sum, so the work cannot be removed.</returns>
	[Benchmark]
	public long ReadLoop()
	{
		long sum = 0;
		for (int i = 0; i < _buffer.Length; i++)
		{
			sum += _buffer.Read(i);
		}

		return sum;
	}



	/// <summary>Fills the array and the native buffer with the same values before the run.</summary>
	[GlobalSetup]
	public void Setup()
	{
		_array = new int[Elements];
		for (int i = 0; i < _array.Length; i++)
		{
			_array[i] = i;
		}

		_buffer = NativeBuffer<int>.Allocate(SystemNativeAllocator.Instance, Elements, 64);
		for (int i = 0; i < _buffer.Length; i++)
		{
			_buffer.Write(i, i);
		}
	}

}
