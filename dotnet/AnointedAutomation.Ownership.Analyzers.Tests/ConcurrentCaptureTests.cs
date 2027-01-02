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
        Parallel.Invoke(() => {|AA1013:owner|}.Value.Touch(), () => {|AA1013:owner|}.Value.Touch());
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

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> left = Owner<Foo>.Create(() => new Foo(), foo => { });
        Owner<Foo> right = Owner<Foo>.Create(() => new Foo(), foo => { });
        Parallel.Invoke(() => left.Value.Touch(), () => right.Value.Touch());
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

class Foo { public int Id { get; set; } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        Parallel.Invoke(() => {|AA1013:owner|}.Value.Id = 1, () => {|AA1013:owner|}.Value.Id = 2);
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
using System;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        Unknown.Run(() => {|AA1013:owner|}.Value.Touch());
    }
}

class Unknown
{
    public static void Run(Action action) { }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source, globalSettings: "build_property.AnointedOwnershipStrict = true");
        }

        [Fact]
        public async Task Standard_SameCall_Clean()
        {
            string source = @"
using System;
using AnointedAutomation.Ownership;

class Foo { public void Touch() { } }

class Test
{
    void M()
    {
        Owner<Foo> owner = Owner<Foo>.Create(() => new Foo(), foo => { });
        Unknown.Run(() => owner.Value.Touch());
    }
}

class Unknown
{
    public static void Run(Action action) { }
}
";
            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
        }
    }
}
