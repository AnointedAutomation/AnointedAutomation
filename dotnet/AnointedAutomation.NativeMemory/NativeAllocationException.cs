// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory;

using System;

/// <summary>
/// The exception that is thrown when a native memory allocation fails.
/// </summary>
public sealed class NativeAllocationException : OutOfMemoryException
{
	/// <summary>
	/// Initializes a new instance of the <see cref="NativeAllocationException"/> class.
	/// </summary>
	/// <param name="byteCount">The number of bytes that was requested.</param>
	/// <param name="alignment">The alignment that was requested.</param>
	public NativeAllocationException(nuint byteCount, nuint alignment)
		: base("Native memory allocation failed for " + byteCount + " bytes with " + alignment + "-byte alignment.")
	{
		ByteCount = byteCount;
		Alignment = alignment;
	}

	/// <summary>Gets the alignment that was requested.</summary>
	public nuint Alignment { get; }

	/// <summary>Gets the number of bytes that was requested.</summary>
	public nuint ByteCount { get; }
}
