// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Proves AA1009 reports a lease that stays live across an <c>await</c> or a <c>yield</c>, including a lease live
    /// on one branch into an await and an <c>await using</c> declaration, and stays quiet when the lease ends before
    /// the suspension (or a new lease is taken after it) and when an owner crosses an await.
    /// </summary>
    public class SuspensionTests
    {
        private const string Preamble = @"using System;
using System.Threading.Tasks;

namespace AnointedAutomation.Ownership
{
    public sealed class ReadLease<T> : IDisposable, IAsyncDisposable where T : class
    {
        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => default;
    }

    public sealed class WriteLease<T> : IDisposable, IAsyncDisposable where T : class
    {
        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => default;
    }

    public sealed class Owner<T> where T : class
    {
    }

    public static class TestAssets
    {
        public static ReadLease<T> Take<T>() where T : class => default;
        public static WriteLease<T> TakeWrite<T>() where T : class => default;
    }

    public sealed class Resource
    {
    }
}
";

        private static readonly Func<Solution, ProjectId, Solution> LatestLanguageVersion = (solution, projectId) =>
        {
            Project? project = solution.GetProject(projectId);
            if (project == null || !(project.ParseOptions is CSharpParseOptions parseOptions))
            {
                return solution;
            }

            return solution.WithProjectParseOptions(projectId, parseOptions.WithLanguageVersion(LanguageVersion.Latest));
        };

        /// <summary>
        /// Proves acquiring a lease via await does not report at that acquiring await.
        /// </summary>
        [Fact]
        public async Task AcquireAwaitDoesNotReport_Clean()
        {
            string source = Create(
                "public async Task M()\n    {\n        ReadLease<Resource> r = await Task.FromResult(TestAssets.Take<Resource>());\n        await Task.Yield();\n        r.Dispose();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves an await using of a lease is reported at the declaration.
        /// </summary>
        [Fact]
        public async Task AwaitUsingLease_AA1009()
        {
            string source = Create(
                "public async Task M()\n    {\n        await using var {|AA1009:lease|} = TestAssets.Take<Resource>();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves an await using statement form is reported at the declaration.
        /// </summary>
        [Fact]
        public async Task AwaitUsingStatementForm_ReportsAtDeclaration()
        {
            string source = Create(
                "public async Task M()\n    {\n        await using (ReadLease<Resource> r = TestAssets.Take<Resource>()) {|AA1009:|}\n        {\n        }\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves a lease ended by an early return does not report at a subsequent await.
        /// </summary>
        [Fact]
        public async Task EarlyReturnEndsLease_Clean()
        {
            string source = Create(
                "public async Task M(bool cond)\n    {\n        if (cond)\n        {\n            using ReadLease<Resource> r = TestAssets.Take<Resource>();\n            return;\n        }\n        await Task.Yield();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves an 'is' pattern check does not break the rule.
        /// </summary>
        [Fact]
        public async Task IsPatternDoesNotBreak_Clean()
        {
            string source = Create(
                "public async Task M(bool cond)\n    {\n        ReadLease<Resource> r = TestAssets.Take<Resource>();\n        if (r is not null)\n        {\n            r.Dispose();\n        }\n        await Task.Yield();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves lambda bodies do not inherit outer leases; an await in a lambda does not report outer leases.
        /// </summary>
        [Fact]
        public async Task LambdaDoesNotInheritOuterLeases_Clean()
        {
            string source = Create(
                "public async Task M()\n    {\n        ReadLease<Resource> r = TestAssets.Take<Resource>();\n        Func<Task> lambda = async () =>\n        {\n            await Task.Yield();\n        };\n        await lambda();\n        r.Dispose();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves a lease live across an await is reported at the await, naming the lease.
        /// </summary>
        [Fact]
        public async Task LeaseAcrossAwait_AA1009()
        {
            string source = Create(
                "public async Task M()\n    {\n        ReadLease<Resource> read = TestAssets.Take<Resource>();\n        {|AA1009:await Task.Yield()|};\n        read.Dispose();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves a lease live across a yield return is reported at the yield.
        /// </summary>
        [Fact]
        public async Task LeaseAcrossYieldReturn_AA1009()
        {
            string source = Create(
                "public System.Collections.Generic.IEnumerable<int> M()\n    {\n        ReadLease<Resource> read = TestAssets.Take<Resource>();\n        {|AA1009:yield return 1;|}\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves a lease carried around a loop and live across an await is reported.
        /// </summary>
        [Fact]
        public async Task LeaseCarriedAroundLoop_ReportsAtAwait()
        {
            string source = Create(
                "public async Task M(bool cond)\n    {\n        ReadLease<Resource> r = default;\n        while (cond)\n        {\n            r = TestAssets.Take<Resource>();\n            {|AA1009:await Task.Yield()|};\n        }\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves a lease disposed before the await and a new lease taken after the await are clean.
        /// </summary>
        [Fact]
        public async Task LeaseEndedBeforeAwait_NewLeaseAfter_Clean()
        {
            string source = Create(
                "public async Task M()\n    {\n        ReadLease<Resource> read = TestAssets.Take<Resource>();\n        read.Dispose();\n        await Task.Yield();\n        ReadLease<Resource> read2 = TestAssets.Take<Resource>();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves a lease live on one branch and still live after the join is reported at the await.
        /// </summary>
        [Fact]
        public async Task LeaseLiveOnOneBranchThenAwait_AA1009()
        {
            string source = Create(
                "public bool cond;\n        public async Task M()\n        {\n            ReadLease<Resource> read = TestAssets.Take<Resource>();\n            if (cond)\n            {\n                read = TestAssets.Take<Resource>();\n            }\n            {|AA1009:await Task.Yield()|};\n            read.Dispose();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves a null-conditional Dispose call ends the lease.
        /// </summary>
        [Fact]
        public async Task NullConditionalDispose_EndsLease_Clean()
        {
            string source = Create(
                "public async Task M()\n    {\n        ReadLease<Resource> r = TestAssets.Take<Resource>();\n        r?.Dispose();\n        await Task.Yield();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves an owner crossing an await is clean, because AA1009 scopes leases only.
        /// </summary>
        [Fact]
        public async Task OwnerAcrossAwait_Clean()
        {
            string source = Create(
                "public async Task M(Owner<Resource> owner)\n    {\n        Owner<Resource> copy = owner;\n        await Task.Yield();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves a lease reacquired by assignment after dispose is reported at the next await.
        /// </summary>
        [Fact]
        public async Task ReassignmentAfterDispose_ReportsAtAwait()
        {
            string source = Create(
                "public async Task M()\n    {\n        ReadLease<Resource> r = TestAssets.Take<Resource>();\n        r.Dispose();\n        r = TestAssets.Take<Resource>();\n        {|AA1009:await Task.Yield()|};\n        r.Dispose();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves a lease ended by a using block scope does not report at a subsequent await.
        /// </summary>
        [Fact]
        public async Task UsingBlockScopeEndsLease_Clean()
        {
            string source = Create(
                "public async Task M()\n    {\n        using (ReadLease<Resource> r = TestAssets.Take<Resource>()) { }\n        await Task.Yield();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Proves a lease ended by a using declaration scope does not report at a subsequent await.
        /// </summary>
        [Fact]
        public async Task UsingDeclarationScopeEndsLease_Clean()
        {
            string source = Create(
                "public async Task M()\n    {\n        using ReadLease<Resource> r = TestAssets.Take<Resource>();\n        await Task.Yield();\n    }");

            await VerifyAsync(source);
        }

        /// <summary>
        /// Builds a full test source from a method body.
        /// </summary>
        private static string Create(string methodBody)
        {
            return Preamble + "\nnamespace AnointedAutomation.Ownership\n{\n    public class C\n    {\n        " + methodBody + "\n    }\n}\n";
        }

        /// <summary>
        /// Runs the analyzer over a source with the Ownership reference added.
        /// </summary>
        private static async Task VerifyAsync(string source)
        {
            CSharpAnalyzerTest<OwnershipAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<OwnershipAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };

            test.SolutionTransforms.Add(LatestLanguageVersion);
            await test.RunAsync();
        }
    }
}