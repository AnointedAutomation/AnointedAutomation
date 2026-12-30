// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.NativeMemory.Benchmarks;

using BenchmarkDotNet.Running;

/// <summary>
/// Runs the benchmarks in this assembly. BenchmarkDotNet is a manual tool: the benchmarks are not part of any build.
/// </summary>
public static class Program
{
	/// <summary>Runs the benchmarks selected on the command line, or all of them.</summary>
	/// <param name="args">The BenchmarkDotNet command line, for example <c>--filter *SequentialAccess*</c>.</param>
	public static void Main(string[] args)
	{
		BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
	}
}
