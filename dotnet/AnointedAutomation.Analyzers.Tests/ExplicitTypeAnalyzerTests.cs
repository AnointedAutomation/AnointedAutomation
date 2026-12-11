// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0001 reports every <c>var</c> form whose type can be written, stays quiet where the type cannot be
    /// written, and honours the test-project exemption and its option.
    /// </summary>
    public class ExplicitTypeAnalyzerTests
    {
        /// <summary>
        /// Proves a built-in initializer reports, because <c>int</c> can be written.
        /// </summary>
        [Fact]
        public async Task VarWithBuiltInInitializer_Reports()
        {
            string source = @"class C
{
    void M()
    {
        {|AA0001:var|} x = 1;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves a generic type is named in full, so the fix is possible.
        /// </summary>
        [Fact]
        public async Task VarWithGenericInitializer_Reports()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M()
    {
        {|AA0001:var|} list = new List<string>();
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves the foreach iteration variable is reported, the form the regex reference missed.
        /// </summary>
        [Fact]
        public async Task ForeachVar_Reports()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M(List<int> items)
    {
        foreach ({|AA0001:var|} item in items)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves the for-loop declaration is reported.
        /// </summary>
        [Fact]
        public async Task ForVar_Reports()
        {
            string source = @"class C
{
    void M(int n)
    {
        for ({|AA0001:var|} i = 0; i < n; i++)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves a using declaration is reported, both the statement and the declaration form.
        /// </summary>
        [Fact]
        public async Task UsingVar_Reports()
        {
            string source = @"using System;
using System.IO;

class C
{
    void M()
    {
        using ({|AA0001:var|} stream = File.OpenRead(""a""))
        {
        }

        using {|AA0001:var|} other = File.OpenRead(""b"");
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves an <c>out var</c> declaration is reported.
        /// </summary>
        [Fact]
        public async Task OutVar_Reports()
        {
            string source = @"class C
{
    void M(string text)
    {
        if (int.TryParse(text, out {|AA0001:var|} number))
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves a deconstruction declaration is reported, the form whose type is a tuple.
        /// </summary>
        [Fact]
        public async Task DeconstructionVar_Reports()
        {
            string source = @"class C
{
    void M((int, string) pair)
    {
        {|AA0001:var|} (number, text) = pair;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>x is var y</c> is reported.
        /// </summary>
        [Fact]
        public async Task IsVarPattern_Reports()
        {
            string source = @"class C
{
    void M(object value)
    {
        if (value is {|AA0001:var|} other)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves explicit types are never reported.
        /// </summary>
        [Fact]
        public async Task ExplicitTypes_NoDiagnostic()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M()
    {
        int x = 1;
        List<int> list = new List<int>();
        foreach (int item in list)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves an anonymous type is not reported, because no explicit type exists to write.
        /// </summary>
        [Fact]
        public async Task AnonymousType_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        var item = new { A = 1 };
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves a generic or sequence element that contains an anonymous type is not reported either.
        /// </summary>
        [Fact]
        public async Task AnonymousTypeInsideGeneric_NoDiagnostic()
        {
            string source = @"using System.Collections.Generic;
using System.Linq;

class C
{
    void M(List<int> items)
    {
        var projected = items.Select(x => new { Value = x }).ToList();
        foreach (var element in projected)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }

        /// <summary>
        /// Proves a test project is exempt by default, because tests read better with <c>var</c>.
        /// </summary>
        [Fact]
        public async Task TestProject_NoDiagnosticByDefault()
        {
            string source = @"class C
{
    void M()
    {
        var x = 1;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source, assemblyName: "Company.Product.Tests");
        }

        /// <summary>
        /// Proves the test exemption can be turned off, so a test project can enforce explicit types too.
        /// </summary>
        [Fact]
        public async Task TestProjectWithOptionOff_Reports()
        {
            string source = @"class C
{
    void M()
    {
        {|AA0001:var|} x = 1;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(
                source,
                settings: "aa0001.allow_in_tests = false",
                assemblyName: "Company.Product.Tests");
        }

        /// <summary>
        /// Proves the MSBuild test property is honoured even when the assembly name carries no marker.
        /// </summary>
        [Fact]
        public async Task BuildPropertyTestProject_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        var x = 1;
    }
}";

            await AnalyzerTest.VerifyAnalyzerWithGlobalConfigAsync<ExplicitTypeAnalyzer>(
                source,
                "build_property.IsTestProject = true");
        }

        /// <summary>
        /// Proves a type the developer named <c>var</c> is not reported: the identifier is not the keyword form.
        /// </summary>
        [Fact]
        public async Task UserTypeNamedVar_NoDiagnostic()
        {
            string source = @"class @var
{
}

class C
{
    void M()
    {
        @var x = new @var();
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ExplicitTypeAnalyzer>(source);
        }
    }
}
