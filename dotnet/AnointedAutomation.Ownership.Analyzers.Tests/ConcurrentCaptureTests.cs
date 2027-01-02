// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for AA1013: conflicting captures in concurrent operations.
    /// </summary>
    public class ConcurrentCaptureTests
    {
        [Fact]
        public async Task TwoTaskRunCaptureSameOwner_AA1013()
        {
            string source = @"
using System.Threading.Tasks;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        Task.Run(() => {|AA1013:owner|}.Value.Touch());
        Task.Run(() => {|AA1013:owner|}.Value.Touch());
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task ParallelInvokeTwoWriteLeases_AA1013()
        {
            string source = @"
using System.Threading.Tasks;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        WriteLease<Foo> left = new WriteLease<Foo>(owner.Value);
        WriteLease<Foo> right = new WriteLease<Foo>(owner.Value);
        Parallel.Invoke(() => {|AA1013:left|}.Value.Touch(), () => {|AA1013:right|}.Value.Touch());
    }
}

namespace AnointedAutomation.Ownership
{
    public sealed class WriteLease<T> : System.IDisposable where T : class
    {
        public WriteLease(T value) { Value = value; }
        public T Value { get; }
        public void Dispose() { }
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task ParallelForCapturesOwner_AA1013()
        {
            string source = @"
using System.Threading.Tasks;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        Parallel.For(0, 2, i => {|AA1013:owner|}.Value.Touch());
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task CallerUsesOwnerAfterTaskRun_AA1013()
        {
            string source = @"
using System.Threading.Tasks;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        Task.Run(() => {|AA1013:owner|}.Value.Touch());
        owner.Value.Touch();
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task SharedReadsThreadShareable_Clean()
        {
            string source = @"
using System.Threading.Tasks;
using AnointedAutomation.Ownership;

[ThreadShareable]
class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        ReadLease<Foo> lease = new ReadLease<Foo>(owner.Value);
        Parallel.Invoke(() => lease.Value.Touch(), () => lease.Value.Touch());
    }
}

namespace AnointedAutomation.Ownership
{
    public sealed class ReadLease<T> : System.IDisposable where T : class
    {
        public ReadLease(T value) { Value = value; }
        public T Value { get; }
        public void Dispose() { }
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task SharedReadsNotShareable_AA1013()
        {
            string source = @"
using System.Threading.Tasks;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        ReadLease<Foo> lease = new ReadLease<Foo>(owner.Value);
        Task.Run(() => {|AA1013:lease|}.Value.Touch());
    }
}

namespace AnointedAutomation.Ownership
{
    public sealed class ReadLease<T> : System.IDisposable where T : class
    {
        public ReadLease(T value) { Value = value; }
        public T Value { get; }
        public void Dispose() { }
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task MovedOwnerSingleTask_Clean()
        {
            string source = @"
using System.Threading.Tasks;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        Owner<Foo> moved = owner.Move();
        Task.Run(() =>
        {
            using (Owner<Foo> local = moved)
            {
                local.Value.Touch();
            }
        });
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task ConcurrentInvocationAttributeMethod_AA1013()
        {
            string source = @"
using System;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Runner
{
    [ConcurrentInvocation]
    public static void Run(Action action) { action(); }
}

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        Runner.Run(() => {|AA1013:owner|}.Value.Touch());
        owner.Value.Touch();
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }

        [Fact]
        public async Task Strict_UnknownMethodCapture_AA1013()
        {
            string source = @"
using System.Threading;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        CancellationToken token = default;
        token.Register(() => {|AA1013:owner|}.Value.Touch());
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source, globalSettings: "build_property.AnointedOwnershipStrict = true");
        }

        [Fact]
        public async Task Standard_SameCall_Clean()
        {
            string source = @"
using System.Threading;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        CancellationToken token = default;
        token.Register(() => owner.Value.Touch());
    }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}
