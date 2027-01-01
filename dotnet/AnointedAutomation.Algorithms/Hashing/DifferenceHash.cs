// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


using System;

namespace AnointedAutomation.Algorithms.Hashing
{
	/// <summary>
	/// Computes a 64-bit difference hash of an 8 by 9 grayscale image, so near-identical images differ in few bits.
	/// </summary>
	public static class DifferenceHash
	{
		/// <summary>
		/// Computes a 64-bit fingerprint of a grayscale image given as 8 rows of 9 bytes, row-major. Bit r*8+c is set
		/// when pixel[r,c] is greater than pixel[r,c+1], so near-identical images differ in few bits.
		/// </summary>
		/// <param name="grayscale9x8">The 8 rows by 9 columns of grayscale pixels in row-major order, exactly 72 bytes.</param>
		/// <returns>A 64-bit fingerprint with bit r*8+c set when pixel[r,c] is greater than pixel[r,c+1].</returns>
		/// <exception cref="ArgumentNullException"><paramref name="grayscale9x8"/> is null.</exception>
		/// <exception cref="ArgumentException"><paramref name="grayscale9x8"/> is not exactly 72 bytes long.</exception>
		/// <example>difference-hash-64 [row 0 descending 9..1, other rows constant] =&gt; 0xFF</example>
		[Algorithm(
			"difference-hash-64",
			"A 64-bit fingerprint of an image so near-identical images differ in few bits: duplicate detection.",
			"grayscale9x8 (byte[] 72 bytes: 8 rows x 9 columns, row-major)",
			"ulong 64-bit fingerprint (bit r*8+c set when pixel[r,c] > pixel[r,c+1])",
			"difference-hash-64 [all 100] => 0",
			"perceptual-difference-hash",
			"Zauner, C. 2010. Implementation and Benchmarking of Perceptual Image Hash Functions.",
			"Requires a 72-byte 9x8 grayscale input; not robust to arbitrary color or layout changes.",
			Evidence.DesignTool,
			"image duplicate detection",
			inProcessOnly = true)]
		public static ulong DifferenceHash64(byte[] grayscale9x8)
		{
			if (grayscale9x8 == null)
			{
				throw new ArgumentNullException(nameof(grayscale9x8));
			}

			if (grayscale9x8.Length != 72)
			{
				throw new ArgumentException(
					"The image must be 8 rows of 9 bytes, exactly 72 bytes, but it is " + grayscale9x8.Length + " bytes.",
					nameof(grayscale9x8));
			}

			ulong hash = 0;
			for (int row = 0; row < 8; row++)
			{
				int rowOffset = row * 9;
				for (int column = 0; column < 8; column++)
				{
					if (grayscale9x8[rowOffset + column] > grayscale9x8[rowOffset + column + 1])
					{
						hash |= 1UL << (row * 8 + column);
					}
				}
			}

			return hash;
		}
	}
}
